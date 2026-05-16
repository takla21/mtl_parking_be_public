using MTLParking.Backend.ExternalApis;
using System.Globalization;

namespace MTLParking.Backend.Business;

public interface IParkingSpotFactory
{
    IEnumerable<ParkingSpot> Create(StreetDetails street, Dictionary<int, List<ParkingPost>> left, Dictionary<int, List<ParkingPost>> right);
    IEnumerable<ParkingSpot> CreateUndeterminateSpots(StreetDetails street);
}

public class ParkingSpotFactory : IParkingSpotFactory
{
    private readonly IRuleFactory _ruleFactory;

    public ParkingSpotFactory(IRuleFactory ruleFactor)
    {
        _ruleFactory = ruleFactor;
    }
    public IEnumerable<ParkingSpot> CreateUndeterminateSpots(StreetDetails street)
    {
        List<ParkingSpotData> spots = [];

        List<(bool isLeft, StreetCoordinatesInformation? coordinates)> sides = [(true, street.Left), (false, street.Right)];

        foreach ((bool isLeft, StreetCoordinatesInformation? coordinates) side in sides)
        {
            if (side.coordinates is null)
            {
                continue;
            }

            // Ignore if it's on the median side as drivers cannot park on this side of the street.
            if (side.coordinates.IsOnMedianStripSide)
            {
                continue;
            }

            // Skip if distance is shorter than 15m (5m edges + ~5m car length). It is possible that one side is significally shorter than the other especially when streets are merged.
            var dist = Math.Floor(side.coordinates.CartesianCoordinates.Last().Substract(side.coordinates.CartesianCoordinates.First()).DistanceSquared());
            if (dist < 15 * 15)
            {
                continue;
            }

            spots.Add(CreateUndeterminedSpot(
                street: street,
                isLeft: side.isLeft,
                coordinates: side.coordinates!.ExtrapolatedCoordinates.ToList(),
                cartesianCoordinates: side.coordinates!.ExtrapolatedCartesianCoordinates
            ));
        }

        return spots.Select(z => z.ToSpot());
    }

    private ParkingSpotData CreateUndeterminedSpot(StreetDetails street, bool isLeft, List<Coordinates> coordinates, List<Vector3> cartesianCoordinates, int? count = null)
    {
        string identifier = string.Format(CultureInfo.InvariantCulture, "{0}{1}", street.Identifier, isLeft ? 'l' : 'r');

        if (count != null)
        {
            identifier += "_" + count.Value;
        }

        return new ParkingSpotData(
                identifier,
                coordinates,
                cartesianCoordinates,
                street.Name,
                street.MergedStreets
            );
    }

