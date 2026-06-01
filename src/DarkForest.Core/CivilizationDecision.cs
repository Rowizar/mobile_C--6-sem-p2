namespace DarkForest.Core;

/// <summary>
/// A strategy's full decision for one tick: what to do outwardly
/// (<see cref="Action"/>) and what growth stance to hold (<see cref="Posture"/>).
/// The posture takes effect from the next tick's growth phase.
/// </summary>
public sealed record CivilizationDecision(CivilizationAction Action, DevelopmentPosture Posture)
{
    /// <summary>Convenience: stay silent while holding the given posture.</summary>
    public static CivilizationDecision Silent(DevelopmentPosture posture) =>
        new(CivilizationAction.StaySilent.Instance, posture);
}
