using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class SimulationEngineTests
{
    // A reasonable base config; individual tests tweak it with `with`.
    private static SimulationConfig Cfg() => new()
    {
        Seed = 1,
        FieldWidth = 1000,
        FieldHeight = 1000,
        SignalSpeed = 10,
        StrikeSpeed = 50,
        InitialTechLevel = 1,
        GrowthRate = 0.1,
        ExplosionProbability = 0, // off by default → tests stay deterministic without relying on seed
        ExplosionFactor = 3,
        EmissionPerTechLevel = 1,
        LayLowEmissionFactor = 0.1,
        DetectionSensitivity = 1000,
        StrikePower = 50,
        DefensePerTechLevel = 1,
        Mode = SimulationMode.Classic,
        Ticks = 50,
    };

    // Build an explicit world: civilization i lives on star i at the given position.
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

    // Deterministic, dictionary-order-independent fingerprint of a snapshot.
    private static string Fingerprint(SimulationSnapshot s) =>
        $"{s.Tick}|{s.TotalAlive}|{s.TotalContacts}|{s.StrikesInFlight}|" +
        string.Join(",", s.AliveByStrategy.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"));

    [Fact]
    public void Run_SameSeed_ProducesIdenticalSnapshots()
    {
        var cfg = Cfg() with
        {
            Seed = 42,
            StarCount = 40,
            Ticks = 60,
            FieldWidth = 300,
            FieldHeight = 300,
            SignalSpeed = 30,
            DetectionSensitivity = 5000,
            ExplosionProbability = 0.01, // randomness on — same seed must still match
            StartingStrategies = new[]
            {
                new StrategyAllocation(new AlwaysDevelop(), 6),
                new StrategyAllocation(new StrikeFirstKnown(), 3),
                new StrategyAllocation(new AlwaysLayLow(), 6),
            },
        };

        var first = new SimulationEngine(cfg);
        first.Run();
        var second = new SimulationEngine(cfg);
        second.Run();

        first.Snapshots.Select(Fingerprint).Should().Equal(second.Snapshots.Select(Fingerprint));
    }

    [Fact]
    public void Run_IsIndependentOfCivilizationInsertionOrder()
    {
        var cfg = Cfg() with
        {
            Ticks = 40,
            FieldWidth = 100,
            FieldHeight = 100,
            SignalSpeed = 10,
            DetectionSensitivity = 2000,
            ExplosionProbability = 0.02,
        };

        var placements = new (ICivilizationStrategy, double, double)[]
        {
            (new AlwaysDevelop(), 0, 0),
            (new StrikeFirstKnown(), 30, 0),
            (new AlwaysDevelop(), 0, 30),
            (new AlwaysLayLow(), 30, 30),
        };

        var (galaxyA, civsA) = World(cfg, placements);
        var inOrder = new SimulationEngine(cfg, galaxyA, civsA, new Random(7));
        inOrder.Run();

        var (galaxyB, civsB) = World(cfg, placements);
        var shuffled = Enumerable.Reverse(civsB); // supply civilizations in a different order
        var reordered = new SimulationEngine(cfg, galaxyB, shuffled, new Random(7));
        reordered.Run();

        inOrder.Snapshots.Select(Fingerprint).Should().Equal(reordered.Snapshots.Select(Fingerprint));
    }

    [Fact]
    public void Detection_WithinThreshold_RecordsContact()
    {
        var cfg = Cfg() with { SignalSpeed = 100, DetectionSensitivity = 1000, Ticks = 40 };
        var (galaxy, civs) = World(cfg, (new AlwaysDevelop(), 0, 0), (new AlwaysDevelop(), 50, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        engine.Civilizations[0].TryGetContact(1, out _).Should().BeTrue();
    }

    [Fact]
    public void Detection_BeyondThreshold_RecordsNothing()
    {
        var cfg = Cfg() with { SignalSpeed = 100, DetectionSensitivity = 1000, Ticks = 40 };
        var (galaxy, civs) = World(cfg, (new AlwaysDevelop(), 0, 0), (new AlwaysDevelop(), 900, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        engine.Civilizations[0].TryGetContact(1, out _).Should().BeFalse();
    }

    [Fact]
    public void KnownContact_SourceStateTick_LagsByTheSignalDelay()
    {
        // Distance 100 at signal speed 10 → Δ = 10 ticks of staleness.
        var cfg = Cfg() with { SignalSpeed = 10, DetectionSensitivity = 20000, Ticks = 20 };
        var (galaxy, civs) = World(cfg, (new AlwaysDevelop(), 0, 0), (new AlwaysDevelop(), 100, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        engine.Civilizations[0].TryGetContact(1, out var contact).Should().BeTrue();
        contact!.Delay.Should().Be(10);
        contact.SourceStateTick.Should().Be(contact.ObservedAtTick - 10);
    }

    [Fact]
    public void LayLow_HaltsGrowthAndCutsEmission()
    {
        var cfg = Cfg() with { GrowthRate = 0.5, Ticks = 10, EmissionPerTechLevel = 2, LayLowEmissionFactor = 0.1, InitialTechLevel = 4 };
        var (galaxy, civs) = World(cfg, (new AlwaysLayLow(), 0, 0));
        civs[0].Posture = DevelopmentPosture.LayLow; // lay low from the very first tick

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[0].TechLevel.Should().Be(4); // growth never happened
        civs[0].EmissionAt(5).Should().Be(4 * 2 * 0.1); // emission cut by the lay-low factor
    }

    [Fact]
    public void Develop_IncreasesTechLevelEachTick()
    {
        var cfg = Cfg() with { GrowthRate = 0.5, Ticks = 10, InitialTechLevel = 1 };
        var (galaxy, civs) = World(cfg, (new AlwaysDevelop(), 0, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[0].TechLevel.Should().BeApproximately(1 + 0.5 * 10, 1e-9);
    }

    [Fact]
    public void Strike_WeakTarget_IsDestroyed()
    {
        // Δ = 0 (huge signal speed) so the aggressor knows and strikes immediately.
        var cfg = Cfg() with
        {
            SignalSpeed = 1000,
            StrikeSpeed = 50,
            StrikePower = 50,
            GrowthRate = 0.1,
            Ticks = 20,
            DetectionSensitivity = 1e6,
        };
        var (galaxy, civs) = World(cfg, (new StrikeFirstKnown(), 0, 0), (new AlwaysDevelop(), 100, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[1].IsAlive.Should().BeFalse();
        engine.TotalCivilizationsDestroyed.Should().BeGreaterThan(0);
    }

    [Fact]
    public void Strike_TargetThatOutgrowsThePower_Survives()
    {
        // Power is small and the target grows fast; by the time the strike lands its
        // current defence already exceeds the power — thesis #3's "errors are fatal,
        // but growth during flight can save you".
        var cfg = Cfg() with
        {
            SignalSpeed = 1000,
            StrikeSpeed = 20,   // distance 100 → 5 ticks of flight
            StrikePower = 5,
            GrowthRate = 1.0,   // target races past power 5 before the strike lands
            Ticks = 20,
            DetectionSensitivity = 1e6,
        };
        var (galaxy, civs) = World(cfg, (new StrikeFirstKnown(), 0, 0), (new AlwaysDevelop(), 100, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[1].IsAlive.Should().BeTrue();
        engine.TotalCivilizationsDestroyed.Should().Be(0);
    }

    [Fact]
    public void Hider_WhoseThreatWentDark_ComesOutAfterItsFearMemory()
    {
        // The neighbour shines for exactly one tick (its first), then lays low and
        // disappears from view. The Hider hides on sighting it, waits out its
        // personal fear memory (personality 0.5 → 60 + 0.5·40 = 80 ticks since the
        // tick-0 sighting) and resumes development from tick 82: one decision tick
        // plus the posture taking effect the tick after.
        var cfg = Cfg() with
        {
            SignalSpeed = 1000,         // Δ = 0
            DetectionSensitivity = 500, // sees emission 100 at distance 100, not 10
            InitialTechLevel = 100,
            GrowthRate = 1,
            Ticks = 200,
        };
        var (galaxy, civs) = World(cfg, (new HiderStrategy(), 0, 0), (new AlwaysLayLow(), 100, 0));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        // Grew on tick 0 (default posture), froze for ticks 1..81, grew 82..199.
        civs[0].Posture.Should().Be(DevelopmentPosture.Develop);
        civs[0].TechLevel.Should().BeApproximately(100 + 1 + 118, 1e-9);
    }

    [Fact]
    public void Events_AreRaised_DuringARunWithCombat()
    {
        var cfg = Cfg() with
        {
            SignalSpeed = 1000,
            StrikeSpeed = 50,
            StrikePower = 50,
            GrowthRate = 0.1,
            Ticks = 10,
            DetectionSensitivity = 1e6,
        };
        var (galaxy, civs) = World(cfg, (new StrikeFirstKnown(), 0, 0), (new AlwaysDevelop(), 100, 0));
        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));

        int ticks = 0, detected = 0, launched = 0, arrived = 0, destroyed = 0;
        engine.TickCompleted += (_, _) => ticks++;
        engine.SignalDetected += (_, _) => detected++;
        engine.StrikeLaunched += (_, _) => launched++;
        engine.StrikeArrived += (_, _) => arrived++;
        engine.CivilizationDestroyed += (_, _) => destroyed++;

        engine.Run();

        ticks.Should().Be(10);
        detected.Should().BeGreaterThan(0);
        launched.Should().BeGreaterThan(0);
        arrived.Should().BeGreaterThan(0);
        destroyed.Should().BeGreaterThan(0);
    }
}
