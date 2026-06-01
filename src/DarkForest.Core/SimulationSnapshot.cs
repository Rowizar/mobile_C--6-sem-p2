namespace DarkForest.Core;

/// <summary>
/// An immutable readout of the world at the end of one tick — the unit the GUI
/// charts, the CLI streams to CSV, and tests compare for determinism. Per-tick
/// snapshots are value records, so two runs of the same seed produce equal
/// snapshot sequences.
/// </summary>
public sealed record SimulationSnapshot(
    int Tick,
    IReadOnlyDictionary<string, int> AliveByStrategy,
    int TotalAlive,
    int TotalContacts,
    int StrikesInFlight);
