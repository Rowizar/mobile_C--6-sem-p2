using DarkForest.Core;

namespace DarkForest.Core.Tests;

// Minimal strategies used only to drive the engine in tests. They are intentionally
// trivial so each engine test isolates one mechanic. The real named strategies
// (Hider/Broadcaster/Hunter) live in the Core project and have their own tests.

internal sealed class AlwaysDevelop : ICivilizationStrategy
{
    public string Name => "Dev";

    public CivilizationDecision Decide(CivilizationView self, IReadOnlyList<KnownContact> known, SimulationContext context) =>
        CivilizationDecision.Silent(DevelopmentPosture.Develop);
}

internal sealed class AlwaysLayLow : ICivilizationStrategy
{
    public string Name => "Low";

    public CivilizationDecision Decide(CivilizationView self, IReadOnlyList<KnownContact> known, SimulationContext context) =>
        CivilizationDecision.Silent(DevelopmentPosture.LayLow);
}

internal sealed class StrikeFirstKnown : ICivilizationStrategy
{
    public string Name => "Strike";

    public CivilizationDecision Decide(CivilizationView self, IReadOnlyList<KnownContact> known, SimulationContext context) =>
        known.Count > 0
            ? new CivilizationDecision(new CivilizationAction.Strike(known[0]), DevelopmentPosture.Develop)
            : CivilizationDecision.Silent(DevelopmentPosture.Develop);
}
