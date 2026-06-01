using DarkForest.Core;
using FluentAssertions;

namespace DarkForest.Core.Tests;

public class GalaxyGeneratorTests
{
    [Fact]
    public void Generate_SameSeed_ProducesIdenticalLayout()
    {
        var first = GalaxyGenerator.Generate(new Random(42), starCount: 50, width: 200, height: 200);
        var second = GalaxyGenerator.Generate(new Random(42), starCount: 50, width: 200, height: 200);

        first.Stars.Select(s => s.Position)
            .Should().Equal(second.Stars.Select(s => s.Position));
    }

    [Fact]
    public void Generate_DifferentSeed_ProducesDifferentLayout()
    {
        var first = GalaxyGenerator.Generate(new Random(1), starCount: 50, width: 200, height: 200);
        var second = GalaxyGenerator.Generate(new Random(2), starCount: 50, width: 200, height: 200);

        first.Stars.Select(s => s.Position)
            .Should().NotEqual(second.Stars.Select(s => s.Position));
    }

    [Fact]
    public void Generate_AssignsContiguousIdsFromZero()
    {
        var galaxy = GalaxyGenerator.Generate(new Random(7), starCount: 10, width: 50, height: 50);

        galaxy.Stars.Select(s => s.Id).Should().Equal(Enumerable.Range(0, 10));
    }

    [Fact]
    public void Generate_PlacesEveryStarInsideField()
    {
        const double width = 120;
        const double height = 80;

        var galaxy = GalaxyGenerator.Generate(new Random(99), starCount: 500, width: width, height: height);

        galaxy.Stars.Should().OnlyContain(s =>
            s.Position.X >= 0 && s.Position.X <= width &&
            s.Position.Y >= 0 && s.Position.Y <= height);
    }

    [Fact]
    public void Generate_NonPositiveStarCount_Throws()
    {
        var act = () => GalaxyGenerator.Generate(new Random(1), starCount: 0, width: 10, height: 10);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
