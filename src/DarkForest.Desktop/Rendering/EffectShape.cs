namespace DarkForest.Desktop.Rendering;

/// <summary>One transient effect, already resolved to draw-ready values for this
/// tick: centre and radius in galaxy units (rings sweep world space, unlike dot
/// radii which are fixed view pixels) and a 0..1 opacity. Ageing happens in the
/// view model (tick-based, hence as deterministic as the run).</summary>
public readonly record struct EffectShape(double X, double Y, double Radius, double Alpha, EffectKind Kind);
