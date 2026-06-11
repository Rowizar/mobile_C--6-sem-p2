namespace DarkForest.Desktop.Rendering;

/// <summary>A line from the selected civilization to one of its known contacts,
/// in galaxy coordinates. Threat contacts are highlighted; the line makes the
/// "who knows about whom" web visible on the canvas.</summary>
public readonly record struct KnowledgeLine(double X1, double Y1, double X2, double Y2, bool IsThreat);
