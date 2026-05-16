namespace MTLParking.Backend.ExternalApis;

public record StreetData
{
    public StreetData(
        string identifier,
        int direction,
        string? leftDistrict,
        string? rightDistrict,
        string name,
        string? type,
        bool isParkingPossible,
        int startNumber,
        int endNumber,
        IEnumerable<Coordinates> coordinates,
        StreetSideData? left,
        StreetSideData? right)
    {
        Identifier = identifier;
        Direction = direction;
        LeftDistrict = leftDistrict;
        RightDistrict = rightDistrict;
        Name = name;
        Type = type;
        IsParkingPossible = isParkingPossible;
        Coordinates = coordinates;
        StartNumber = startNumber;
        EndNumber = endNumber;
        Left = left;
        Right = right;
        if (direction == 0)
        {
            IsAscending = (EndNumber - StartNumber) > 0;
        }
        else
        {
            IsAscending = direction > 0;
        }
        MergedStreets = [];
    }
    public string Identifier { get; init; }

    public int Direction { get; init; }

    public bool IsAscending { get; init; }

    public string? LeftDistrict { get; init; }

    public string? RightDistrict { get; init; }

    public string? Type { get; init; }

    public string Name { get; init; }

    public bool IsParkingPossible { get; init; }

    public IEnumerable<string> MergedStreets { get; init; }

    public IEnumerable<Coordinates> Coordinates { get; init; }

    public int StartNumber { get; init; }

    public int EndNumber { get; init; }

    public StreetSideData? Left { get; init; }

    public StreetSideData? Right { get; init; }
}

public record StreetSideData
{
    public StreetSideData(IEnumerable<Coordinates> coordinates, bool isOnMedianStripSide, int startNumber, int endNumber, int direction)
    {
        Coordinates = coordinates;
        if (direction == 0)
        {
            IsAscending = (endNumber - startNumber) > 0;
        }
        else
        {
            IsAscending = direction > 0;
        }
        IsOnMedianStripSide = isOnMedianStripSide;
    }

    public IEnumerable<Coordinates> Coordinates { get; init; }

    public bool IsAscending { get; init; }

    public bool IsOnMedianStripSide { get; init; }
}
