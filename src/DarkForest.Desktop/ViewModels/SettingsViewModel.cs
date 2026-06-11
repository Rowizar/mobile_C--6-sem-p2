using CommunityToolkit.Mvvm.ComponentModel;
using DarkForest.Core;
using DarkForest.Desktop.Settings;

namespace DarkForest.Desktop.ViewModels;

/// <summary>Editable copy of the settings shown in the settings dialog.</summary>
public partial class SettingsViewModel : ObservableObject
{
    public SettingsViewModel(AppSettings settings)
    {
        _theme = settings.Theme;
        _speedLevel = settings.DefaultSpeedLevel;
        _mode = settings.DefaultMode;
    }

    [ObservableProperty] private AppTheme _theme;
    [ObservableProperty] private int _speedLevel;
    [ObservableProperty] private SimulationMode _mode;

    public Array Themes { get; } = Enum.GetValues(typeof(AppTheme));
    public int[] Speeds { get; } = { 1, 2, 3, 4, 5, 6 };
    public Array Modes { get; } = Enum.GetValues(typeof(SimulationMode));
}
