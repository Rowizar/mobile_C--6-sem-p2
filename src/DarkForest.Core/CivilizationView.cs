namespace DarkForest.Core;

/// <summary>
/// A read-only projection of a civilization's own state, handed to its strategy
/// each tick. The strategy sees itself in full but never sees another
/// civilization's strategy or true state — that hidden information is thesis #2
/// (intentions cannot be verified). Everything a strategy knows about others
/// arrives separately as stale <see cref="KnownContact"/> values.
/// </summary>
public sealed record CivilizationView(
    int Id,
    Star Star,
    double TechLevel,
    DevelopmentPosture CurrentPosture,
    IReadOnlyList<Star> ColonizableNeighbors)
{
    /// <summary>Shorthand for the civilization's own (exact) position.</summary>
    public Position Position => Star.Position;
}
