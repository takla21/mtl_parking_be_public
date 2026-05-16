using MTLParking.Backend.Database;

namespace MTLParking.Backend.Business;

public record Rule
{
    public RuleModel ToModel()
    {
        return new RuleModel()
        {
            ParkingCode = ParkingCode,
            CanPark = CanPark,
            IsOnlyDelivery = IsOnlyDelivery,
            HasExemptions = HasExemptions,
            ExcludedVehicleType = ExcludedVehicleType?.Select(x => (ParkingExclusionModelType)x),
            HaveToPay = HaveToPay,
            Times = Times?.Select(x => x.ToModel()),
            StartDate = StartDate?.ToModel(),
            EndDate = EndDate?.ToModel(),
            HasProhibitedPeriods = HasProhibitedPeriods,
            IsSchoolDays = IsSchoolDays,
            ApplyRulesToOtherSide = ApplyRulesToOtherSide,
            DayOfWeekApplied = DayOfWeekApplied?.Select(x => (DayOfWeekModel)x),
            MaxTimeToStay = MaxTimeToStay,
        };
    }

    required public string ParkingCode { get; init; }

    public bool CanPark { get; init; } = false;

    public bool IsOnlyDelivery { get; init; } = false;

    public bool HasExemptions { get; init; } = false;

    public IEnumerable<ParkingExclusionType>? ExcludedVehicleType { get; init; }

    public bool HaveToPay { get; init; } = false;

    public IEnumerable<RulesTimes>? Times { get; init; }

    public RuleDate? StartDate { get; init; }

    public RuleDate? EndDate { get; init; }

    public bool IsSchoolDays { get; init; } = false;

    public bool HasProhibitedPeriods { get; init; } = false;

    // TODO find a way to utilize this.
    public bool ApplyRulesToOtherSide { get; init; } = false;

    public IEnumerable<DayOfWeek>? DayOfWeekApplied { get; init; }

    public TimeSpan? MaxTimeToStay { get; init; }
}

public record RulesTimes(TimeOnly Start, TimeOnly End)
{
    public RulesTimesModel ToModel() => new RulesTimesModel(Start, End);

    public TimeSpan Difference => End - Start;
}

public record RuleDate(int Month, int Day)
{
    public RuleDateModel ToModel() => new RuleDateModel(Month: Month, Day: Day);
}

public enum ParkingExclusionType
{
    Taxi,
    Handicap,
    Electric,
    MotorBike,
    Bike,
    RV
}

public enum DayOfWeek
{
    Monday,
    Tuesday,
    Wednesday,
    Thursday,
    Friday,
    Saturday,
    Sunday,
}