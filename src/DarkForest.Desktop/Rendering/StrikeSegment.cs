namespace DarkForest.Desktop.Rendering;

/// <summary>A strike in flight, drawn as a line from its origin to its current front,
/// both in galaxy coordinates.</summary>
public readonly record struct StrikeSegment(double X1, double Y1, double X2, double Y2);
