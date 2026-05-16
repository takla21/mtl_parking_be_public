namespace MTLParking.Backend.ExternalApis;

public record Coordinates : IComparable<Coordinates>
{
    public Coordinates(double latitude, double longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    // Empty constructor to fix deserialization issues with cosmosdb.
    // TODO : find a way to remove warnings for non null properties.
    public Coordinates()
    {
    }

    public double Latitude { get; init; }

    public double Longitude { get; init; }

    public int CompareTo(Coordinates? other)
    {
        if (other is null) return 1;

        int latitudeComparison = Latitude.CompareTo(other.Latitude);
        if (latitudeComparison != 0)
            return latitudeComparison;

        return Longitude.CompareTo(other.Longitude);
    }
}
