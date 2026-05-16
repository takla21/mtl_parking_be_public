namespace MTLParking.Backend.Database;

public record MobileVersionModel
{
    public required string Version { get; init; }

    public DateTimeOffset? StartDate { get; init; }
}
