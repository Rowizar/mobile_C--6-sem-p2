using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using DarkForest.Desktop.Rendering;

namespace DarkForest.Desktop.Controls;

/// <summary>
/// Custom-drawn galaxy canvas. Takes a <see cref="GalaxyFrame"/> in galaxy
/// coordinates, scales it to fit the control while preserving aspect ratio, and
/// paints stars and strike lines directly via <see cref="DrawingContext"/> — fast
/// enough to redraw every tick, and exactly the "own rendering on a Canvas" the
/// brief asks for.
/// </summary>
public sealed class GalaxyView : Control
{
    public static readonly StyledProperty<GalaxyFrame?> FrameProperty =
        AvaloniaProperty.Register<GalaxyView, GalaxyFrame?>(nameof(Frame));

    private static readonly IImmutableSolidColorBrush BackgroundBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0x0A, 0x0A, 0x14)); // deep space

    private static readonly ImmutablePen StrikePen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0xC0, 0xFF, 0x6E, 0x6E)), 1);

    // Cache one brush per colour so we don't allocate per dot per frame.
    private readonly Dictionary<Color, IImmutableSolidColorBrush> _brushCache = new();

    static GalaxyView()
    {
        // Repaint whenever the frame is replaced (the view model swaps it each tick).
        AffectsRender<GalaxyView>(FrameProperty);
    }

    public GalaxyFrame? Frame
    {
        get => GetValue(FrameProperty);
        set => SetValue(FrameProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        context.FillRectangle(BackgroundBrush, new Rect(size));

        var frame = Frame;
        if (frame is null || frame.Width <= 0 || frame.Height <= 0)
            return;

        const double margin = 10;
        var scale = Math.Min(
            (size.Width - 2 * margin) / frame.Width,
            (size.Height - 2 * margin) / frame.Height);
        if (scale <= 0)
            return;

        // Centre the scaled galaxy in the control.
        var offsetX = margin + (size.Width - 2 * margin - frame.Width * scale) / 2;
        var offsetY = margin + (size.Height - 2 * margin - frame.Height * scale) / 2;

        Point Map(double x, double y) => new(offsetX + x * scale, offsetY + y * scale);

        foreach (var strike in frame.Strikes)
            context.DrawLine(StrikePen, Map(strike.X1, strike.Y1), Map(strike.X2, strike.Y2));

        foreach (var dot in frame.Dots)
            context.DrawEllipse(BrushFor(dot.Color), null, Map(dot.X, dot.Y), dot.Radius, dot.Radius);
    }

    private IImmutableSolidColorBrush BrushFor(Color color)
    {
        if (!_brushCache.TryGetValue(color, out var brush))
        {
            brush = new ImmutableSolidColorBrush(color);
            _brushCache[color] = brush;
        }

        return brush;
    }
}
