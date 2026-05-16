using MTLParking.Backend.ExternalApis;

namespace MTLParking.Backend.Business;

public record Street
{
    public static Street FromData(StreetData data)
    {
        return new Street()
        {
            Identifier = data.Identifier,
            Way = data.Direction == 0 ? StreetWay.TwoWay : StreetWay.OneWay,
            IsAscending = data.IsAscending,
            LeftDistrict = data.LeftDistrict,
            RightDistrict = data.RightDistrict,
            Name = data.Name,
            IsParkingPossible = data.IsParkingPossible,
            Coordinates = data.Coordinates,
            MergedStreets = data.MergedStreets,
            Left = data.Left is null ? null : StreetSide.FromData(data.Left),
            Right = data.Right is null ? null : StreetSide.FromData(data.Right),
        };
    }

    required public string Identifier { get; init; }

    required public StreetWay Way { get; init; }

    required public bool IsAscending { get; init; }

    public string? LeftDistrict { get; init; }

    public string? RightDistrict { get; init; }

    required public string Name { get; init; }

    required public bool IsParkingPossible { get; init; }

    required public IEnumerable<Coordinates> Coordinates { get; init; }

    required public IEnumerable<string> MergedStreets { get; init; }

    public StreetSide? Left { get; init; }

    public StreetSide? Right { get; init; }
}

public record StreetSide
{
    public static StreetSide FromData(StreetSideData data)
    {
        return new StreetSide() { Coordinates = data.Coordinates, IsOnMedianStripSide = data.IsOnMedianStripSide, };
    }

    required public IEnumerable<Coordinates> Coordinates { get; init; }

    required public bool IsOnMedianStripSide { get; init; }
}
public enum StreetWay
{
    OneWay,
    TwoWay,
}