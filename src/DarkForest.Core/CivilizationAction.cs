namespace DarkForest.Core;

/// <summary>
/// The action a civilization takes this tick. A closed record hierarchy: a
/// strategy returns exactly one of these variants and the engine pattern-matches
/// on it to mutate the world. Keeping the variants as records gives value
/// equality for free, which makes strategy tests trivial to assert.
/// </summary>
public abstract record CivilizationAction
{
    // Private constructor closes the hierarchy to the variants declared here.
    private CivilizationAction() { }

    /// <summary>Do nothing outward this tick (the only thing that changes is the posture).</summary>
    public sealed record StaySilent : CivilizationAction
    {
        /// <summary>Shared instance — StaySilent carries no state, so one is enough.</summary>
        public static readonly StaySilent Instance = new();
    }

    /// <summary>Settle an empty neighbouring star, spawning a same-strategy civilization there.</summary>
    public sealed record Colonize(Star Target) : CivilizationAction;

    /// <summary>
    /// Launch a preventive strike at a detected other. The target is the stale
    /// <see cref="KnownContact"/> the decision was based on; the strike flies to
    /// its exact (non-stale) star position.
    /// </summary>
    public sealed record Strike(KnownContact Target) : CivilizationAction;

    /// <summary>
    /// Send an alliance proposal to a known contact. The proposal travels at
    /// signal speed and REVEALS the proposer to the receiver — position and tech
    /// level ride along. Maximum trust, maximum risk: the sender cannot know who
    /// (or what) is listening at the other end (thesis #2).
    /// </summary>
    public sealed record ProposeAlliance(KnownContact Target) : CivilizationAction;

    /// <summary>
    /// Agree to a received alliance proposal. Willingness is not a deal: the
    /// engine still rolls the conclusion chance (tech-closeness based), and a
    /// failed negotiation turns the proposer into a confirmed liability.
    /// </summary>
    public sealed record AcceptAlliance(int ProposerId) : CivilizationAction;
}
