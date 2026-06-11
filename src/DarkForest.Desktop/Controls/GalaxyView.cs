using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using DarkForest.Desktop.Rendering;

namespace DarkForest.Desktop.Controls;

/// <summary>
/// Custom-drawn galaxy canvas. Takes a <see cref="GalaxyFrame"/> in galaxy
/// coordinates, scales it to fit the control while preserving aspect ratio, and
/// paints every layer directly via <see cref="DrawingContext"/> — fast enough to
/// redraw every tick, and exactly the "own rendering on a Canvas" the brief asks
/// for. Visual language follows the reference mock-up: deep void background,
/// glowing dots for developing civs, dimmed dots with a dashed ring for those
/// laying low, a red cross for the destroyed, short tracers for strikes and
/// expanding rings for one-off events.
/// </summary>
public sealed class GalaxyView : Control
{
    public static readonly StyledProperty<GalaxyFrame?> FrameProperty =
        AvaloniaProperty.Register<GalaxyView, GalaxyFrame?>(nameof(Frame));

    private const double FieldMargin = 12;

    // ---- Fixed palette of the void (space stays dark in any app theme) ----
    private static readonly IImmutableSolidColorBrush BackgroundBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0x05, 0x08, 0x0F));

    private static readonly Color BackdropStarColor = Color.FromRgb(0x9F, 0xB2, 0xD8);
    private static readonly Color SignalRingColor = Color.FromRgb(0xF5, 0xB9, 0x42);   // beacon gold
    private static readonly Color DeathRingColor = Color.FromRgb(0xE8, 0x55, 0x4D);    // ruin red
    private static readonly Color BoomColor = Color.FromRgb(0xFF, 0x8C, 0x6E);
    private static readonly Color PuffColor = Color.FromRgb(0x96, 0xA0, 0xB4);

    private static readonly ImmutablePen StrikePen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0xD9, 0xFF, 0x63, 0x5A)), 1.6);

    private static readonly IImmutableSolidColorBrush StrikeHeadBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xFF, 0x8D, 0x85));

    private static readonly IImmutableSolidColorBrush DeadCoreBrush =
        new ImmutableSolidColorBrush(Color.FromArgb(0xCC, 0x7A, 0x28, 0x30));

    private static readonly ImmutablePen DeadCrossPen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0x8C, 0xE8, 0x55, 0x4D)), 1.3);

    private static readonly ImmutablePen SelectionPen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0xE6, 0xF0, 0xF5, 0xFF)), 1.4);

    private static readonly ImmutablePen ThreatLinePen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0x80, 0xE8, 0x55, 0x4D)), 1,
            new ImmutableDashStyle(new[] { 5.0, 4.0 }, 0));

    private static readonly ImmutablePen AllianceLinkPen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0x4D, 0xF5, 0xB9, 0x42)), 1);

    private static readonly ImmutablePen NeutralLinePen =
        new(new ImmutableSolidColorBrush(Color.FromArgb(0x2E, 0x6C, 0xA0, 0xDC)), 1);

    private static readonly IImmutableSolidColorBrush LabelBrush =
        new ImmutableSolidColorBrush(Color.FromArgb(0xEB, 0xF0, 0xF5, 0xFF));

    private static readonly Typeface LabelTypeface =
        new("Cascadia Mono,Consolas,Menlo,monospace", weight: FontWeight.SemiBold);

    // ---- Per-colour caches so we do not allocate per dot per frame ----
    private readonly Dictionary<Color, IImmutableSolidColorBrush> _solidCache = new();
    private readonly Dictionary<Color, IImmutableSolidColorBrush> _dimCache = new();
    private readonly Dictionary<Color, IImmutableBrush> _glowCache = new();
    private readonly Dictionary<Color, ImmutablePen> _dashedRingCache = new();
    private readonly Dictionary<byte, IImmutableSolidColorBrush> _backdropCache = new();

    // Last applied galaxy→view transform, kept for hit-testing clicks back into
    // galaxy coordinates (the window asks via TryMapToGalaxy).
    private double _scale;
    private double _offsetX;
    private double _offsetY;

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

    /// <summary>Map a point in control coordinates back into galaxy coordinates.
    /// False when no frame has been rendered yet.</summary>
    public bool TryMapToGalaxy(Point viewPoint, out double galaxyX, out double galaxyY)
    {
        galaxyX = galaxyY = 0;
        if (_scale <= 0)
            return false;

        galaxyX = (viewPoint.X - _offsetX) / _scale;
        galaxyY = (viewPoint.Y - _offsetY) / _scale;
        return true;
    }

    public override void Render(DrawingContext context)
    {
        var size = Bounds.Size;
        var bounds = new Rect(size);
        using var clip = context.PushClip(new RoundedRect(bounds, 10));
        context.FillRectangle(BackgroundBrush, bounds);

        var frame = Frame;
        if (frame is null || frame.Width <= 0 || frame.Height <= 0)
            return;

        _scale = Math.Min(
            (size.Width - 2 * FieldMargin) / frame.Width,
            (size.Height - 2 * FieldMargin) / frame.Height);
        if (_scale <= 0)
            return;

        // Centre the scaled galaxy in the control.
        _offsetX = FieldMargin + (size.Width - 2 * FieldMargin - frame.Width * _scale) / 2;
        _offsetY = FieldMargin + (size.Height - 2 * FieldMargin - frame.Height * _scale) / 2;

        Point Map(double x, double y) => new(_offsetX + x * _scale, _offsetY + y * _scale);

        // Layer order matters: backdrop → effects → knowledge web → strikes →
        // civilizations → selection. Later layers must stay readable on top.
        foreach (var star in frame.EmptyStars)
            context.DrawEllipse(BackdropBrush(star.Alpha), null, Map(star.X, star.Y), star.Radius, star.Radius);

        foreach (var effect in frame.Effects)
            DrawEffect(context, effect, Map(effect.X, effect.Y), effect.Radius * _scale);

        // Golden threads between allies — under the dots, above the backdrop.
        foreach (var link in frame.AllianceLinks)
            context.DrawLine(AllianceLinkPen, Map(link.X1, link.Y1), Map(link.X2, link.Y2));

        foreach (var line in frame.KnowledgeLines)
            context.DrawLine(line.IsThreat ? ThreatLinePen : NeutralLinePen,
                Map(line.X1, line.Y1), Map(line.X2, line.Y2));

        foreach (var strike in frame.Strikes)
        {
            context.DrawLine(StrikePen, Map(strike.X1, strike.Y1), Map(strike.X2, strike.Y2));
            context.DrawEllipse(StrikeHeadBrush, null, Map(strike.X2, strike.Y2), 2.1, 2.1);
        }

        foreach (var civ in frame.Civs)
            DrawCiv(context, civ, Map(civ.X, civ.Y));

        if (frame.Selection is { } selection)
            DrawSelection(context, selection, Map(selection.X, selection.Y));
    }

    private void DrawCiv(DrawingContext context, CivDot civ, Point centre)
    {
        switch (civ.State)
        {
            case CivDotState.Dead:
                // The ruin stays on the map: a dark core plus a red cross.
                context.DrawEllipse(DeadCoreBrush, null, centre, civ.Radius * 0.55, civ.Radius * 0.55);
                var arm = civ.Radius * 0.9;
                context.DrawLine(DeadCrossPen,
                    new Point(centre.X - arm, centre.Y - arm), new Point(centre.X + arm, centre.Y + arm));
                context.DrawLine(DeadCrossPen,
                    new Point(centre.X + arm, centre.Y - arm), new Point(centre.X - arm, centre.Y + arm));
                break;

            case CivDotState.Hiding:
                // Dimmed dot plus a dashed ring: deliberately dark, but its past
                // emissions may already be on their way to someone.
                context.DrawEllipse(DimBrush(civ.Color), null, centre, civ.Radius, civ.Radius);
                var ringRadius = civ.Radius + 3.5;
                context.DrawEllipse(null, DashedRingPen(civ.Color), centre, ringRadius, ringRadius);
                break;

            default:
                // Developing: a soft halo approximates the canvas shadow-blur glow.
                var halo = civ.Radius * 3.2;
                context.DrawEllipse(GlowBrush(civ.Color), null, centre, halo, halo);
                context.DrawEllipse(SolidBrush(civ.Color), null, centre, civ.Radius, civ.Radius);
                break;
        }
    }

    // Effect radii arrive in galaxy units (rings sweep world space); the caller
    // pre-scales them to view pixels.
    private static void DrawEffect(DrawingContext context, EffectShape effect, Point centre, double radius)
    {
        var alpha = (byte)Math.Clamp(effect.Alpha * 255, 0, 255);
        if (alpha == 0)
            return;

        switch (effect.Kind)
        {
            case EffectKind.Boom:
                var boomBrush = new ImmutableSolidColorBrush(
                    Color.FromArgb(alpha, BoomColor.R, BoomColor.G, BoomColor.B));
                context.DrawEllipse(boomBrush, null, centre, radius, radius);
                break;

            default:
                var color = effect.Kind switch
                {
                    EffectKind.SignalRing => SignalRingColor,
                    EffectKind.DeathRing => DeathRingColor,
                    _ => PuffColor,
                };
                var pen = new ImmutablePen(
                    new ImmutableSolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B)),
                    effect.Kind == EffectKind.DeathRing ? 2.0 : 1.4);
                context.DrawEllipse(null, pen, centre, radius, radius);
                break;
        }
    }

    private static void DrawSelection(DrawingContext context, SelectionMarker selection, Point centre)
    {
        context.DrawEllipse(null, SelectionPen, centre, 13, 13);

        var text = new FormattedText(
            selection.Label,
            System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            LabelTypeface,
            12,
            LabelBrush);
        context.DrawText(text, new Point(centre.X + 15, centre.Y - 21));
    }

    // ---- Brush/pen caches ----

    private IImmutableSolidColorBrush SolidBrush(Color color)
    {
        if (!_solidCache.TryGetValue(color, out var brush))
            _solidCache[color] = brush = new ImmutableSolidColorBrush(color);
        return brush;
    }

    private IImmutableSolidColorBrush DimBrush(Color color)
    {
        if (!_dimCache.TryGetValue(color, out var brush))
            _dimCache[color] = brush = new ImmutableSolidColorBrush(
                Color.FromArgb(0x73, color.R, color.G, color.B));
        return brush;
    }

    private IImmutableBrush GlowBrush(Color color)
    {
        if (!_glowCache.TryGetValue(color, out var brush))
        {
            // Radial gradient from a soft centre to fully transparent edge — the
            // closest DrawingContext gets to the reference's shadow-blur glow.
            var gradient = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0x66, color.R, color.G, color.B), 0),
                    new GradientStop(Color.FromArgb(0x00, color.R, color.G, color.B), 1),
                },
            };
            _glowCache[color] = brush = gradient.ToImmutable();
        }

        return brush;
    }

    private ImmutablePen DashedRingPen(Color color)
    {
        if (!_dashedRingCache.TryGetValue(color, out var pen))
            _dashedRingCache[color] = pen = new ImmutablePen(
                new ImmutableSolidColorBrush(Color.FromArgb(0x8C, color.R, color.G, color.B)),
                1,
                new ImmutableDashStyle(new[] { 3.0, 3.0 }, 0));
        return pen;
    }

    private IImmutableSolidColorBrush BackdropBrush(double alpha)
    {
        var key = (byte)Math.Clamp(alpha * 255, 0, 255);
        if (!_backdropCache.TryGetValue(key, out var brush))
            _backdropCache[key] = brush = new ImmutableSolidColorBrush(
                Color.FromArgb(key, BackdropStarColor.R, BackdropStarColor.G, BackdropStarColor.B));
        return brush;
    }
}
