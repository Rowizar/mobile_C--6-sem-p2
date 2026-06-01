namespace DarkForest.Core;

/// <summary>
/// What an observer knows about another civilization it has detected — and the
/// embodiment of thesis #1: "you only ever see the other in the past".
///
/// Because light (the signal) travels at a finite speed, the information is
/// stale. <see cref="ObservedAtTick"/> is when the observer learned of it;
/// <see cref="SourceStateTick"/> is the moment the source was actually in the
/// observed state. <see cref="PerceivedTechLevel"/> and <see cref="Position"/>
/// describe the source as of <see cref="SourceStateTick"/>, not now. The star
/// position is exact (stars do not move); what is stale is the tech-level
/// estimate the observer must act on.
/// </summary>
public sealed record KnownContact(
    int SourceId,
    int ObservedAtTick,
    int SourceStateTick,
    double PerceivedTechLevel,
    Position Position)
{
    /// <summary>
    /// How many ticks out of date this knowledge is (the signal flight time Δ).
    /// Zero only when source and observer are within one tick of signal travel.
    /// </summary>
    public int Delay => ObservedAtTick - SourceStateTick;
}
