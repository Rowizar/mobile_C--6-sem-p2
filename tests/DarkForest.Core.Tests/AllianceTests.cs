using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

/// <summary>
/// The alliance mechanics: proposals travel at signal speed and reveal the
/// proposer, conclusion is a tech-closeness chance roll, allies grow faster,
/// a refusal turns into a strike, and allies answer aggression together —
/// always learning of it at light speed, never instantly.
/// </summary>
public class AllianceTests
{
    private static SimulationConfig Cfg() => new()
    {
        Seed = 1,
        FieldWidth = 1000,
        FieldHeight = 1000,
        SignalSpeed = 10,
        StrikeSpeed = 50,
        InitialTechLevel = 100,
        GrowthRate = 0,            // equal (and frozen) tech levels → closeness = 1
        ExplosionProbability = 0,
        EmissionPerTechLevel = 1,
        LayLowEmissionFactor = 0.1,
        DetectionSensitivity = 1e6,
        StrikePower = 5,           // too weak to kill at tech 100 → survivors learn
        DefensePerTechLevel = 1,
        AllianceBaseChance = 1,    // make the conclusion roll a certainty by default
        AllianceGrowthBonus = 0.5,
        Mode = SimulationMode.Classic,
        Ticks = 60,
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

    [Fact]
    public void Proposal_ArrivesAfterTheSignalFlightTime_AndFormsTheAlliance()
    {
        // Distance 100 at signal speed 10: each side first SEES the other at tick
        // 10 (light from tick 0 arrives), proposes, and the proposal flies another
        // ceil(100/10) = 10 ticks — the deal closes at tick 20, not sooner.
        var cfg = Cfg();
        var (galaxy, civs) = World(cfg, (new BroadcasterStrategy(), 0, 0), (new BroadcasterStrategy(), 100, 0));
        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));

        var proposedAt = new List<int>();
        var formedAt = new List<int>();
        engine.AllianceProposed += (_, _) => proposedAt.Add(engine.CurrentTick);
        engine.AllianceFormed += (_, _) => formedAt.Add(engine.CurrentTick);

        engine.Run();

