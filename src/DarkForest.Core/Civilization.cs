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

    public Civilization(int id, Star star, ICivilizationStrategy strategy, double initialTechLevel, int createdAtTick)
    {
        Id = id;
        Star = star;
        Strategy = strategy;
        TechLevel = initialTechLevel;
        CreatedAtTick = createdAtTick;
        Posture = DevelopmentPosture.Develop; // default stance until the first decision
        IsAlive = true;
    }

    public int Id { get; }

    /// <summary>The home star. Fixed for the civilization's whole life; colonizing spawns a new civilization elsewhere.</summary>
    public Star Star { get; }

    public ICivilizationStrategy Strategy { get; }

    /// <summary>The tick this civilization came into being (0 for starters, later for colonies).</summary>
    public int CreatedAtTick { get; }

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
