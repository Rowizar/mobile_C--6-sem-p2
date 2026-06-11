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

// Fires exactly one strike (on tick 0) and then goes quiet — lets retaliation
// tests count answers against a known number of offences without strategy state.
// Always lays low: a sniper in the dark, so attribution (not detection) is the
// only way its victim can ever learn who shot.
internal sealed class StrikeOnceAtTickZero : ICivilizationStrategy
{
    public string Name => "StrikeOnce";

    public CivilizationDecision Decide(CivilizationView self, IReadOnlyList<KnownContact> known, SimulationContext context) =>
        context.CurrentTick == 0 && known.Count > 0
            ? new CivilizationDecision(new CivilizationAction.Strike(known[0]), DevelopmentPosture.LayLow)
            : CivilizationDecision.Silent(DevelopmentPosture.LayLow);
}