    public IEnumerable<ParkingSpot> Create(StreetDetails street, Dictionary<int, List<ParkingPost>> left, Dictionary<int, List<ParkingPost>> right)
    {
        List<ParkingSpotData> spots = [];

        List<(bool isLeft, StreetCoordinatesInformation? information, Dictionary<int, List<ParkingPost>> posts)> sides = [
            (true, street.Left, left),
            (false, street.Right, right),
        ];

        foreach (var side in sides)
        {
            if (side.information is null)
            {
                continue;
            }

            // Ignore if it's on the median side and there is no parking post as by default, drivers cannot park on this side of the street.
            if (side.information.IsOnMedianStripSide && !side.posts.Any())
            {
                continue;
            }

            var information = side.information!;

            var sideCartesianCoords = information.ExtrapolatedCartesianCoordinates;
            var sideCoords = information.ExtrapolatedCoordinates.ToArray();

            var incrDirection = street.IsAscending ? 1 : -1;

            if (street.Way == StreetWay.OneWay)
            {
                incrDirection *= side.isLeft ? 1 : -1;
            }

            List<SelectedParkingSign> signsToProcess = [];
            var itemCreatedCount = 0;
            var currentCoordinatesIndex = incrDirection > 0 ? 0 : sideCartesianCoords.Count - 1;
            List<Coordinates> coordinatesToAdd = [];
            List<Vector3> cartesianCoordinatesToAdd = [];
            IEnumerable<string>? previousCode = null;

            var orderedPosts = incrDirection == 1 ?
                side.posts.OrderBy(x => x.Key)
                : side.posts.OrderByDescending(x => x.Key);

            foreach (var p in orderedPosts)
            {
                var startingPoint = sideCartesianCoords[currentCoordinatesIndex];
                var targetIndex = p.Key;
                var posts = p.Value;

                // Check if there are any parkings to process.
                if (signsToProcess.Any())
                {
                    var nexts = ProcessSigns(signsToProcess, coordinatesToAdd, cartesianCoordinatesToAdd);

                    coordinatesToAdd = [];
                    cartesianCoordinatesToAdd = [];
                    signsToProcess = [];

                    currentCoordinatesIndex = currentCoordinatesIndex + incrDirection;

                    // Add any extra signs that wasn't process for this zone.
                    signsToProcess.AddRange(nexts.Select(x => x with { MustBeAddedOnCurrent = true, }));
                }

                // For cases where the parking spot is at the end of the street. (Case when previous parking post was 1 index earlier)
                if ((currentCoordinatesIndex == 0 && incrDirection == -1) || (currentCoordinatesIndex == sideCartesianCoords.Count - 1 && incrDirection == 1))
                {
                    continue;
                }

                coordinatesToAdd.Add(sideCoords[currentCoordinatesIndex]);
                cartesianCoordinatesToAdd.Add(sideCartesianCoords[currentCoordinatesIndex]);
                while (currentCoordinatesIndex != targetIndex)
                {
                    currentCoordinatesIndex += incrDirection;

                    // For cases where the parking spot is at the end of the street.
                    if ((currentCoordinatesIndex <= 0 && incrDirection == -1) || (currentCoordinatesIndex >= sideCartesianCoords.Count - 1 && incrDirection == 1))
                    {
                        break;
                    }

                    coordinatesToAdd.Add(sideCoords[currentCoordinatesIndex]);
                    cartesianCoordinatesToAdd.Add(sideCartesianCoords[currentCoordinatesIndex]);
                }

                signsToProcess.AddRange(posts.SelectMany(x => x.Signs).Select(x => new SelectedParkingSign() { Sign = x, MustBeAddedOnCurrent = false, }));
            }

            // Process parkings from last point in the list if there were coordinates previously.
            IEnumerable<SelectedParkingSign> lastSigns = [];
            if (coordinatesToAdd.Any())
            {
                lastSigns = ProcessSigns(signsToProcess, coordinatesToAdd, cartesianCoordinatesToAdd);

                currentCoordinatesIndex = currentCoordinatesIndex + incrDirection;
                coordinatesToAdd = [];
                cartesianCoordinatesToAdd = [];
            }

            // If we haven't still covered the whole street side, we must create that spot that reach to the end of the street.
            var hasMoreStreet = (incrDirection == 1 && currentCoordinatesIndex < sideCoords.Length - 1) || (incrDirection == -1 && currentCoordinatesIndex > 0);
            if (hasMoreStreet)
            {
                coordinatesToAdd = (incrDirection == 1 ? sideCoords.Skip(currentCoordinatesIndex) : sideCoords.Take(currentCoordinatesIndex).Reverse()).ToList();
                cartesianCoordinatesToAdd = (incrDirection == 1 ? sideCartesianCoords.Skip(currentCoordinatesIndex) : sideCartesianCoords.Take(currentCoordinatesIndex).Reverse()).ToList();

                ProcessSigns(lastSigns, coordinatesToAdd, cartesianCoordinatesToAdd, takeAll: true);
            }

            IEnumerable<SelectedParkingSign> ProcessSigns(IEnumerable<SelectedParkingSign> signsToProcess, List<Coordinates> coordinatesToAdd, List<Vector3> cartesianCoordinatesToAdd, bool takeAll = false)
            {
                IEnumerable<SelectedParkingSign> nexts = [];
                var currentSigns = signsToProcess;
                if (!takeAll)
                {
                    var processedParking = SplitSigns(signsToProcess, incrDirection > 0);
                    currentSigns = processedParking.Currents;
                    nexts = processedParking.Nexts;
                }

                currentSigns = FilterCurrents(currentSigns);

                var currentCode = currentSigns.Select(x =>
                {
                    var sign = x.Sign;
                    var code = sign.Code;

                    if (sign.AdditionalSign is not null)
                    {
                        code += "|" + sign.AdditionalSign.Code;
                    }

                    return code;
                }).Distinct().Order();

                // Only create the zone if the zone has different rule compared to previous.
                if (previousCode is null || !Enumerable.SequenceEqual(previousCode, currentCode))
                {
                    ParkingSpotData zoneToAdd;
                    if (currentCode.Any())
                    {
                        zoneToAdd = CreateSpot(
                            street: street,
                            isLeft: side.isLeft,
                            signsToProcess: currentSigns.Select(x => x.Sign),
                            coordinates: coordinatesToAdd,
                            cartesianCoordiantes: cartesianCoordinatesToAdd,
                            count: itemCreatedCount++
                        );
                    }
                    else
                    {
                        zoneToAdd = CreateUndeterminedSpot(
                            street: street,
                            isLeft: side.isLeft,
                            coordinates: coordinatesToAdd,
                            cartesianCoordinates: cartesianCoordinatesToAdd,
                            count: itemCreatedCount++
                        );
                    }

                    spots.Add(zoneToAdd);
                    previousCode = currentCode;
                }
                else
                {
                    // If the current zone is the same as previous, just append to the previous zone.
                    spots[spots.Count - 1].Append(
                        currentSigns.Select(s => ParkingSignWithRule.FromSignAndRule(s.Sign, _ruleFactory.Create(s.Sign))),
                        coordinatesToAdd,
                        cartesianCoordinatesToAdd);
                }

                return nexts;
            }
        }

        return spots.Select(z => z.ToSpot());
    }

