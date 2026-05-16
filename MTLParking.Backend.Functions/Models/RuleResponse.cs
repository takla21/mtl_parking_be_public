using MTLParking.Backend.Database;

namespace MTLParking.Backend.Functions;

public record RuleResponse
{
    public static RuleResponse FromModel(RuleModel model)
    {
        return new RuleResponse()
        {
            ParkingCode = model.ParkingCode,
            CanPark = model.CanPark,
            IsOnlyDelivery = model.IsOnlyDelivery,
            HasExemptions = model.HasExemptions,
            HaveToPay = model.HaveToPay,
            HasProhibitedPeriods = model.HasProhibitedPeriods,
            IsSchoolDays = model.IsSchoolDays,
            ExcludedVehicleType = model.ExcludedVehicleType?.Select(x => (ParkingExclusionResponseType)x),
            Times = model.Times?.Select(x => new RulesTimesResponse(x.Start, x.End)),
            StartDate = model.StartDate is null ? null : RuleDateResponse.FromModel(model.StartDate),
            EndDate = model.EndDate is null ? null : RuleDateResponse.FromModel(model.EndDate),
            DayOfWeekApplied = model.DayOfWeekApplied?.Select(x => (DayOfWeekResponse)x),
            MaxTimeToStay = model.MaxTimeToStay,
        };
    }

    required public string ParkingCode { get; init; }

    required public bool CanPark { get; init; }

    required public bool IsOnlyDelivery { get; init; }

    required public bool HasExemptions { get; init; }

    required public bool HaveToPay { get; init; }

    required public bool HasProhibitedPeriods { get; init; }

    public bool IsSchoolDays { get; init; } = false;

    public IEnumerable<ParkingExclusionResponseType>? ExcludedVehicleType { get; init; }

    public IEnumerable<RulesTimesResponse>? Times { get; init; }

    public RuleDateResponse? StartDate { get; init; }

    public RuleDateResponse? EndDate { get; init; }

    public IEnumerable<DayOfWeekResponse>? DayOfWeekApplied { get; init; }

    public TimeSpan? MaxTimeToStay { get; init; }
}

public record RulesTimesResponse(TimeOnly Start, TimeOnly End);

public record RuleDateResponse(int Month, int Day)
{
    public static RuleDateResponse FromModel(RuleDateModel model)
    {
        return new RuleDateResponse(Month: model.Month, Day: model.Day);
    }
}

public enum ParkingExclusionResponseType
{
    Taxi,
    Handicap,
    Electric,
    MotorBike,
    Bike,
    RV
}

public enum DayOfWeekResponse
{
    Monday,
    Tuesday,
    Wednesday,
    Thursday,
    Friday,
    Saturday,
    Sunday,
}
