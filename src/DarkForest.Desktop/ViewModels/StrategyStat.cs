using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DarkForest.Desktop.ViewModels;

/// <summary>One row of the live statistics panel: a strategy, its legend colour and
/// how many of its civilizations are currently alive.</summary>
public partial class StrategyStat : ObservableObject
{
    public StrategyStat(string name, Color color)
    {
        Name = name;
        Brush = new ImmutableSolidColorBrush(color);
    }

    public string Name { get; }

    /// <summary>Legend swatch brush (matches the colour on the galaxy canvas).</summary>
    public IBrush Brush { get; }

    [ObservableProperty]
    private int _alive;
}
