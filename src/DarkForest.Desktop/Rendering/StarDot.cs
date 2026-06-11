using Avalonia.Media;

namespace DarkForest.Desktop.Rendering;

/// <summary>A single star to draw, in galaxy coordinates. Empty stars and living
/// civilizations differ only by radius and colour, computed by the view model.</summary>
public readonly record struct StarDot(double X, double Y, double Radius, Color Color);
