using Avalonia.Media;

namespace DarkForest.Desktop;

/// <summary>
/// Maps strategy names to the colours used both on the galaxy canvas and in the
/// legend. Defaults are sensible and high-contrast; settings can override them later.
/// </summary>
public sealed class StrategyPalette
{
    private readonly Dictionary<string, Color> _colors;

    public StrategyPalette(IReadOnlyDictionary<string, Color>? overrides = null)
    {
        _colors = Defaults();
        if (overrides is not null)
            foreach (var (name, color) in overrides)
                _colors[name] = color;
    }

    /// <summary>Colour for an empty (unoccupied) star.</summary>
    public static Color Empty { get; } = Color.FromRgb(0x4A, 0x4A, 0x55);

    public Color ColorFor(string strategyName) =>
        _colors.TryGetValue(strategyName, out var color) ? color : Colors.White;

    private static Dictionary<string, Color> Defaults() => new()
    {
        ["Hider"] = Color.FromRgb(0x4C, 0xAF, 0x50),       // green — survives by hiding
        ["Broadcaster"] = Color.FromRgb(0xFF, 0xC1, 0x07), // amber — loud and exposed
        ["Hunter"] = Color.FromRgb(0xE5, 0x39, 0x35),      // red — strikes first
    };
}
