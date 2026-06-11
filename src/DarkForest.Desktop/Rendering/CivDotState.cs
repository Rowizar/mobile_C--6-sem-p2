namespace DarkForest.Desktop.Rendering;

/// <summary>Visual state of a civilization dot, mapped from the domain:
/// developing civs glow, laying-low civs are dimmed with a dashed "exposed"
/// ring, destroyed civs stay on the map as a red cross.</summary>
public enum CivDotState
{
    Glowing,
    Hiding,
    Dead,
}
