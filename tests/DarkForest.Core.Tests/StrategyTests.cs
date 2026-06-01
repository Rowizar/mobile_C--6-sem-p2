using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class StrategyTests
{
    private const int Now = 10;

    private static CivilizationView Self() =>
        new(Id: 0, Star: new Star(0, new Position(0, 0)), TechLevel: 1, CurrentPosture: DevelopmentPosture.Develop,
            ColonizableNeighbors: Array.Empty<Star>());

    private static KnownContact Contact(int sourceId, int observedAtTick, double perceivedTechLevel) =>
        new(sourceId, observedAtTick, SourceStateTick: observedAtTick, perceivedTechLevel, Position: new Position(5, 5));

    private static SimulationContext Context(
        SimulationMode mode = SimulationMode.Classic, double threatThreshold = 0, int tick = Now) =>
        new(tick, mode, threatThreshold);

    // ---- Broadcaster ----

    [Fact]
    public void Broadcaster_AlwaysDevelopsAndStaysSilent_EvenWhenThreatened()
    {
        var decision = new BroadcasterStrategy().Decide(
            Self(), new[] { Contact(1, Now, perceivedTechLevel: 100) }, Context());

        decision.Posture.Should().Be(DevelopmentPosture.Develop);
        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>();
    }

    // ---- Hider ----

    [Fact]
    public void Hider_Alone_Develops()
    {
        var decision = new HiderStrategy().Decide(Self(), Array.Empty<KnownContact>(), Context());

        decision.Posture.Should().Be(DevelopmentPosture.Develop);
        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>();
    }

    [Fact]
    public void Hider_WhenThreatKnown_LaysLowAndStaysSilent()
    {
        var decision = new HiderStrategy().Decide(
            Self(), new[] { Contact(1, Now, perceivedTechLevel: 5) }, Context());

        decision.Posture.Should().Be(DevelopmentPosture.LayLow);
        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>(); // never strikes
    }

    [Fact]
    public void Hider_StillLaysLowForAStaleThreat_BecauseItNeverForgets()
    {
        // Contact observed long ago (not this tick) still keeps the Hider hidden.
        var decision = new HiderStrategy().Decide(
            Self(), new[] { Contact(1, observedAtTick: 2, perceivedTechLevel: 5) }, Context(tick: Now));

        decision.Posture.Should().Be(DevelopmentPosture.LayLow);
    }

    [Fact]
    public void Hider_ContactBelowThreatThreshold_Develops()
    {
        var decision = new HiderStrategy().Decide(
            Self(), new[] { Contact(1, Now, perceivedTechLevel: 1) }, Context(threatThreshold: 10));

        decision.Posture.Should().Be(DevelopmentPosture.Develop);
    }

    // ---- Hunter ----

    [Fact]
    public void Hunter_Alone_Develops()
    {
        var decision = new HunterStrategy().Decide(Self(), Array.Empty<KnownContact>(), Context());

        decision.Posture.Should().Be(DevelopmentPosture.Develop);
        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>();
    }

    [Fact]
    public void Hunter_WithVisibleThreat_StrikesItPreemptively()
    {
        var decision = new HunterStrategy().Decide(
            Self(), new[] { Contact(1, Now, perceivedTechLevel: 5) }, Context());

        decision.Action.Should().BeOfType<CivilizationAction.Strike>();
        ((CivilizationAction.Strike)decision.Action).Target.SourceId.Should().Be(1);
    }

    [Fact]
    public void Hunter_StrikesTheMostTechnologicallySignificantThreat()
    {
        var known = new[]
        {
            Contact(1, Now, perceivedTechLevel: 5),
            Contact(2, Now, perceivedTechLevel: 50), // the bigger threat
            Contact(3, Now, perceivedTechLevel: 20),
        };

        var decision = new HunterStrategy().Decide(Self(), known, Context());

        ((CivilizationAction.Strike)decision.Action).Target.SourceId.Should().Be(2);
    }

    [Fact]
    public void Hunter_OnlyHasAStaleContact_Develops()
    {
        // The threat's light has already passed (observed earlier, not this tick).
        var decision = new HunterStrategy().Decide(
            Self(), new[] { Contact(1, observedAtTick: 3, perceivedTechLevel: 50) }, Context(tick: Now));

        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>();
        decision.Posture.Should().Be(DevelopmentPosture.Develop);
    }

    [Fact]
    public void Hunter_BelowThreatThreshold_DoesNotStrike()
    {
        var decision = new HunterStrategy().Decide(
            Self(), new[] { Contact(1, Now, perceivedTechLevel: 2) }, Context(threatThreshold: 10));

        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>();
    }

    [Fact]
    public void Hunter_InOptimisticMode_NeverStrikes()
    {
        var decision = new HunterStrategy().Decide(
            Self(), new[] { Contact(1, Now, perceivedTechLevel: 100) }, Context(mode: SimulationMode.Optimistic));

        decision.Action.Should().BeOfType<CivilizationAction.StaySilent>();
        decision.Posture.Should().Be(DevelopmentPosture.Develop);
    }
}
