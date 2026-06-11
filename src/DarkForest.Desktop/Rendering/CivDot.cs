using Avalonia.Media;

namespace DarkForest.Desktop.Rendering;

/// <summary>A civilization to draw: position in galaxy coordinates, radius in
/// view pixels (grows with tech level), strategy colour and visual state. The
/// view model computes everything; the view only paints.</summary>
public readonly record struct CivDot(double X, double Y, double Radius, Color Color, CivDotState State);
