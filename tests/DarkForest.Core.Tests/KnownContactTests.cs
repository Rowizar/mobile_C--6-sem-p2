using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class KnownContactTests
{
    [Fact]
    public void Delay_EqualsObservedMinusSourceState()
    {
        var contact = new KnownContact(
            SourceId: 1,
            ObservedAtTick: 30,
            SourceStateTick: 18,
            PerceivedTechLevel: 4,
            Position: new Position(10, 10));

        // The knowledge is 12 ticks out of date — the signal's flight time.
        contact.Delay.Should().Be(12);
    }

    [Fact]
    public void SimulationContext_IsThreat_RespectsThreshold()
    {
        var context = new SimulationContext(CurrentTick: 0, Mode: SimulationMode.Classic, ThreatTechThreshold: 5);

        var weak = new KnownContact(1, 10, 10, PerceivedTechLevel: 4.9, Position: default);
        var strong = new KnownContact(2, 10, 10, PerceivedTechLevel: 5.0, Position: default);

        context.IsThreat(weak).Should().BeFalse();
        context.IsThreat(strong).Should().BeTrue();
    }
}
