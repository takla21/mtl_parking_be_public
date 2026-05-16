using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public class StreetDetails
{
    public StreetDetails(Street street, StreetCoordinatesInformation? left, StreetCoordinatesInformation? right)
    {
        Identifier = street.Identifier;
        Way = street.Way;
        IsAscending = street.IsAscending;
        IsParkingPossible = street.IsParkingPossible;
        Name = street.Name;
        Coordinates = street.Coordinates;
        MergedStreets = street.MergedStreets;
        Left = left;
        Right = right;
    }

    public string Identifier { get; }

    public StreetWay Way { get; }

    public bool IsAscending { get; }

    public bool IsParkingPossible { get; }

    public string Name { get; }

    public IEnumerable<Coordinates> Coordinates { get; }

    public IEnumerable<string> MergedStreets { get; }

    public StreetCoordinatesInformation? Left { get; }

    public StreetCoordinatesInformation? Right { get; }

    public override bool Equals(object? obj)
    {
        var other = obj as StreetDetails;
        return Identifier == other?.Identifier;
    }

    public override int GetHashCode()
    {
        return Identifier.GetHashCode();
    }
}

public class StreetCoordinatesInformation
{
    private readonly double _stepDistance;

    public StreetCoordinatesInformation(IEnumerable<Coordinates> coordinates, double stepDistance, bool isOnMedianStripSide)
    {
        _stepDistance = stepDistance;
        Coordinates = coordinates;
        IsOnMedianStripSide = isOnMedianStripSide;
        CartesianCoordinates = coordinates.Select(x => x.ConvertLatLngToCartesian());
    }

    public bool IsOnMedianStripSide { get; }

    public IEnumerable<Coordinates> Coordinates { get; }

    public IEnumerable<Vector3> CartesianCoordinates { get; }

    private IEnumerable<Coordinates>? _extrapolatedCoordinatesCache;
    public IEnumerable<Coordinates> ExtrapolatedCoordinates
    {
        get
        {
            if (_extrapolatedCoordinatesCache == null)
            {
                GenerateExtrapolatedCoordinates();
            }

            return _extrapolatedCoordinatesCache!;
        }
    }

    private List<Vector3>? _extrapolatedCartesianCoordinatesCache;
    public List<Vector3> ExtrapolatedCartesianCoordinates
    {
        get
        {
            if (_extrapolatedCartesianCoordinatesCache == null)
            {
                GenerateExtrapolatedCoordinates();
            }

            return _extrapolatedCartesianCoordinatesCache!;
        }
    }

    private void GenerateExtrapolatedCoordinates()
    {
        _extrapolatedCartesianCoordinatesCache = new List<Vector3>();
        List<Coordinates> coordinatesCoordinates = [];

        using var cartesianEnumerator = CartesianCoordinates.GetEnumerator();
        if (!cartesianEnumerator.MoveNext())
        {
            _extrapolatedCoordinatesCache = new List<Coordinates>();
            return;
        }

        using var coordinatesEnumerator = Coordinates.GetEnumerator();
        coordinatesEnumerator.MoveNext();

        var currentPoint = cartesianEnumerator.Current;
        _extrapolatedCartesianCoordinatesCache.Add(currentPoint);
        coordinatesCoordinates.Add(coordinatesEnumerator.Current);

        while (cartesianEnumerator.MoveNext())
        {
            coordinatesEnumerator.MoveNext();

            Vector3 destination = cartesianEnumerator.Current;
            Vector3 totalDistance = destination.Substract(currentPoint);
            Vector3 direction = totalDistance.Normalize();
            Vector3 step = direction.Multiply(_stepDistance);

            double remainingDistance = totalDistance.Magnitude();

            // if distance is already lower than limit, simply add the destination and move on.
            if (remainingDistance <= _stepDistance)
            {
                _extrapolatedCartesianCoordinatesCache.Add(destination);
                coordinatesCoordinates.Add(coordinatesEnumerator.Current);
                currentPoint = destination;

                continue;
            }

            while (remainingDistance > _stepDistance)
            {
                currentPoint = currentPoint.Add(step);
                remainingDistance -= _stepDistance;
                _extrapolatedCartesianCoordinatesCache.Add(currentPoint);
                coordinatesCoordinates.Add(currentPoint.ConvertCartesianToLatLng());
            }

            _extrapolatedCartesianCoordinatesCache.Add(destination);
            coordinatesCoordinates.Add(coordinatesEnumerator.Current);

            currentPoint = destination;
        }

        _extrapolatedCoordinatesCache = coordinatesCoordinates;
    }
}