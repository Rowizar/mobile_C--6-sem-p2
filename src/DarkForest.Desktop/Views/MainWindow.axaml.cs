using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DarkForest.Desktop.ViewModels;

namespace DarkForest.Desktop.Views;

public partial class MainWindow : Window
{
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
                new HelpWindow().Show(this);
                break;
            default:
                return; // not a hotkey — leave it for normal handling
        }

        e.Handled = true;
    }
}