    // The 2 most restrictive stop code possible in montreal.
    private const string NeverStopCode = "AD-TT";
    private const string NeverParkingCode = "SD-TT";

    // This method exists as to ensure that there aren't any useless parking sign. For instance, it make sense that if there's one of AD-TT or SD-TT that the other must be removed as they'll never be applicable anyway.
    private IEnumerable<SelectedParkingSign> FilterCurrents(IEnumerable<SelectedParkingSign> currents)
    {
        var neverStopSigns = currents.Where(x => x.Sign.Code.Equals(NeverStopCode, StringComparison.OrdinalIgnoreCase));
        if (neverStopSigns.Any())
        {
            return neverStopSigns;
        }

        var neverParkingSign = currents.Where(x => x.Sign.Code.Equals(NeverParkingCode, StringComparison.OrdinalIgnoreCase));
        if (neverParkingSign.Any())
        {
            return neverParkingSign;
        }

        return currents;
    }

    private record SelectedParkingSign
    {
        required public ParkingSign Sign { get; init; }

        required public bool MustBeAddedOnCurrent { get; init; } = false;
    }

    ParkingSpotData CreateSpot(StreetDetails street, bool isLeft, IEnumerable<ParkingSign> signsToProcess, List<Coordinates> coordinates, List<Vector3> cartesianCoordiantes, int count)
    {
        var finalSigns = signsToProcess
            .Select(s => ParkingSignWithRule.FromSignAndRule(s, _ruleFactory.Create(s)));

        return new ParkingSpotData(
          string.Format(CultureInfo.InvariantCulture, "{0}{1}_{2}", street.Identifier, isLeft ? 'l' : 'r', count),
          finalSigns,
          coordinates,
          cartesianCoordiantes,
          street.Name,
          street.MergedStreets
        );
    }

    private class ParkingSpotData
    {
        private Vector3? previousDirection = null;
        private Vector3? previousCartesianPoint = null;

        public ParkingSpotData(string identifier, IEnumerable<ParkingSignWithRule> signs, List<Coordinates> coordinates, List<Vector3> cartesianCoordinates, string streetName, IEnumerable<string> mergedStreets)
        {
            Identifier = identifier;
            StreetName = streetName;
            MergedStreets = mergedStreets;

            Signs = [];
            IndexingCoordinates = [];
            SimplifiedCoordinates = [];
            Append(signs, coordinates, cartesianCoordinates);
        }

