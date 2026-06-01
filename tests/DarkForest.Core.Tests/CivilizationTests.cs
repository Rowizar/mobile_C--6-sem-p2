using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class CivilizationTests
{
    // A do-nothing strategy: the contract layer tests never exercise decisions,
    // they only need a valid strategy reference to construct a civilization.
    private sealed class NullStrategy : ICivilizationStrategy
    {
        public string Name => "Null";

        public CivilizationDecision Decide(
            CivilizationView self,
            IReadOnlyList<KnownContact> known,
            SimulationContext context) =>
            CivilizationDecision.Silent(DevelopmentPosture.Develop);
    }

    private static Civilization NewCiv(int id = 0, int createdAtTick = 0, double tech = 1.0) =>
        new(id, new Star(id, new Position(0, 0)), new NullStrategy(), tech, createdAtTick);

    [Fact]
    public void NewCivilization_IsAliveAndDevelops()
    {
        var civ = NewCiv();

        civ.IsAlive.Should().BeTrue();
        civ.Posture.Should().Be(DevelopmentPosture.Develop);
    }

    [Fact]
    public void Kill_MarksCivilizationNotAlive()
    {
        var civ = NewCiv();

        civ.Kill();

        civ.IsAlive.Should().BeFalse();
    }

    [Fact]
    public void EmissionAt_BeforeCreation_ReturnsZero()
    {
        var civ = NewCiv(createdAtTick: 5);
        civ.RecordHistory(emission: 9, techLevel: 3); // recorded at tick 5

        civ.EmissionAt(4).Should().Be(0); // a tick before it existed
    }

    [Fact]
    public void EmissionAt_RecordedTick_ReturnsStoredValue()
    {
        var civ = NewCiv(createdAtTick: 0);
        civ.RecordHistory(emission: 2, techLevel: 1); // tick 0
        civ.RecordHistory(emission: 4, techLevel: 2); // tick 1

        civ.EmissionAt(0).Should().Be(2);
        civ.EmissionAt(1).Should().Be(4);
    }

    [Fact]
    public void TechLevelAt_ReturnsHistoricalValue_NotCurrent()
    {
        var civ = NewCiv();
        civ.RecordHistory(emission: 1, techLevel: 1); // tick 0 history
        civ.TechLevel = 99; // current level moves on

        civ.TechLevelAt(0).Should().Be(1); // history keeps the past value
        civ.TechLevel.Should().Be(99);
    }

    [Fact]
    public void KnownContacts_AreOrderedBySourceId()
    {
        var civ = NewCiv();
        civ.RecordContact(new KnownContact(SourceId: 5, ObservedAtTick: 1, SourceStateTick: 1, PerceivedTechLevel: 1, Position: default));
        civ.RecordContact(new KnownContact(SourceId: 2, ObservedAtTick: 1, SourceStateTick: 1, PerceivedTechLevel: 1, Position: default));
        civ.RecordContact(new KnownContact(SourceId: 8, ObservedAtTick: 1, SourceStateTick: 1, PerceivedTechLevel: 1, Position: default));

        civ.KnownContacts().Select(c => c.SourceId).Should().Equal(2, 5, 8);
    }

    [Fact]
    public void RecordContact_SameSource_KeepsLatest()
    {
        var civ = NewCiv();
        civ.RecordContact(new KnownContact(SourceId: 3, ObservedAtTick: 1, SourceStateTick: 1, PerceivedTechLevel: 1, Position: default));
        civ.RecordContact(new KnownContact(SourceId: 3, ObservedAtTick: 7, SourceStateTick: 4, PerceivedTechLevel: 5, Position: default));

        var contacts = civ.KnownContacts();
        contacts.Should().ContainSingle();
        contacts[0].ObservedAtTick.Should().Be(7);
        contacts[0].PerceivedTechLevel.Should().Be(5);
    }
}
