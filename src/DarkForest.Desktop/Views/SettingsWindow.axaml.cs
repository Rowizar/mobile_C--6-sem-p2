using Avalonia.Controls;
using Avalonia.Interactivity;
using DarkForest.Desktop.Settings;
using DarkForest.Desktop.ViewModels;

namespace DarkForest.Desktop.Views;

/// <summary>
/// Ctrl+, settings dialog. Edits a copy of the settings and returns the new
/// <see cref="AppSettings"/> on save, or null on cancel (via <c>ShowDialog&lt;AppSettings?&gt;</c>).
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly AppSettings _original;

    // Parameterless ctor for the XAML previewer.
    public SettingsWindow() : this(new AppSettings())
    {
    }

    public SettingsWindow(AppSettings settings)
    {
        _original = settings;
        InitializeComponent();
        DataContext = new SettingsViewModel(settings);
    }

    private void OnSave(object? sender, RoutedEventArgs e)
    {
        var vm = (SettingsViewModel)DataContext!;
        Close(new AppSettings
        {
            Theme = vm.Theme,
            DefaultSpeedLevel = vm.SpeedLevel,
            DefaultMode = vm.Mode,
            StrategyColors = _original.StrategyColors, // preserve palette overrides not edited here
        });
    }

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(null);
}
