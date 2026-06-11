namespace DarkForest.Core;

/// <summary>
/// A living civilization bound to one star — the mutable world entity the engine
/// owns and evolves. It keeps a per-tick history of its emission and tech level
/// so that detection can look into the past (thesis #1): an observer perceives
/// the source as it was Δ ticks ago, not as it is now.
///
/// The civilization is a state holder, not a rule engine: how big its emission
/// is, when it grows, when a strike kills it — all of that the engine decides
/// using the config and writes here. That separation keeps the rules in one
/// place and this type easy to reason about.
/// </summary>
public sealed class Civilization
{
    private readonly List<double> _emissionHistory = new();
    private readonly List<double> _techLevelHistory = new();

    // Latest contact per source id. A dictionary is fine for storage; we never
    // iterate it during a step without first ordering by id (see KnownContacts).
    private readonly Dictionary<int, KnownContact> _knownContacts = new();

    // Confirmed aggressions awaiting an answer (see Grievance). Insertion order
    // is already deterministic (the engine writes in fixed phase order).
    private readonly List<Grievance> _grievances = new();

    // Alliance state. Sets are storage only — every read goes through an
    // id-ordered projection, never raw iteration (the determinism rule).
    private readonly HashSet<int> _allies = new();
    private readonly HashSet<int> _allianceProposalsMade = new(); // pair lock: one attempt per pair, ever
    private readonly List<KnownContact> _pendingAllianceProposals = new(); // received, awaiting a decision

    public Civilization(
        int id,
        Star star,
        ICivilizationStrategy strategy,
        double initialTechLevel,
        int createdAtTick,
        double personality = 0.5)
    {
        Id = id;
        Star = star;
        Strategy = strategy;
        TechLevel = initialTechLevel;
        CreatedAtTick = createdAtTick;
        Personality = personality;
        Posture = DevelopmentPosture.Develop; // default stance until the first decision
        IsAlive = true;
    }

    public int Id { get; }

    /// <summary>The home star. Fixed for the civilization's whole life; colonizing spawns a new civilization elsewhere.</summary>
    public Star Star { get; }

    public ICivilizationStrategy Strategy { get; }

    /// <summary>The tick this civilization came into being (0 for starters, later for colonies).</summary>
    public int CreatedAtTick { get; }

    /// <summary>
    /// Seeded character trait in [0..1), assigned at birth (one engine draw, id
    /// order — deterministic). Strategies use it as their personal dice: e.g. the
    /// Hider's fear memory stretches with it (0 = bold, 1 = most cautious).
    /// Strategies themselves own no Random, so variety must arrive as data.
    /// </summary>
    public double Personality { get; }

    /// <summary>Current technological level. Drives emission and defence.</summary>
    public double TechLevel { get; set; }

    /// <summary>Posture chosen for the upcoming growth phase.</summary>
    public DevelopmentPosture Posture { get; set; }

    public bool IsAlive { get; private set; }

    public void Kill() => IsAlive = false;

    /// <summary>
    /// Append this tick's emission and tech level to the history detection reads
    /// from. Called once per tick during the growth phase, so index <c>t</c> is
    /// written before any detection at tick <c>t</c> reads index <c>t − Δ</c>.
    /// </summary>
    public void RecordHistory(double emission, double techLevel)
    {
        _emissionHistory.Add(emission);
        _techLevelHistory.Add(techLevel);
    }

    /// <summary>Emission as it was at the given absolute tick (0 if before this civilization existed).</summary>
    public double EmissionAt(int tick) => HistoryValue(_emissionHistory, tick);

    /// <summary>Tech level as it was at the given absolute tick (0 if before this civilization existed).</summary>
    public double TechLevelAt(int tick) => HistoryValue(_techLevelHistory, tick);

    /// <summary>Record or refresh what this civilization knows about a detected source.</summary>
    public void RecordContact(KnownContact contact) => _knownContacts[contact.SourceId] = contact;

    public bool TryGetContact(int sourceId, out KnownContact? contact) =>
        _knownContacts.TryGetValue(sourceId, out contact);

    /// <summary>Known contacts ordered by source id, ready to hand to the strategy deterministically.</summary>
    public IReadOnlyList<KnownContact> KnownContacts() =>
        _knownContacts.Values.OrderBy(c => c.SourceId).ToList();

    /// <summary>How many distinct sources this civilization currently knows about (cheap, for snapshots).</summary>
    public int KnownContactCount => _knownContacts.Count;

    /// <summary>Record a confirmed aggression this civilization may answer.</summary>
    public void AddGrievance(Grievance grievance) => _grievances.Add(grievance);

    /// <summary>Grievances in deterministic order: newest first, ties by aggressor id.</summary>
    public IReadOnlyList<Grievance> Grievances() => _grievances
        .OrderByDescending(g => g.LearnedAtTick)
        .ThenBy(g => g.Aggressor.SourceId)
        .ToList();

    /// <summary>
    /// Consume every grievance against an aggressor — one answer settles the
    /// score, however many hits it took (called when the counter-strike launches).
    /// </summary>
    public void RemoveGrievancesAgainst(int aggressorId) =>
        _grievances.RemoveAll(g => g.Aggressor.SourceId == aggressorId);

    // ---- Alliances ----

    /// <summary>Ids of allied civilizations, ordered for deterministic traversal.</summary>
    public IReadOnlyList<int> AllyIds() => _allies.OrderBy(id => id).ToList();

    public bool IsAlliedWith(int civId) => _allies.Contains(civId);

    /// <summary>Bind both ways is the engine's job; this binds one side.</summary>
    public void AddAlly(int civId) => _allies.Add(civId);

    /// <summary>True if an alliance was ever proposed to this civilization (or the
    /// pair was locked by a refusal) — one attempt per pair, no spam, no retries.</summary>
    public bool HasProposedAllianceTo(int civId) => _allianceProposalsMade.Contains(civId);

    public void MarkAllianceProposed(int civId) => _allianceProposalsMade.Add(civId);

    /// <summary>Pair-lock targets in deterministic order (for the strategy's view).</summary>
    public IReadOnlyList<int> ProposedAllianceIds() => _allianceProposalsMade.OrderBy(id => id).ToList();

    /// <summary>A proposal arrived: keep it until the strategy decides on it.</summary>
    public void ReceiveAllianceProposal(KnownContact proposer)
    {
        _pendingAllianceProposals.RemoveAll(p => p.SourceId == proposer.SourceId);
        _pendingAllianceProposals.Add(proposer);
    }

    /// <summary>Received proposals awaiting a decision, ordered by proposer id.</summary>
    public IReadOnlyList<KnownContact> PendingAllianceProposals() =>
        _pendingAllianceProposals.OrderBy(p => p.SourceId).ToList();

    public void RemovePendingAllianceProposal(int proposerId) =>
        _pendingAllianceProposals.RemoveAll(p => p.SourceId == proposerId);

    private double HistoryValue(List<double> history, int tick)
    {
        var index = tick - CreatedAtTick;
        // Before it existed (or, defensively, beyond what's recorded) it emits nothing,
        // hence cannot be perceived — exactly what we want for a colony's early past.
        if (index < 0 || index >= history.Count)
            return 0;
        return history[index];
    }
}
