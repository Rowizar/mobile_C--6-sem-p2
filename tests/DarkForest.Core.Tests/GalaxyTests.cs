using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class GalaxyTests
{
    private static Galaxy BuildGalaxy(params (double X, double Y)[] points)
    {
        var stars = points
            .Select((p, id) => new Star(id, new Position(p.X, p.Y)))
            .ToList();
        return new Galaxy(stars, width: 100, height: 100);
    }

    [Fact]
    public void Stars_AreExposedInAscendingIdOrder()
    {
        var galaxy = BuildGalaxy((10, 10), (20, 20), (30, 30));

        galaxy.Stars.Select(s => s.Id).Should().Equal(0, 1, 2);
    }

    [Fact]
    public void Distance_IsSymmetricAndEuclidean()
    {
        var galaxy = BuildGalaxy((0, 0), (3, 4)); // classic 3-4-5 triangle

        galaxy.Distance(0, 1).Should().Be(5);
        galaxy.Distance(1, 0).Should().Be(5);
    }

    [Fact]
    public void SquaredDistance_EqualsDistanceSquared()
    {
        var galaxy = BuildGalaxy((0, 0), (3, 4));

        galaxy.SquaredDistance(0, 1).Should().Be(25);
    }

    [Fact]
    public void StarsWithin_ReturnsNeighboursInRadius_OrderedById_ExcludingCenter()
    {
        // Center at origin; neighbours at distances 5, 10 and 50.
        var galaxy = BuildGalaxy((0, 0), (3, 4), (6, 8), (30, 40));

        var within = galaxy.StarsWithin(centerId: 0, radius: 11);

        within.Select(s => s.Id).Should().Equal(1, 2); // 5 and 10 are in; 50 is out; center excluded
    }

    [Fact]
    public void StarsWithin_IncludesStarExactlyOnRadius()
    {
        var galaxy = BuildGalaxy((0, 0), (3, 4)); // distance 5

        galaxy.StarsWithin(centerId: 0, radius: 5)
            .Select(s => s.Id)
            .Should().Equal(1);
    }

    [Fact]
    public void Constructor_NonContiguousIds_Throws()
    {
        var stars = new List<Star>
        {
            new(0, new Position(0, 0)),
            new(2, new Position(1, 1)), // gap: id 1 missing
        };

        var act = () => new Galaxy(stars, 10, 10);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_EmptyStarList_Throws()
    {
        var act = () => new Galaxy(new List<Star>(), 10, 10);

        act.Should().Throw<ArgumentException>();
    }
}
