namespace DarkForest.Core;

/// <summary>
/// A directed preventive strike in flight. It travels at <c>StrikeSpeed</c>,
/// which is deliberately set higher than the signal speed: if strikes were no
/// faster than information, a target could always out-grow the attack during its
/// flight and the hunt would degenerate. The flight time stays non-zero though,
/// so a tech explosion mid-flight can still save the victim.
///
/// The strike flies to an exact star position (positions never go stale — only
/// the tech-level estimate the attacker acted on did). On arrival the engine
/// destroys whatever living civilization occupies that star if the strike's
/// power meets its current defence.
/// </summary>
public sealed class Strike : Propagating
{
    public Strike(
        int aggressorId,
        int targetStarId,
        Position origin,
        Position target,
        int launchedAtTick,
        double speed,
        double power)
        : base(aggressorId, launchedAtTick, speed, origin, target)
    {
        TargetStarId = targetStarId;
        Power = power;
    }

    /// <summary>Id of the striking civilization (alias of <see cref="Propagating.SourceId"/>).</summary>
    public int AggressorId => SourceId;

    /// <summary>The star being struck; on arrival, the civilization living there takes the hit.</summary>
    public int TargetStarId { get; }

    /// <summary>Destructive power, compared against the target's current defence on arrival.</summary>
    public double Power { get; }
}
