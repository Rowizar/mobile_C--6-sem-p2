namespace DarkForest.Desktop.Rendering;

/// <summary>A bond between two living allies, drawn as a faint golden thread
/// between their stars (galaxy coordinates).</summary>
public readonly record struct AllianceLink(double X1, double Y1, double X2, double Y2);
