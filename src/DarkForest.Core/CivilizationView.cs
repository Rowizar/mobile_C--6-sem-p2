namespace DarkForest.Core;

/// <summary>
/// A read-only projection of a civilization's own state, handed to its strategy
/// each tick. The strategy sees itself in full but never sees another
/// civilization's strategy or true state — that hidden information is thesis #2
/// (intentions cannot be verified). Everything a strategy knows about others
/// arrives separately as stale <see cref="KnownContact"/> values.
/// </summary>
public sealed record CivilizationView(
    int Id,
    Star Star,
    double TechLevel,
    DevelopmentPosture CurrentPosture,
    IReadOnlyList<Star> ColonizableNeighbors)
{
    /// <summary>Shorthand for the civilization's own (exact) position.</summary>
    public Position Position => Star.Position;

    /// <summary>Own seeded character trait in [0..1) — the strategy's personal
    /// dice (strategies hold no Random of their own). See <see cref="Civilization.Personality"/>.</summary>
    public double Personality { get; init; } = 0.5;

    /// <summary>
    /// Confirmed aggressions awaiting an answer (newest first). Unlike contacts,
    /// these are facts, not suspicions: a survived strike's trajectory points
    /// home. The retaliation doctrine (Broadcaster) strikes only from here.
    /// </summary>
    public IReadOnlyList<Grievance> Grievances { get; init; } = Array.Empty<Grievance>();

    /// <summary>Ids of current allies, ordered. Allies boost growth and answer
    /// aggression against each other (news still travels at signal speed).</summary>
    public IReadOnlyList<int> AllyIds { get; init; } = Array.Empty<int>();

    /// <summary>Alliance proposals that have arrived and await a decision, ordered
    /// by proposer id. Each contact is the proposer as revealed by its message.</summary>
    public IReadOnlyList<KnownContact> IncomingAllianceProposals { get; init; } = Array.Empty<KnownContact>();

    /// <summary>Civilizations this one already proposed to (or pairs locked by a
    /// refusal) — one attempt per pair, so strategies must not retry these.</summary>
    public IReadOnlyList<int> ProposedAllianceIds { get; init; } = Array.Empty<int>();
}
