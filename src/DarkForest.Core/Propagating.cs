namespace DarkForest.Core;

/// <summary>
/// Base class for anything that travels across the galaxy at a finite speed over
/// a straight line from an origin to a fixed target point. The engine advances
/// every propagating object one step per tick. Concrete kinds (a <see cref="Strike"/>,
/// or an optional visual signal ring) add their own payload.
///
/// Finite travel time is what makes the model interesting, so the arrival maths
/// is centralised and made exact here: an object reaches its target after
/// <see cref="TicksToArrive"/> = ceil(distance / speed) advances.
/// </summary>
public abstract class Propagating
{
    protected Propagating(int sourceId, int launchedAtTick, double speed, Position origin, Position target)
    {
        if (speed <= 0)
            throw new ArgumentOutOfRangeException(nameof(speed), "Propagation speed must be positive.");

        SourceId = sourceId;
        LaunchedAtTick = launchedAtTick;
        Speed = speed;
        Origin = origin;
        Target = target;
        DistanceToTarget = origin.DistanceTo(target);
    }

    /// <summary>Id of the civilization that emitted this object.</summary>
    public int SourceId { get; }

    /// <summary>Tick on which it was launched.</summary>
    public int LaunchedAtTick { get; }

    /// <summary>Units of distance covered per tick.</summary>
    public double Speed { get; }

    public Position Origin { get; }

    public Position Target { get; }

    public double DistanceToTarget { get; }

    /// <summary>Number of advances applied so far (one per tick of flight).</summary>
    public int TicksTravelled { get; private set; }

    /// <summary>
    /// Ticks of flight needed to reach the target: ceil(distance / speed). Exact
    /// even when distance divides evenly by speed.
    /// </summary>
    public int TicksToArrive => (int)Math.Ceiling(DistanceToTarget / Speed);

    /// <summary>Absolute tick at which the front reaches the target.</summary>
    public int ArrivalTick => LaunchedAtTick + TicksToArrive;

    /// <summary>True once it has been advanced enough times to cover the distance.</summary>
    public bool HasArrived => TicksTravelled >= TicksToArrive;

    /// <summary>Distance covered so far, clamped to the total distance.</summary>
    public double DistanceCovered => Math.Min(TicksTravelled * Speed, DistanceToTarget);

    /// <summary>
    /// Current front position, interpolated along the origin→target line. Mainly
    /// for visualization; the engine resolves arrivals via <see cref="HasArrived"/>.
    /// </summary>
    public Position CurrentPosition
    {
        get
        {
            if (DistanceToTarget == 0)
                return Target;
            var fraction = DistanceCovered / DistanceToTarget;
            return new Position(
                Origin.X + (Target.X - Origin.X) * fraction,
                Origin.Y + (Target.Y - Origin.Y) * fraction);
        }
    }

    /// <summary>Advance the front by one tick of flight.</summary>
    public void Advance() => TicksTravelled++;
}
