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

    public Color ColorFor(string strategyName) =>
        _colors.TryGetValue(strategyName, out var color) ? color : Colors.White;

    // Hues follow the reference mock-up: "hush" slate for the quiet, "beacon"
    // gold for the loud, "ruin" red for the dangerous.
    private static Dictionary<string, Color> Defaults() => new()
    {
        ["Hider"] = Color.FromRgb(0x5D, 0x8F, 0x93),       // hush teal-slate — survives by hiding
        ["Broadcaster"] = Color.FromRgb(0xF5, 0xB9, 0x42), // beacon gold — loud and exposed
        ["Hunter"] = Color.FromRgb(0xE8, 0x55, 0x4D),      // ruin red — strikes first
    };
}
