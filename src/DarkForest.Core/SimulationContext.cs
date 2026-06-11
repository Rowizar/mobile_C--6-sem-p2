namespace DarkForest.Core;

/// <summary>
/// Per-tick context shared with every strategy: the current tick, the active
/// mode, and the curated tunables strategies reason about. Strategies receive
/// this instead of the full <c>SimulationConfig</c> so they stay decoupled from
/// engine internals and depend only on what a decision legitimately needs.
/// </summary>
public sealed record SimulationContext(
    int CurrentTick,
    SimulationMode Mode,
    double ThreatTechThreshold)
{
    /// <summary>Bounds of the Hider's personal fear memory span (see config).</summary>
    public int HiderFearMemoryMinTicks { get; init; } = 60;

    public int HiderFearMemoryMaxTicks { get; init; } = 100;

    /// <summary>
    /// A detected other counts as a meaningful threat once its perceived tech
    /// level reaches this. Both Hider (whether to lay low) and Hunter (whether to
    /// strike) test contacts against it.
    /// </summary>
    public bool IsThreat(KnownContact contact) => contact.PerceivedTechLevel >= ThreatTechThreshold;
}
