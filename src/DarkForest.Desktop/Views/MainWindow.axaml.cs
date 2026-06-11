using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DarkForest.Desktop.Controls;
using DarkForest.Desktop.Settings;
using DarkForest.Desktop.ViewModels;

namespace DarkForest.Desktop.Views;

public partial class MainWindow : Window
{
    private HelpWindow? _helpWindow; // single instance; F1 re-activates instead of stacking copies

    public MainWindow()
    {
        InitializeComponent();

        // Tunnel so the window sees the key before a focused button/combo box swallows it
        // (otherwise Space would re-trigger the focused button instead of play/pause).
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        switch (e.Key)
        {
            case Key.Space:
                vm.PlayPauseCommand.Execute(null);
                break;
            case Key.Add or Key.OemPlus:
                vm.FasterCommand.Execute(null);
                break;
            case Key.Subtract or Key.OemMinus:
                vm.SlowerCommand.Execute(null);
                break;
            case Key.R:
                vm.RestartCommand.Execute(null);
                break;
            case Key.N:
                vm.NewGalaxyCommand.Execute(null);
                break;
            case Key.F1:
                ShowHelp();
                break;
            case Key.Escape:
                vm.SelectedCivId = null;
                break;
            case Key.OemComma when e.KeyModifiers.HasFlag(KeyModifiers.Control):
                _ = OpenSettingsAsync(vm);
                break;
            default:
                return; // not a hotkey — leave it for normal handling
        }

        e.Handled = true;
    }

    /// <summary>Click on the canvas: translate to galaxy coordinates and (de)select
    /// the nearest civilization — its dossier and knowledge web follow.</summary>
    private void OnGalaxyPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm || sender is not GalaxyView view)
            return;

        var point = e.GetPosition(view);
        if (view.TryMapToGalaxy(point, out var galaxyX, out var galaxyY))
            vm.SelectCivAt(galaxyX, galaxyY);
    }

    private void ShowHelp()
    {
        if (_helpWindow is null)
        {
            _helpWindow = new HelpWindow();
            _helpWindow.Closed += (_, _) => _helpWindow = null;
            _helpWindow.Show(this);
        }
        else
        {
            _helpWindow.Activate();
        }
    }

    private async Task OpenSettingsAsync(MainWindowViewModel vm)
    {
        var updated = await new SettingsWindow(vm.Settings).ShowDialog<AppSettings?>(this);
        if (updated is null)
            return; // cancelled

        SettingsStore.Save(updated);
        App.ApplyTheme(updated.Theme);
        vm.ApplySettings(updated);
    }
}
