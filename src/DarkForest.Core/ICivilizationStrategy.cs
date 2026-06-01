namespace DarkForest.Core;

/// <summary>
/// A civilization's decision policy. Implementations are pure: given a read-only
/// view of self, the stale knowledge of others, and the tick context, they
/// return a decision. They must not mutate the world — the engine applies the
/// decision. This keeps every strategy independently testable.
/// </summary>
public interface ICivilizationStrategy
{
    /// <summary>Stable display name used for statistics, CSV columns and the GUI legend.</summary>
    string Name { get; }

    /// <param name="self">Read-only projection of the deciding civilization.</param>
    /// <param name="known">
    /// Stale knowledge of detected others, ordered by source id for determinism.
    /// </param>
    /// <param name="context">Current tick, mode and strategy tunables.</param>
    CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context);
}
