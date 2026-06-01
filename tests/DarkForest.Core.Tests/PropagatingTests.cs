using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class PropagatingTests
{
    private static Strike NewStrike(double distance, double speed, int launchedAtTick = 0)
    {
        // Lay the target out along the X axis so origin→target distance == `distance`.
        var origin = new Position(0, 0);
        var target = new Position(distance, 0);
        return new Strike(
            aggressorId: 0,
            targetStarId: 1,
            origin: origin,
            target: target,
            launchedAtTick: launchedAtTick,
            speed: speed,
            power: 10);
    }

    [Theory]
    [InlineData(5, 2, 3)]   // ceil(2.5) = 3
    [InlineData(10, 5, 2)]  // exact division: ceil(2.0) = 2
    [InlineData(1, 10, 1)]  // ceil(0.1) = 1
    [InlineData(100, 25, 4)]
    public void TicksToArrive_EqualsCeilDistanceOverSpeed(double distance, double speed, int expected)
    {
        NewStrike(distance, speed).TicksToArrive.Should().Be(expected);
    }

    [Fact]
    public void ArrivalTick_IsLaunchTickPlusTicksToArrive()
    {
        var strike = NewStrike(distance: 5, speed: 2, launchedAtTick: 7);

        strike.ArrivalTick.Should().Be(7 + 3);
    }

    [Fact]
    public void HasArrived_BecomesTrueExactlyAtTicksToArrive()
    {
        var strike = NewStrike(distance: 5, speed: 2); // needs 3 advances

        strike.Advance();
        strike.Advance();
        strike.HasArrived.Should().BeFalse("only 2 of 3 ticks have elapsed");

        strike.Advance();
        strike.HasArrived.Should().BeTrue("the third advance covers the distance");
    }

    [Fact]
    public void CurrentPosition_InterpolatesAlongTheLine()
    {
        var strike = NewStrike(distance: 10, speed: 5); // 2 ticks; 5 units per tick

        strike.Advance(); // halfway
        strike.CurrentPosition.X.Should().BeApproximately(5, 1e-9);
        strike.CurrentPosition.Y.Should().Be(0);
    }

    [Fact]
    public void DistanceCovered_IsClampedToTotalDistance()
    {
        var strike = NewStrike(distance: 10, speed: 5);

        strike.Advance();
        strike.Advance();
        strike.Advance(); // over-advanced

        strike.DistanceCovered.Should().Be(10);
    }

    [Fact]
    public void Constructor_NonPositiveSpeed_Throws()
    {
        var act = () => NewStrike(distance: 10, speed: 0);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
