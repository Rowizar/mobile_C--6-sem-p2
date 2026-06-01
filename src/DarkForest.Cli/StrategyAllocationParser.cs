using DarkForest.Core;

namespace DarkForest.Cli;

/// <summary>
/// Parses the <c>--strategies</c> spec, e.g. "hider:5,hunter:3,broadcaster:2",
/// into starting allocations. Strategy names are resolved through the Core
/// <see cref="StrategyCatalog"/> so the CLI and GUI agree on names.
/// </summary>
internal static class StrategyAllocationParser
{
    public static IReadOnlyList<StrategyAllocation> Parse(string spec)
    {
        var allocations = new List<StrategyAllocation>();
        foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var nameAndCount = part.Split(':');
            if (nameAndCount.Length != 2 || !int.TryParse(nameAndCount[1], out var count) || count < 0)
                throw new FormatException($"Invalid strategy spec '{part}'. Use name:count, e.g. hider:5.");

            allocations.Add(new StrategyAllocation(StrategyCatalog.Create(nameAndCount[0]), count));
        }

        if (allocations.Count == 0 || allocations.Sum(a => a.Count) == 0)
            throw new FormatException("No civilizations specified — at least one strategy must have a positive count.");

        return allocations;
    }
}
