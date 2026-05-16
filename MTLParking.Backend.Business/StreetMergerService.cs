using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public interface IStreetMergerService
{
    public IEnumerable<StreetData> MergeStreets(IEnumerable<StreetData> streetsToProcess);
}

public class StreetMergerService : IStreetMergerService
{
    public IEnumerable<StreetData> MergeStreets(IEnumerable<StreetData> streetData)
    {
        return streetData
            .GroupBy(x => x.Name)
            .SelectMany((group) =>
            {
                var streets = new List<StreetData>();

                var orderedStreets = group.OrderBy(x => x.Coordinates.First());

                foreach (var current in orderedStreets)
                {
                    var cLeftFirst = current.Left?.Coordinates.First();
                    var cLeftLast = current.Left?.Coordinates.Last();
                    var cRightFirst = current.Right?.Coordinates.First();
                    var cRightLast = current.Right?.Coordinates.Last();

                    var existingStreet = streets
                        .FirstOrDefault(street =>
                        {
                            var sLeftFirst = street.Left?.Coordinates.First();
                            var sLeftLast = street.Left?.Coordinates.Last();
                            var sRightFirst = street.Right?.Coordinates.First();
                            var sRightLast = street.Right?.Coordinates.Last();

                            return ((cLeftFirst is not null && cLeftLast is not null && sLeftFirst is not null && sLeftLast is not null) && (sLeftFirst == cLeftLast || sLeftLast == cLeftFirst)) ||
                                ((cRightFirst is not null && cRightLast is not null && sRightFirst is not null && sRightLast is not null) && (sRightFirst == cRightLast || sRightLast == cRightFirst));
                        });

                    if (existingStreet != null && existingStreet.IsAscending == current.IsAscending && existingStreet.Direction == current.Direction)
                    {
                        streets.Remove(existingStreet);

                        var sLeftFirst = existingStreet.Left?.Coordinates.First();
                        var sLeftLast = existingStreet.Left?.Coordinates.Last();
                        var sRightFirst = existingStreet.Right?.Coordinates.First();
                        var sRightLast = existingStreet.Right?.Coordinates.Last();

                        // Add all merged street identifier for debugging purposes.
                        List<string> allMergedStreets = [];
                        if (current.MergedStreets.Any())
                        {
                            allMergedStreets.AddRange(current.MergedStreets);
                        }
                        else

                        {
                            allMergedStreets.Add(current.Identifier);
                        }

                        if (existingStreet.MergedStreets.Any())
                        {
                            allMergedStreets.AddRange(existingStreet.MergedStreets);
                        }
                        else
                        {
                            allMergedStreets.Add(existingStreet.Identifier);
                        }

                        var mergedStreet = existingStreet with
                        {
                            Identifier = Guid.NewGuid().ToString(),
                            MergedStreets = allMergedStreets
                        };

                        mergedStreet = MergeStreetNumbers(mergedStreet, existingStreet, current);

                        var newCurrent = current;
                        var wasLeftUpdated = false;
                        if ((cLeftFirst is not null && cLeftLast is not null && sLeftFirst is not null && sLeftLast is not null) && (sLeftFirst == cLeftLast || cLeftFirst == sLeftLast))
                        {
                            var intersection = sLeftFirst == cLeftLast ? sLeftFirst : cLeftFirst;
                            mergedStreet = mergedStreet with
                            {
                                Left = existingStreet.Left! with { Coordinates = MergeSideCoordinates(current.Left!.Coordinates, existingStreet.Left!.Coordinates, intersection, mergedStreet.IsAscending) },
                                Right = null,
                            };

                            wasLeftUpdated = true;
                            existingStreet = existingStreet with { Left = null };
                            newCurrent = newCurrent with { Left = null };
                        }

                        if ((cRightFirst is not null && cRightLast is not null && sRightFirst is not null && sRightLast is not null) && (sRightFirst == cRightLast || cRightFirst == sRightLast))
                        {
                            var intersection = sRightFirst == cRightLast ? sRightFirst : cRightFirst;
                            mergedStreet = mergedStreet with
                            {
                                Right = existingStreet.Right! with { Coordinates = MergeSideCoordinates(current.Right!.Coordinates, existingStreet.Right!.Coordinates, intersection, mergedStreet.IsAscending) },
                                Left = wasLeftUpdated ? mergedStreet.Left : null,
                            };

                            existingStreet = existingStreet with { Right = null };
                            newCurrent = newCurrent with { Right = null };
                        }

                        mergedStreet = mergedStreet with
                        {
                            Coordinates = MergeCoordinates(existingStreet.Coordinates, current.Coordinates, mergedStreet.IsAscending)
                        };

                        if (existingStreet.Left is not null || existingStreet.Right is not null)
                        {
                            streets.Add(existingStreet);
                        }
                        if (newCurrent.Left is not null || newCurrent.Right is not null)
                        {
                            streets.Add(newCurrent);
                        }
                        streets.Add(mergedStreet);
                    }
                    else
                    {
                        streets.Add(current);
                    }
                }

                return streets;
            });
    }

    private IEnumerable<Coordinates> MergeCoordinates(IEnumerable<Coordinates> first, IEnumerable<Coordinates> second, bool isAscending)
    {
        var newCoordinates = first.Concat(second).Distinct();

        return isAscending ? newCoordinates.Order() : newCoordinates.OrderDescending();
    }

    private IEnumerable<Coordinates> MergeSideCoordinates(
        IEnumerable<Coordinates> first,
        IEnumerable<Coordinates> second,
        Coordinates intersectionPoint,
        bool isAscending)
    {
        var firstList = first.ToList();
        var secondList = second.ToList();

        bool firstStarts = firstList.First() == intersectionPoint;
        bool firstEnds = firstList.Last() == intersectionPoint;
        bool secondStarts = secondList.First() == intersectionPoint;
        bool secondEnds = secondList.Last() == intersectionPoint;

        IEnumerable<Coordinates> merged;

        if (isAscending)
        {
            if (firstEnds && secondStarts)
            {
                merged = firstList.Concat(secondList.Skip(1));
            }
            else if (secondEnds && firstStarts)
            {
                merged = secondList.Concat(firstList.Skip(1));
            }
            else
            {
                // fallback: pick a default direction
                merged = firstList.Concat(secondList);
            }
        }
        else
        {
            if (firstStarts && secondEnds)
            {
                merged = secondList.Concat(firstList.Skip(1));
            }
            else if (secondStarts && firstEnds)
            {
                merged = firstList.Concat(secondList.Skip(1));
            }
            else
            {
                // fallback: pick a default direction
                merged = secondList.Concat(firstList);
            }
        }

        return merged;
    }

    private StreetData MergeStreetNumbers(StreetData mergedResult, StreetData first, StreetData second)
    {
        if (first.StartNumber + 2 == second.EndNumber || first.StartNumber - 2 == second.EndNumber)
        {
            return mergedResult with
            {
                StartNumber = second.StartNumber,
                EndNumber = first.EndNumber,
            };
        }
        else
        {
            return mergedResult with
            {
                StartNumber = first.StartNumber,
                EndNumber = second.EndNumber,
            };
        }
    }
}
