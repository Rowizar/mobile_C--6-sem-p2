using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using DarkForest.Desktop.Rendering;

namespace DarkForest.Desktop.Controls;

/// <summary>
/// Tiny custom-drawn chart: one polyline per strategy showing how many of its
/// civilizations are alive over the run. Drawn directly via DrawingContext like
/// the galaxy view — no charting dependency for a 50-pixel sparkline.
/// </summary>
public sealed class SparklineView : Control
{
    public static readonly StyledProperty<SparkData?> DataProperty =
        AvaloniaProperty.Register<SparklineView, SparkData?>(nameof(Data));

    private readonly Dictionary<Color, ImmutablePen> _penCache = new();

    static SparklineView()
    {
        AffectsRender<SparklineView>(DataProperty);
    }

    public SparkData? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var data = Data;
        if (data is null || data.MaxValue <= 0)
            return;

        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 4 || height < 4)
            return;

        foreach (var series in data.Series)
        {
            var values = series.Values;
            if (values.Count < 2)
                continue;

            double X(int i) => 1 + i / (double)(values.Count - 1) * (width - 2);
            double Y(int v) => height - 2 - v / (double)data.MaxValue * (height - 4);

            var geometry = new StreamGeometry();
            using (var geometryContext = geometry.Open())
            {
                geometryContext.BeginFigure(new Point(X(0), Y(values[0])), isFilled: false);
                for (var i = 1; i < values.Count; i++)
                    geometryContext.LineTo(new Point(X(i), Y(values[i])));
                geometryContext.EndFigure(isClosed: false);
            }

            context.DrawGeometry(null, PenFor(series.Color), geometry);
        }
    }

    private ImmutablePen PenFor(Color color)
    {
        if (!_penCache.TryGetValue(color, out var pen))
            _penCache[color] = pen = new ImmutablePen(
                new ImmutableSolidColorBrush(Color.FromArgb(0xE6, color.R, color.G, color.B)), 1.3);
        return pen;
    }
}
