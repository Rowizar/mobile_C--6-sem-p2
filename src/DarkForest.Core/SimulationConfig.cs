namespace DarkForest.Core;

/// <summary>
/// Every knob of a simulation run, in one immutable bag. An init-only record so
/// a run is fully described by its config plus the engine code — change one
/// field with a <c>with</c> expression (the sweep does exactly this to ramp
/// sensitivity) and everything else stays fixed.
///
/// The numeric defaults are a reasonable starting point; the balance between
/// StrikeSpeed, growth rate and explosion frequency is the main thing tuned once
/// the engine runs end to end.
/// </summary>
public sealed record SimulationConfig
{
    // ---- World ----
    public int Seed { get; init; }
    public int StarCount { get; init; } = 200;
    public double FieldWidth { get; init; } = 600;
    public double FieldHeight { get; init; } = 600;
    public int Ticks { get; init; } = 1000;
    public SimulationMode Mode { get; init; } = SimulationMode.Classic;

    // ---- Propagation speeds (distance per tick) ----
    public double SignalSpeed { get; init; } = 20;

    /// <summary>Deliberately above <see cref="SignalSpeed"/> — see <see cref="Strike"/>.</summary>
    public double StrikeSpeed { get; init; } = 50;

    // ---- Growth and tech explosions ----
    public double InitialTechLevel { get; init; } = 1;

    /// <summary>Additive tech gained per tick while developing.</summary>
    public double GrowthRate { get; init; } = 0.1;

    /// <summary>Per-tick, per-developing-civilization chance of a tech explosion.</summary>
    public double ExplosionProbability { get; init; } = 0.002;

    /// <summary>Multiplier applied to tech level on a tech explosion (a sharp jump).</summary>
    public double ExplosionFactor { get; init; } = 3;

    // ---- Visibility and detection ----
    /// <summary>Background emission per unit of tech level (thesis #3: growth is visibility).</summary>
    public double EmissionPerTechLevel { get; init; } = 1;

    /// <summary>Factor (&lt;1) applied to emission while laying low.</summary>
    public double LayLowEmissionFactor { get; init; } = 0.1;

    /// <summary>
    /// How easily detectors pick up a signal. Higher means easier detection: an
    /// observer perceives a source when <c>emission · DetectionSensitivity ≥ distance²</c>
    /// (equivalently, the detection threshold is <c>1 / DetectionSensitivity</c>).
    /// This is the knob the phase-diagram sweep ramps — raising it darkens the forest.
    /// </summary>
    public double DetectionSensitivity { get; init; } = 1000;

    // ---- Alliances ----
    /// <summary>
    /// Cap on the chance that a willing receiver concludes a proposed alliance.
    /// The actual chance is this times the closeness of tech levels
    /// (<c>min/max</c> of the receiver's true level vs the proposer's level as
    /// carried by the proposal): equals ally almost surely, a tenfold gap almost
    /// never. Zero disables alliances entirely.
    /// </summary>
    public double AllianceBaseChance { get; init; } = 0.9;

    /// <summary>
    /// Extra growth per living ally while developing: rate × (1 + bonus × allies).
    /// Knowledge exchange makes allies grow faster — and therefore LOUDER, so the
    /// alliance buys strength at the price of visibility (thesis #3 still binds).
    /// </summary>
    public double AllianceGrowthBonus { get; init; } = 0.5;

    // ---- Combat ----
    public double StrikePower { get; init; } = 200;

    /// <summary>Defence per unit of current tech level; a strike kills when its power ≥ defence.</summary>
    public double DefensePerTechLevel { get; init; } = 1;

    // ---- Strategy tunables ----
    /// <summary>Minimum perceived tech level for a contact to count as a threat. See <see cref="SimulationContext"/>.</summary>
    public double ThreatTechThreshold { get; init; }

    /// <summary>
    /// How long a Hider keeps hiding after it LAST OBSERVED a threat, in ticks.
    /// Each civilization gets a personal span between min and max from its seeded
    /// personality: fear fades, and a threat unseen this long is bet to be gone —
    /// a bet on stale knowledge, which is the whole point (thesis #1).
    /// </summary>
    public int HiderFearMemoryMinTicks { get; init; } = 60;

    /// <summary>Upper bound of the Hider fear memory span. See <see cref="HiderFearMemoryMinTicks"/>.</summary>
    public int HiderFearMemoryMaxTicks { get; init; } = 100;

    /// <summary>Radius within which an empty star counts as a colonizable neighbour.</summary>
    public double ColonizationRadius { get; init; } = 150;

    // ---- Starting population ----
    public IReadOnlyList<StrategyAllocation> StartingStrategies { get; init; } = Array.Empty<StrategyAllocation>();

    /// <summary>Total number of starting civilizations across all allocations.</summary>
    public int StartingCivilizationCount => StartingStrategies.Sum(a => a.Count);
}
