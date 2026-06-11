namespace DarkForest.Desktop.Rendering;

/// <summary>Highlight ring and label for the civilization selected by click,
/// positioned in galaxy coordinates.</summary>
public sealed record SelectionMarker(double X, double Y, string Label);