        proposedAt.Should().NotBeEmpty();
        proposedAt[0].Should().Be(10);
        formedAt.Should().HaveCount(1); // both proposed; the second acceptance is a no-op
        formedAt[0].Should().Be(20);
        civs[0].IsAlliedWith(1).Should().BeTrue();
        civs[1].IsAlliedWith(0).Should().BeTrue();
        engine.TotalAlliancesFormed.Should().Be(1);
    }

    [Fact]
    public void Proposal_RevealsTheProposer_BeyondDetectionRange()
    {
        // The proposer lays low (emission 0.1×) and is undetectable at this
        // sensitivity; the receiver shines. Seed the proposer's knowledge by hand
        // and let it court: the only way the receiver can learn about it is the
        // proposal itself.
        var cfg = Cfg() with { DetectionSensitivity = 500 };
        var (galaxy, civs) = World(cfg, (new ProposeOnceAtTickZero(), 0, 0), (new AlwaysDevelop(), 100, 0));
        civs[0].Posture = DevelopmentPosture.LayLow; // dark from the very first tick
        civs[0].RecordContact(new KnownContact(1, 0, 0, PerceivedTechLevel: 100, new Position(100, 0)));

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[1].TryGetContact(0, out var contact).Should().BeTrue();
        contact!.Position.Should().Be(new Position(0, 0)); // the message points home
        contact.SourceStateTick.Should().Be(0);            // tech as of the launch tick
    }

    [Fact]
    public void Allies_GrowFasterThanLoners()
    {
        var cfg = Cfg() with { GrowthRate = 1.0, Ticks = 10, DetectionSensitivity = 1 }; // nobody detects anybody
        var (galaxy, civs) = World(
            cfg,
            (new AlwaysDevelop(), 0, 0), (new AlwaysDevelop(), 900, 0), (new AlwaysDevelop(), 0, 900));
        civs[0].AddAlly(1); // bind a pair by hand to isolate the growth effect
        civs[1].AddAlly(0);

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        // Ally: 100 + 10 × 1.0 × (1 + 0.5·1) = 115. Loner: 100 + 10 × 1.0 = 110.
        civs[0].TechLevel.Should().BeApproximately(115, 1e-9);
        civs[1].TechLevel.Should().BeApproximately(115, 1e-9);
        civs[2].TechLevel.Should().BeApproximately(110, 1e-9);
    }

    [Fact]
    public void RefusedProposal_TheRefuserStrikesTheProposer()
    {
        var cfg = Cfg() with { AllianceBaseChance = 0 }; // every negotiation fails
        var (galaxy, civs) = World(cfg, (new BroadcasterStrategy(), 0, 0), (new BroadcasterStrategy(), 100, 0));
        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));

        var refusals = 0;
        var strikes = new List<(int Tick, int Aggressor)>();
        engine.AllianceRefused += (_, _) => refusals++;
        engine.StrikeLaunched += (_, e) => strikes.Add((engine.CurrentTick, e.Strike.AggressorId));

        engine.Run();

        refusals.Should().BeGreaterThan(0);
        engine.TotalAlliancesFormed.Should().Be(0);
        // The refusal lands at tick 20; the refuser answers the exposure next tick.
        strikes.Should().Contain(s => s.Tick == 21);
        civs[0].IsAlliedWith(1).Should().BeFalse();
    }

    [Fact]
    public void AllyOfAStruckVictim_LearnsAtSignalSpeed_AndJoinsTheAnswer()
    {
        // A sniper kills B at tick 2. C (B's ally, 200 away from B) must not react
        // before the news covers that distance: grievance at 2 + ceil(200/100) = 4,
        // counter-strike launched the same tick it learns.
        var cfg = Cfg() with { SignalSpeed = 100, DetectionSensitivity = 500, StrikePower = 500 };
        var (galaxy, civs) = World(
            cfg,
            (new StrikeOnceAtTickZero(), 0, 0),
            (new BroadcasterStrategy(), 100, 0),
            (new BroadcasterStrategy(), 100, 200));
        civs[0].Posture = DevelopmentPosture.LayLow; // the sniper stays dark throughout
        // At signal speed 100 the sniper would only SEE its victim at tick 1 (Δ=1),
        // but it fires on tick 0 — seed its knowledge by hand.
        civs[0].RecordContact(new KnownContact(1, 0, 0, PerceivedTechLevel: 100, new Position(100, 0)));
        civs[1].AddAlly(2);
        civs[2].AddAlly(1);

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        var allyStrikes = new List<int>(); // ticks of C's launches
        engine.StrikeLaunched += (_, e) =>
        {
            if (e.Strike.AggressorId == 2)
                allyStrikes.Add(engine.CurrentTick);
        };

        engine.Run();

        civs[1].IsAlive.Should().BeFalse();   // B died and answered nothing
        allyStrikes.Should().Equal(new[] { 4 }); // C avenged it — once, and only after the news arrived
    }

    [Fact]
    public void AllyOfBothSides_NeverStrikesItsOwnAlly()
    {
        // Overlapping alliance graphs: A–B allied, B–C allied, A–C strangers.
        // A snipes C; C survives and answers, and B is told that its ally A is
        // the aggressor — loyalty wins, B must stay out of it. (This is the fix
        // for the eternal allied-triangle war.)
        var cfg = Cfg() with { SignalSpeed = 1000, DetectionSensitivity = 500 };
        var (galaxy, civs) = World(
            cfg,
            (new StrikeOnceAtTickZero(), 0, 0),     // A, lays low
            (new BroadcasterStrategy(), 100, 0),    // B, ally of both
            (new BroadcasterStrategy(), 200, 0));   // C, the victim
        civs[0].Posture = DevelopmentPosture.LayLow;
        civs[0].RecordContact(new KnownContact(2, 0, 0, PerceivedTechLevel: 100, new Position(200, 0)));
        civs[0].AddAlly(1);
        civs[1].AddAlly(0);
        civs[1].AddAlly(2);
        civs[2].AddAlly(1);

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        var strikesByB = 0;
        var strikesByC = 0;
        engine.StrikeLaunched += (_, e) =>
        {
            if (e.Strike.AggressorId == 1) strikesByB++;
            if (e.Strike.AggressorId == 2) strikesByC++;
        };

        engine.Run();

        civs[2].IsAlive.Should().BeTrue();  // power 5 cannot kill tech 100
        strikesByC.Should().Be(1);          // the victim answers the stranger
        strikesByB.Should().Be(0);          // the torn ally never fires at its own
    }

    [Fact]
    public void Run_SameSeed_WithAlliances_ProducesIdenticalSnapshots()
    {
        var cfg = Cfg() with
        {
            Seed = 42,
            StarCount = 40,
            Ticks = 80,
            FieldWidth = 300,
            FieldHeight = 300,
            SignalSpeed = 30,
            GrowthRate = 0.1,
            InitialTechLevel = 1,
            DetectionSensitivity = 5000,
            ExplosionProbability = 0.01,
            AllianceBaseChance = 0.5, // the conclusion roll must replay identically
            StrikePower = 50,
            StartingStrategies = new[]
            {
                new StrategyAllocation(new BroadcasterStrategy(), 8),
                new StrategyAllocation(new HunterStrategy(), 4),
                new StrategyAllocation(new HiderStrategy(), 4),
            },
        };

        static string Fingerprint(SimulationSnapshot s) =>
            $"{s.Tick}|{s.TotalAlive}|{s.TotalContacts}|{s.StrikesInFlight}|" +
            string.Join(",", s.AliveByStrategy.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"));

        var first = new SimulationEngine(cfg);
        first.Run();
        var second = new SimulationEngine(cfg);
        second.Run();

        first.Snapshots.Select(Fingerprint).Should().Equal(second.Snapshots.Select(Fingerprint));
        first.TotalAlliancesFormed.Should().Be(second.TotalAlliancesFormed);
    }
}
