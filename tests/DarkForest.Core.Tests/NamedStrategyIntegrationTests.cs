using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

/// <summary>
/// End-to-end checks that the named strategies behave as intended once driven by
/// the engine — in particular that the Classic/Optimistic switch is what decides
/// whether the forest is deadly.
/// </summary>
public class NamedStrategyIntegrationTests
{
    private static SimulationConfig Cfg(SimulationMode mode) => new()
    {
        FieldWidth = 1000,
        FieldHeight = 1000,
        SignalSpeed = 1000,  // Δ ≈ 0: contact is immediate
        StrikeSpeed = 60,    // distance 60 → lands the next tick
        InitialTechLevel = 1,
        GrowthRate = 0.1,
        ExplosionProbability = 0,
        EmissionPerTechLevel = 1,
        LayLowEmissionFactor = 0.1,
        DetectionSensitivity = 1e6,
        StrikePower = 1000,  // far above the broadcaster's tech for the whole run
        DefensePerTechLevel = 1,
        ThreatTechThreshold = 0,
        Ticks = 10,
        Mode = mode,
    };

    private static (Galaxy Galaxy, List<Civilization> Civs) HunterAndBroadcaster(SimulationConfig cfg)
    {
        var stars = new List<Star> { new(0, new Position(0, 0)), new(1, new Position(60, 0)) };
        var galaxy = new Galaxy(stars, cfg.FieldWidth, cfg.FieldHeight);
        var civs = new List<Civilization>
        {
            new(0, stars[0], new HunterStrategy(), cfg.InitialTechLevel, createdAtTick: 0),
            new(1, stars[1], new BroadcasterStrategy(), cfg.InitialTechLevel, createdAtTick: 0),
        };
        return (galaxy, civs);
    }

    [Fact]
    public void ClassicMode_HunterDestroysTheBroadcaster()
    {
        var cfg = Cfg(SimulationMode.Classic);
        var (galaxy, civs) = HunterAndBroadcaster(cfg);

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[1].IsAlive.Should().BeFalse("the Hunter strikes the visible Broadcaster preemptively");
        engine.TotalCivilizationsDestroyed.Should().BeGreaterThan(0);
    }

    [Fact]
    public void OptimisticMode_BroadcasterSurvives()
    {
        var cfg = Cfg(SimulationMode.Optimistic);
        var (galaxy, civs) = HunterAndBroadcaster(cfg);

        var engine = new SimulationEngine(cfg, galaxy, civs, new Random(1));
        engine.Run();

        civs[1].IsAlive.Should().BeTrue("the chain of suspicion is switched off");
        engine.TotalStrikesLaunched.Should().Be(0);
    }
}
