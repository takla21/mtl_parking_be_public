namespace MTLParking.Backend.Database;

public class RuleModel
{
    required public string ParkingCode { get; init; }

    public bool CanPark { get; init; } = false;

    public bool IsOnlyDelivery { get; init; } = false;

    public bool HasExemptions { get; init; } = false;

    public IEnumerable<ParkingExclusionModelType>? ExcludedVehicleType { get; init; }

    public bool HaveToPay { get; init; } = false;

    public IEnumerable<RulesTimesModel>? Times { get; init; }

    public RuleDateModel? StartDate { get; init; }

    public RuleDateModel? EndDate { get; init; }

    public bool HasProhibitedPeriods { get; init; } = false;

    public bool IsSchoolDays { get; init; } = false;

    // TODO find a way to utilize this.
    public bool ApplyRulesToOtherSide { get; init; } = false;

    public IEnumerable<DayOfWeekModel>? DayOfWeekApplied { get; init; }

    public TimeSpan? MaxTimeToStay { get; init; }
}

public record RulesTimesModel(TimeOnly Start, TimeOnly End);

public record RuleDateModel(int Month, int Day);

public enum ParkingExclusionModelType
{
    Taxi,
    Handicap,
    Electric,
    MotorBike,
    Bike,
    RV
}

public enum DayOfWeekModel
{
    Monday,
    Tuesday,
    Wednesday,
    Thursday,
    Friday,
    Saturday,
    Sunday,
}