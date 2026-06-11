namespace DarkForest.Core;

/// <summary>
/// Places the starting civilizations onto galaxy stars from a config's strategy
/// allocations. Star choice goes through the injected <see cref="Random"/>
/// (a seeded Fisher–Yates shuffle), so the whole starting layout is reproducible
/// from the seed. Civilization ids are assigned in creation order, which is also
/// the order strategies are listed, giving a stable, id-ordered population.
/// </summary>
public static class WorldBuilder
{
    public static IReadOnlyList<Civilization> PlaceStartingCivilizations(
        SimulationConfig config,
        Galaxy galaxy,
        Random random)
    {
        var total = config.StartingCivilizationCount;
        if (total <= 0)
            throw new ArgumentException("The starting population must contain at least one civilization.", nameof(config));
        if (total > galaxy.Count)
            throw new ArgumentException(
                $"Cannot place {total} civilizations on {galaxy.Count} stars.", nameof(config));

        var chosenStarIds = ChooseStars(galaxy.Count, total, random);

        var civilizations = new List<Civilization>(total);
        var nextStarSlot = 0;
        var nextCivId = 0;
        foreach (var allocation in config.StartingStrategies)
        {
            for (var i = 0; i < allocation.Count; i++)
            {
                var star = galaxy.StarById(chosenStarIds[nextStarSlot++]);
                civilizations.Add(new Civilization(
                    id: nextCivId++,
                    star: star,
                    strategy: allocation.Strategy,
                    initialTechLevel: config.InitialTechLevel,
                    createdAtTick: 0,
                    personality: random.NextDouble())); // one seeded draw per civ, id order
            }
        }

        return civilizations;
    }

    /// <summary>
    /// First <paramref name="count"/> star ids of a seeded shuffle of 0..starCount-1.
    /// Partial Fisher–Yates: deterministic, and uses random in a fixed sequence.
    /// </summary>
    private static int[] ChooseStars(int starCount, int count, Random random)
    {
        var ids = new int[starCount];
        for (var i = 0; i < starCount; i++)
            ids[i] = i;

        for (var i = 0; i < count; i++)
        {
            var j = i + random.Next(starCount - i); // pick from the unshuffled tail
            (ids[i], ids[j]) = (ids[j], ids[i]);
        }

        return ids[..count];
    }
}
