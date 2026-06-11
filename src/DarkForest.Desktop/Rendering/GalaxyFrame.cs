namespace DarkForest.Desktop.Rendering;

/// <summary>
/// An immutable, GUI-agnostic snapshot of what to draw for one tick: the galaxy's
/// size plus the dots and strike lines in galaxy coordinates. The view model builds
/// one of these from the engine each tick; <c>GalaxyView</c> just scales and paints it.
/// </summary>
public sealed record GalaxyFrame(
    double Width,
    double Height,
    IReadOnlyList<StarDot> Dots,
    IReadOnlyList<StrikeSegment> Strikes);
