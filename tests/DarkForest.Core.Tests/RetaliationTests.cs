using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

/// <summary>
/// The retaliation mechanics: a survived strike betrays the aggressor
/// (attribution), grants the victim a grievance, and the Broadcaster doctrine
/// answers it with exactly one counter-strike.
/// </summary>
public class RetaliationTests
{
    private const int Now = 10;

    // Asymmetric visibility: the aggressor (StrikeOnceAtTickZero) lays low at
    // 0.1× emission, so at sensitivity 500 over distance 100 the victim shines
    // (100·500 ≥ 100²) while the sniper stays dark (10·500 < 100²). Attribution
    // of the survived strike is then the victim's ONLY way to learn who shot.
    private static SimulationConfig Cfg() => new()
    {
        Seed = 1,
        FieldWidth = 1000,
        FieldHeight = 1000,
        SignalSpeed = 1000,        // Δ = 0: detection is immediate, tests isolate retaliation
        StrikeSpeed = 50,
        InitialTechLevel = 100,    // strikes below cannot kill → victims survive and learn
        GrowthRate = 0,
        ExplosionProbability = 0,
        EmissionPerTechLevel = 1,
        LayLowEmissionFactor = 0.1,
        DetectionSensitivity = 500,
        StrikePower = 5,
        DefensePerTechLevel = 1,
        Mode = SimulationMode.Classic,
        Ticks = 30,
    };

    private static (Galaxy Galaxy, List<Civilization> Civs) World(
        SimulationConfig cfg, params (ICivilizationStrategy Strategy, double X, double Y)[] placements)
    {
        var stars = placements.Select((p, i) => new Star(i, new Position(p.X, p.Y))).ToList();
        var galaxy = new Galaxy(stars, cfg.FieldWidth, cfg.FieldHeight);
        var civs = placements
            .Select((p, i) => new Civilization(i, stars[i], p.Strategy, cfg.InitialTechLevel, createdAtTick: 0))
            .ToList();
        return (galaxy, civs);
    }

    private static CivilizationView Self(IReadOnlyList<Grievance>? grievances = null) =>
        new(Id: 0, Star: new Star(0, new Position(0, 0)), TechLevel: 1, CurrentPosture: DevelopmentPosture.Develop,
            ColonizableNeighbors: Array.Empty<Star>())
        {
            Grievances = grievances ?? Array.Empty<Grievance>(),
        };

    private static Grievance GrievanceAgainst(int aggressorId, int learnedAtTick) =>
        new(new KnownContact(aggressorId, learnedAtTick, learnedAtTick - 2, PerceivedTechLevel: 5,
            new Position(5, 5)), learnedAtTick);

    // ---- Broadcaster doctrine (strategy level) ----

    [Fact]
    public void Broadcaster_WithGrievance_StrikesTheAggressor()
    {
        var decision = new BroadcasterStrategy().Decide(
            Self(new[] { GrievanceAgainst(3, Now) }),
            Array.Empty<KnownContact>(),
            new SimulationContext(Now, SimulationMode.Classic, 0));

        decision.Action.Should().BeOfType<CivilizationAction.Strike>();
        ((CivilizationAction.Strike)decision.Action).Target.SourceId.Should().Be(3);
        decision.Posture.Should().Be(DevelopmentPosture.Develop); // never hides, even at war
    }

    [Fact]
    public void Broadcaster_AnswersTheFreshestGrievanceFirst()
    {
        var decision = new BroadcasterStrategy().Decide(
            Self(new[] { GrievanceAgainst(1, learnedAtTick: 4), GrievanceAgainst(2, learnedAtTick: 8) }),
            Array.Empty<KnownContact>(),
            new SimulationContext(Now, SimulationMode.Classic, 0));

        ((CivilizationAction.Strike)decision.Action).Target.SourceId.Should().Be(2);
    }

    [Fact]
    public void Broadcaster_IgnoresGrievancesAgainstItsOwnAllies()
    {
        // Tangled alliance graphs can blame an ally for striking a mutual friend;
        // loyalty outranks the licence to answer — the grievance stays inert.
        var view = Self(new[] { GrievanceAgainst(3, Now) }) with { AllyIds = new[] { 3 } };

        var decision = new BroadcasterStrategy().Decide(
            view, Array.Empty<KnownContact>(), new SimulationContext(Now, SimulationMode.Classic, 0));

        decision.Action.Should().NotBeOfType<CivilizationAction.Strike>();
    }

    [Fact]
    public void Broadcaster_WithoutGrievances_NeverStrikes()
    {
        var decision = new BroadcasterStrategy().Decide(
            Self(),
            new[] { new KnownContact(1, Now, Now, PerceivedTechLevel: 100, new Position(5, 5)) },
            new SimulationContext(Now, SimulationMode.Classic, 0));

        // It courts the stranger instead of shooting it — anything but a strike.
        decision.Action.Should().NotBeOfType<CivilizationAction.Strike>();
    }

    // ---- Attribution and consumption (engine level) ----

    [Fact]
    public void SurvivedStrike_GrantsVictimTheAggressorContactAndAGrievance()
    {
        var cfg = Cfg();
        var (galaxy, civs) = World(cfg, (new StrikeOnceAtTickZero(), 0, 0), (new AlwaysDevelop(), 100, 0));
        civs[0].Posture = DevelopmentPosture.LayLow; // dark from the very first tick

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[1].IsAlive.Should().BeTrue();
        civs[1].TryGetContact(0, out var contact).Should().BeTrue();
        contact!.Position.Should().Be(new Position(0, 0)); // trajectory points home, exactly
        contact.SourceStateTick.Should().Be(0);            // tech is known as of the launch tick
    }

    [Fact]
    public void SurvivedStrike_BroadcasterVictim_LaunchesExactlyOneCounterStrike()
    {
        var cfg = Cfg();
        var (galaxy, civs) = World(cfg, (new StrikeOnceAtTickZero(), 0, 0), (new BroadcasterStrategy(), 100, 0));
        civs[0].Posture = DevelopmentPosture.LayLow; // dark from the very first tick
        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));

        var counterStrikes = 0;
        engine.StrikeLaunched += (_, e) =>
        {
            if (e.Strike.AggressorId == 1)
                counterStrikes++;
        };

        engine.Run();

        // One offence → one answer, aimed at the aggressor's star; no vendetta.
        counterStrikes.Should().Be(1);
        civs[1].Grievances().Should().BeEmpty();
    }

    [Fact]
    public void DestroyedVictim_LearnsNothing_DeadCiviliziationsCannotRetaliate()
    {
        var cfg = Cfg() with { StrikePower = 500 }; // power above defence → the victim dies
        var (galaxy, civs) = World(cfg, (new StrikeOnceAtTickZero(), 0, 0), (new BroadcasterStrategy(), 100, 0));
        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));

        var counterStrikes = 0;
        engine.StrikeLaunched += (_, e) =>
        {
            if (e.Strike.AggressorId == 1)
                counterStrikes++;
        };

        engine.Run();

        civs[1].IsAlive.Should().BeFalse();
        counterStrikes.Should().Be(0);
    }
}
