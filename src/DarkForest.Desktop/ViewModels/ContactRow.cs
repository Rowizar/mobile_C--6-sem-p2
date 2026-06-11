using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace DarkForest.Desktop.ViewModels;

/// <summary>One row of the dossier's contact list: what the selected civilization
/// believes about another one — stale by Δ ticks of signal flight (thesis #1 made
/// readable). Threats are tinted like on the canvas.</summary>
public sealed record ContactRow(string Text, bool IsThreat)
{
    private static readonly IImmutableSolidColorBrush ThreatBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xE8, 0x9A, 0x94));
    private static readonly IImmutableSolidColorBrush CalmBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0x76, 0x82, 0x9C));

    public IBrush Brush => IsThreat ? ThreatBrush : CalmBrush;
}
