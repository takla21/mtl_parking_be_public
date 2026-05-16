namespace MtlParking.Backend.Functions;

public record ResilienceConfiguration
{
    public int MaxRetryAttempts { get; init; } = 5;

    public TimeSpan Delay { get; init; } = TimeSpan.FromMilliseconds(500);

    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
}