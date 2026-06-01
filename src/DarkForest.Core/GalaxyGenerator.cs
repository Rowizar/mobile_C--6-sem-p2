namespace DarkForest.Core;

/// <summary>
/// Builds a galaxy by placing stars at uniformly random positions in the field.
///
/// All randomness flows through the injected <see cref="Random"/>, which the
/// engine seeds once. That is what makes a galaxy reproducible: the same seed
/// replays the exact same layout, a property demonstrated live at the defense.
/// Positions are drawn in id order (X then Y per star) so the random stream is
/// consumed in a fixed sequence.
/// </summary>
public static class GalaxyGenerator
{
    public static Galaxy Generate(Random random, int starCount, double width, double height)
    {
        if (starCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(starCount), "Galaxy needs at least one star.");

        var stars = new List<Star>(starCount);
        for (var id = 0; id < starCount; id++)
        {
            var position = new Position(random.NextDouble() * width, random.NextDouble() * height);
            stars.Add(new Star(id, position));
        }

        return new Galaxy(stars, width, height);
    }
}
