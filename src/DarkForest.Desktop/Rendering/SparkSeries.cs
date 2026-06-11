using Avalonia.Media;

namespace DarkForest.Desktop.Rendering;

/// <summary>One sparkline curve: a strategy's colour and its alive counts over
/// the sampled ticks. The values list is owned by the view model and only ever
/// mutated on the UI thread.</summary>
public sealed record SparkSeries(Color Color, IReadOnlyList<int> Values);
