namespace DarkForest.Desktop.Rendering;

/// <summary>Everything the sparkline needs for one redraw: the y-axis cap
/// (initial population, so curves only ever sink) and one series per strategy.
/// A fresh record is swapped in per tick to trigger the repaint.</summary>
public sealed record SparkData(int MaxValue, IReadOnlyList<SparkSeries> Series);
