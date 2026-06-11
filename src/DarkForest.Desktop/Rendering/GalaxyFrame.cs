namespace DarkForest.Desktop.Rendering;

/// <summary>
/// An immutable, GUI-agnostic snapshot of what to draw for one tick: the galaxy's
/// size plus every visual layer in galaxy coordinates — backdrop stars, civilization
/// dots, strike tracers, transient effects, knowledge lines and the selection. The
/// view model builds one of these from the engine each tick; <c>GalaxyView</c> just
/// scales and paints it.
/// </summary>
public sealed record GalaxyFrame(
    double Width,
    double Height,
    IReadOnlyList<StarDot> EmptyStars,
    IReadOnlyList<CivDot> Civs,
    IReadOnlyList<StrikeSegment> Strikes,
    IReadOnlyList<EffectShape> Effects,
    IReadOnlyList<AllianceLink> AllianceLinks,
    IReadOnlyList<KnowledgeLine> KnowledgeLines,
    SelectionMarker? Selection);
