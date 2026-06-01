namespace DarkForest.Core;

/// <summary>
/// Maps canonical strategy names to fresh strategy instances. Lives in Core so
/// the CLI and the GUI resolve names the same way. Strategies are stateless, but
/// a new instance per call keeps callers free to treat them as owned.
/// </summary>
public static class StrategyCatalog
{
    /// <summary>The known strategy names, in a stable order.</summary>
    public static IReadOnlyList<string> Names { get; } = new[] { "Broadcaster", "Hider", "Hunter" };

    /// <summary>Create a strategy by name (case-insensitive). Throws if the name is unknown.</summary>
    public static ICivilizationStrategy Create(string name) => name.Trim().ToLowerInvariant() switch
    {
        "broadcaster" => new BroadcasterStrategy(),
        "hider" => new HiderStrategy(),
        "hunter" => new HunterStrategy(),
        _ => throw new ArgumentException($"Unknown strategy '{name}'. Known: broadcaster, hider, hunter."),
    };
}
