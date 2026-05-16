using System.Text.Json;

namespace MTLParking.Backend.ExternalApis;

public record ResultData<T>(IEnumerable<T> Features)
{
}

public abstract record FeatureItemBase
{
    required public string Type { get; init; }
}

public sealed record FeaturePointItemBase : FeatureItemBase
{
    required public double[] Coordinates { get; init; }
}

public sealed record FeatureLineItemBase : FeatureItemBase
{
    required public List<double[]> Coordinates { get; init; }
}

public sealed record DynamicFeatureItemBase : FeatureItemBase
{
    // If we put object, it will cast itself to JsonElement anyway...
    required public JsonElement[] Coordinates { get; init; }
}