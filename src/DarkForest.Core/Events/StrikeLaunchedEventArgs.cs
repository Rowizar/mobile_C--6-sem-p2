namespace DarkForest.Core;

/// <summary>A civilization launched a strike this tick.</summary>
public sealed class StrikeLaunchedEventArgs : EventArgs
{
    public StrikeLaunchedEventArgs(Strike strike) => Strike = strike;

    public Strike Strike { get; }
}
