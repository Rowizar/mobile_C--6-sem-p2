namespace DarkForest.Core;

/// <summary>
/// A fixed set of stars in a finite (non-toroidal) rectangular field, plus the
/// geometry queries detection and colonization rely on.
///
/// Stars are stored in an array indexed by <see cref="Star.Id"/> (ids are
/// contiguous from 0), so every traversal during a simulation step happens in a
/// stable, id-ordered sequence — we never iterate a dictionary or hash set in
/// the step, which is the usual hidden source of non-determinism.
///
/// Pairwise squared distances are precomputed once. With the course-sized
/// galaxies (a few hundred stars) the O(n²) matrix is small and buys exact,
/// allocation-free distance lookups during every tick.
/// </summary>
public sealed class Galaxy
{
    private readonly Star[] _stars;          // index == Id, ordered by Id
    private readonly double[,] _sqDistances; // squared Euclidean distances, symmetric

    public Galaxy(IReadOnlyList<Star> stars, double width, double height)
    {
        if (stars.Count == 0)
            throw new ArgumentException("Galaxy must contain at least one star.", nameof(stars));
        if (width <= 0 || height <= 0)
            throw new ArgumentException("Field size must be positive.", nameof(width));

        Width = width;
        Height = height;

        _stars = new Star[stars.Count];
        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars[i];
            // Contiguous, ordered ids are an invariant the whole engine leans on
            // for O(1) lookup and deterministic iteration — fail loudly if broken.
            if (star.Id != i)
                throw new ArgumentException(
                    $"Star ids must be contiguous and ordered from 0; expected id {i} but got {star.Id}.",
                    nameof(stars));
            _stars[i] = star;
        }

        _sqDistances = BuildSquaredDistanceMatrix(_stars);
    }

    /// <summary>Field width; stars live in <c>[0, Width] × [0, Height]</c>.</summary>
    public double Width { get; }

    /// <summary>Field height.</summary>
    public double Height { get; }

    /// <summary>Number of stars in the galaxy.</summary>
    public int Count => _stars.Length;

    /// <summary>Stars in ascending id order. Safe to iterate in a simulation step.</summary>
    public IReadOnlyList<Star> Stars => _stars;

    /// <summary>The star with the given id (the id is also its array index).</summary>
    public Star StarById(int id) => _stars[id];

    /// <summary>Exact squared distance between two stars. The primary distance value.</summary>
    public double SquaredDistance(int a, int b) => _sqDistances[a, b];

    /// <summary>Euclidean distance between two stars, derived from the squared value.</summary>
    public double Distance(int a, int b) => Math.Sqrt(_sqDistances[a, b]);

    /// <summary>
    /// Stars whose distance to the center star is at most <paramref name="radius"/>,
    /// excluding the center itself, returned in ascending id order so callers
    /// (e.g. colonization picking the lowest-id empty neighbour) stay deterministic.
    /// </summary>
    public IReadOnlyList<Star> StarsWithin(int centerId, double radius)
    {
        var radiusSquared = radius * radius;
        var result = new List<Star>();
        for (var id = 0; id < _stars.Length; id++)
        {
            if (id == centerId)
                continue;
            if (_sqDistances[centerId, id] <= radiusSquared)
                result.Add(_stars[id]);
        }

        return result;
    }

    private static double[,] BuildSquaredDistanceMatrix(Star[] stars)
    {
        var n = stars.Length;
        var distances = new double[n, n];
        for (var i = 0; i < n; i++)
        {
            for (var j = i + 1; j < n; j++)
            {
                var squared = stars[i].Position.SquaredDistanceTo(stars[j].Position);
                distances[i, j] = squared;
                distances[j, i] = squared; // symmetric — fill both halves once
            }
        }

        return distances;
    }
}
