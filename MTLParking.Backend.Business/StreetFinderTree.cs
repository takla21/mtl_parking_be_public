using Microsoft.Azure.Cosmos.Serialization.HybridRow;

namespace MTLParking.Backend.Business;

public class StreetFinderTree
{
    public StreetTreeItem Current { get; }

    public StreetFinderTree(IEnumerable<StreetDetails> items)
    {
        Current = GenerateTree(items.SelectMany(street =>
        {
            var l = street.Left?.ExtrapolatedCartesianCoordinates ?? [];
            var r = street.Right?.ExtrapolatedCartesianCoordinates ?? [];
            // TODO : reintegrate median in the tree once we can figure out a proper way to handle them.
            var le = street.Left?.IsOnMedianStripSide ?? true ? [] : l.Select((coords, index) => new StreetItem(street, IsLeft: true, index, coords));
            var re = street.Right?.IsOnMedianStripSide ?? true ? [] :  r.Select((coords, index) => new StreetItem(street, IsLeft: false, index, coords));
            return le.Concat(re);
        }))!;
    }

    private StreetTreeItem? GenerateTree(IEnumerable<StreetItem> items, int depth = 0)
    {
        if (!items.Any()) return null; // Handle empty input

        var axis = depth % 3;
        var orderedItems = items.OrderBy(x => axis switch
        {
            0 => x.Point.X,
            1 => x.Point.Y,
            2 => x.Point.Z,
            _ => throw new InvalidOperationException("Unknown axis " + axis),
        }).ToArray();

        if (orderedItems.Length == 1)
        {
            var lastItem = orderedItems[0];
            return new StreetTreeItem(
                Median: lastItem,
                Left: null,
                Right: null
            );
        }

        var middleIndex = orderedItems.Length / 2;

        // Adjust for even count
        if (orderedItems.Length % 2 == 0)
        {
            middleIndex--;
        }
        var median = orderedItems[middleIndex];

        return new StreetTreeItem(
            Median: median,
            Left: GenerateTree(items: orderedItems.Take(middleIndex), depth: depth + 1),
            Right: orderedItems.Length > middleIndex + 1
                ? GenerateTree(orderedItems.Skip(middleIndex + 1), depth + 1)
                : null
        );
    }

    public NearestStreet? GetNearestStreet(Vector3 target)
    {
        var result = GetNearestPoint(target, Current);
        var search = result.Item;

        if (search is null)
        {
            return null;
        }

        return new NearestStreet(item: search.Median, distance: Math.Sqrt(result.DistanceSquared));
    }

    private SearchItem GetNearestPoint(Vector3 target, StreetTreeItem item, int depth = 0)
    {
        if (item is null)
        {
            return new SearchItem(int.MaxValue);
        }

        // Compute distance to the current node
        var currentDist = target.Substract(item.Median.Point).DistanceSquared();

        // Start with the current node as a potential best.
        var best = new SearchItem(currentDist, item);

        var axis = depth % 3;
        var targetValue = axis switch
        {
            0 => target.X,
            1 => target.Y,
            2 => target.Z,
            _ => throw new InvalidOperationException("Unknown axis " + axis),
        };

        var medianValue = axis switch
        {
            0 => item.Median.Point.X,
            1 => item.Median.Point.Y,
            2 => item.Median.Point.Z,
            _ => throw new InvalidOperationException("Unknown axis " + axis),
        };

        // Determine the primary and secondary subtrees
        var (firstSubtree, secondSubtree) = targetValue < medianValue
            ? (item.Left, item.Right)
            : (item.Right, item.Left);

        // Search the primary subtree first
        if (firstSubtree is not null)
        {
            var bestFromFirst = GetNearestPoint(target, firstSubtree, depth + 1);
            if (bestFromFirst.DistanceSquared < best.DistanceSquared)
            {
                best = bestFromFirst;
            }
        }

        // Check if we need to search the other subtree
        var splitDist = (targetValue - medianValue) * (targetValue - medianValue);
        if (splitDist < best.DistanceSquared && secondSubtree is not null)
        {
            var bestFromSecond = GetNearestPoint(target, secondSubtree, depth + 1);
            if (bestFromSecond.DistanceSquared < best.DistanceSquared)
            {
                best = bestFromSecond;
            }
        }

        return best;
    }

    private record SearchItem
    {
        public StreetTreeItem? Item { get; init; }

        public double DistanceSquared { get; init; }

        public SearchItem(double distanceSquared, StreetTreeItem? item = null)
        {
            DistanceSquared = distanceSquared;
            Item = item;
        }
    }
}

public record NearestStreet
{
    public NearestStreet(StreetItem item, double distance)
    {
        Street = item.Street;
        IsLeft = item.IsLeft;
        Index = item.Index;
        Distance = distance;
    }

    public StreetDetails Street { get; init; }

    public bool IsLeft { get; init; }

    public int Index { get; init; }

    public double Distance { get; init; }
}

public record StreetTreeItem(StreetItem Median, StreetTreeItem? Left, StreetTreeItem? Right);

public record StreetItem(StreetDetails Street, bool IsLeft, int Index, Vector3 Point);