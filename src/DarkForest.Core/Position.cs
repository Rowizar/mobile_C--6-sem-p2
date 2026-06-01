namespace DarkForest.Core;

/// <summary>
/// Immutable point in 2D galaxy space. Distances are Euclidean.
/// Core defines its own point type so it never has to depend on a GUI
/// framework (Avalonia) for something this fundamental.
/// </summary>
public readonly record struct Position(double X, double Y)
{
    /// <summary>
    /// Squared distance to <paramref name="other"/>. This is the primary,
    /// exact distance value: detection compares emission against
    /// <c>1 / distance²</c>, so working in squared space avoids a needless
    /// square-root and the rounding it would introduce.
    /// </summary>
    public double SquaredDistanceTo(Position other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return dx * dx + dy * dy;
    }

    /// <summary>Euclidean distance, derived from <see cref="SquaredDistanceTo"/>.</summary>
    public double DistanceTo(Position other) => Math.Sqrt(SquaredDistanceTo(other));
}
