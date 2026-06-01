namespace DarkForest.Core;

/// <summary>
/// The summary of a finished run, serialized to JSON/CSV. Holds what the phase
/// diagram needs — survivors by strategy against the starting population — plus
/// the aggregate event counters that describe how the run played out. The full
/// per-tick series lives separately on the engine as snapshots; this is the
/// distilled outcome.
/// </summary>
public sealed record SimulationResult(
    int Seed,
    SimulationMode Mode,
    int TicksRun,
    IReadOnlyDictionary<string, int> InitialByStrategy,
    IReadOnlyDictionary<string, int> SurvivorsByStrategy,
    int TotalStrikesLaunched,
    int TotalCivilizationsDestroyed,
    int TotalTechExplosions);
