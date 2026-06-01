namespace DarkForest.Core;

/// <summary>
/// The naive optimist (an analogue of METI): always develops at full emission and
/// never hides, regardless of what it detects. It is the control case — the
/// civilization that bets the forest is friendly. Whether that bet survives is
/// exactly what the sensitivity sweep measures.
/// </summary>
public sealed class BroadcasterStrategy : ICivilizationStrategy
{
    public string Name => "Broadcaster";

    public CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context) =>
        CivilizationDecision.Silent(DevelopmentPosture.Develop);
}