        public ParkingSpotData(string identifier, List<Coordinates> coordinates, List<Vector3> cartesianCoordinates, string streetName, IEnumerable<string> mergedStreets)
        {
            Identifier = identifier;
            StreetName = streetName;
            IsUndetermined = true;
            MergedStreets = mergedStreets;

            Signs = [];
            IndexingCoordinates = [];
            SimplifiedCoordinates = [];
            Append([], coordinates, cartesianCoordinates);
        }

        public string Identifier { get; }

        public List<ParkingSignWithRule> Signs { get; private set; }

        public List<Coordinates> IndexingCoordinates { get; private set; }

        public List<Coordinates> SimplifiedCoordinates { get; private set; }

        public string StreetName { get; private set; }

        public IEnumerable<string> MergedStreets { get; init; }

        public bool IsUndetermined { get; } = false;

        public void Append(IEnumerable<ParkingSignWithRule> signs, List<Coordinates> coordinates, List<Vector3> cartesianCoordinates)
        {
            // Avoid adding the same parking multiple times. (possible if it applies to multiple part of a zone)
            foreach (var p in signs)
            {
                if (!Signs.Contains(p))
                {
                    Signs.Add(p);
                }
            }

            Vector3? lastAddedCartesian = previousCartesianPoint;

            IndexingCoordinates.AddRange(coordinates);

            for (var i = 0; i < cartesianCoordinates.Count; i++)
            {
                var currentPoint = cartesianCoordinates[i];

                if (previousCartesianPoint is null)
                {
                    SimplifiedCoordinates.Add(coordinates[i]);
                    previousCartesianPoint = currentPoint;
                    previousDirection = null;
                    lastAddedCartesian = currentPoint;
                    continue;
                }

                var currentDirection = currentPoint.Substract(previousCartesianPoint).Normalize();

                bool directionChanged = previousDirection is null || !currentDirection.Equals(previousDirection);

                if (directionChanged)
                {
                    SimplifiedCoordinates.Add(coordinates[i]);
                    lastAddedCartesian = currentPoint;
                }

                previousDirection = currentDirection;
            }


            if (SimplifiedCoordinates.Last() != coordinates.Last())
            {
                SimplifiedCoordinates.Add(coordinates.Last());
                previousCartesianPoint = cartesianCoordinates.Last();
            }
        }

        public ParkingSpot ToSpot()
        {
            return new ParkingSpot(
                identifier: Identifier,
                signs: Signs.OrderBy(s => s.Rule, new MostRestrictiveRuleComparer()),
                simplifiedCoordinates: SimplifiedCoordinates,
                indexingCoordinates: IndexingCoordinates,
                streetName: StreetName,
                mergedStreets: MergedStreets,
                isUndertermined: IsUndetermined);
        }
    }

    private MultipleParkingSelection SplitSigns(IEnumerable<SelectedParkingSign> spots, bool isAscending)
    {
        List<SelectedParkingSign> currents = [];
        List<SelectedParkingSign> nexts = [];

        foreach (var s in spots)
        {
            if (s.MustBeAddedOnCurrent)
            {
                currents.Add(s);
                continue;
            }

            var currentSign = s.Sign;

            // No arrow means it apply on both side of the parking post.
            if (currentSign.IsArrowPostForward == null && currentSign.IsArrowPostLeft == null)
            {
                currents.Add(s);
                nexts.Add(s);

                continue;
            }

            // If the horizontal arrow points to the sidewalk, it means that it apply before the post. Otherwise, it applies after.
            if (currentSign.IsArrowPostLeft is not null)
            {
                if ((isAscending && currentSign.IsArrowPostLeft.Value) || (!isAscending && !currentSign.IsArrowPostLeft.Value))
                {
                    currents.Add(s);
                }
                else
                {
                    nexts.Add(s);
                }
                continue;
            }

            // I'm not sure about this one, but I assume if the arrow is pointing forward, it means it applies after
            if (currentSign.IsArrowPostForward is not null)
            {
                if (currentSign.IsArrowPostForward.Value)
                {
                    nexts.Add(s);
                }
                else
                {
                    currents.Add(s);
                }
                continue;
            }
        }

        return new MultipleParkingSelection(currents, nexts);
    }

    private record MultipleParkingSelection(IEnumerable<SelectedParkingSign> Currents, IEnumerable<SelectedParkingSign> Nexts);
}
