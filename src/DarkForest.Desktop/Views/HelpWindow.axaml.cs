using Avalonia.Controls;
using Avalonia.Platform;

namespace DarkForest.Desktop.Views;

/// <summary>F1 help: shows the repo's docs/help.md (linked in as a resource) — controls and CLI.</summary>
public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
        HelpText.Text = LoadHelpText();
    }

    private static string LoadHelpText()
    {
        try
        {
            using var stream = AssetLoader.Open(new Uri("avares://DarkForest.Desktop/Assets/help.md"));
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Exception ex)
        {
            return "Не удалось загрузить справку: " + ex.Message;
        }
    }
}
