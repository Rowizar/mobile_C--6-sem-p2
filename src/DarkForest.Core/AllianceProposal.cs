namespace DarkForest.Core;

/// <summary>
/// An alliance proposal in flight. It travels at SIGNAL speed (it is a message,
/// not a weapon), so the answer to "will you be my ally" is always Δ ticks old
/// by the time anyone acts on it — negotiation does not escape thesis #1.
///
/// Delivery reveals the proposer to the receiver even beyond detection range:
/// the message's direction points home and its content carries the tech level
/// as of launch. Proposing is therefore the single most self-exposing act in
/// the model.
/// </summary>
public sealed class AllianceProposal : Propagating
{
    public AllianceProposal(
        int proposerId,
        int targetCivId,
        Position origin,
        Position target,
        int launchedAtTick,
        double speed)
        : base(proposerId, launchedAtTick, speed, origin, target)
    {
        TargetCivId = targetCivId;
    }

    /// <summary>Id of the proposing civilization (alias of <see cref="Propagating.SourceId"/>).</summary>
    public int ProposerId => SourceId;

    /// <summary>The civilization being courted; resolved on arrival (it may be dead by then).</summary>
    public int TargetCivId { get; }
}
