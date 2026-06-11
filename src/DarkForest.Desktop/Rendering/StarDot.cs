namespace DarkForest.Desktop.Rendering;

/// <summary>An empty star drawn as a faint backdrop dot, in galaxy coordinates.
/// Radius and alpha vary slightly per star (derived from its id) so the field
/// reads as a starfield rather than a uniform grid of pixels.</summary>
public readonly record struct StarDot(double X, double Y, double Radius, double Alpha);
