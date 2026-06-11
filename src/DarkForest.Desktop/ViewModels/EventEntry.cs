using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace DarkForest.Desktop.ViewModels;

/// <summary>One line of the chronicle: the tick it happened on, the message and
/// a colour by kind (kills red, strikes pink, contacts gold), mirroring the
/// reference ticker.</summary>
public sealed record EventEntry(int Tick, string Message, EventKind Kind)
{
    private static readonly IImmutableSolidColorBrush InfoBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xC8, 0xD2, 0xE4));
    private static readonly IImmutableSolidColorBrush ContactBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xF5, 0xB9, 0x42));
    private static readonly IImmutableSolidColorBrush StrikeBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xFF, 0xB1, 0xAC));
    private static readonly IImmutableSolidColorBrush KillBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xE8, 0x55, 0x4D));
    private static readonly IImmutableSolidColorBrush ExplosionBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0xA8, 0xC0, 0xE8));
    private static readonly IImmutableSolidColorBrush AllianceBrush =
        new ImmutableSolidColorBrush(Color.FromRgb(0x86, 0xD9, 0xB0));

    public string TickLabel => $"t={Tick}";

    public IBrush Brush => Kind switch
    {
        EventKind.Contact => ContactBrush,
        EventKind.Strike => StrikeBrush,
        EventKind.Kill => KillBrush,
        EventKind.Explosion => ExplosionBrush,
        EventKind.Alliance => AllianceBrush,
        _ => InfoBrush,
    };
}
