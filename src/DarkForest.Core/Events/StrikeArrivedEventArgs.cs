namespace DarkForest.Core;

/// <summary>
/// A strike reached its target star. <see cref="Target"/> is the civilization
/// that took the hit, or null if the star was empty on arrival; <see cref="Destroyed"/>
/// says whether it was actually destroyed (a grown/exploded target can survive).
/// </summary>
public sealed class StrikeArrivedEventArgs : EventArgs
{
    public StrikeArrivedEventArgs(Strike strike, Civilization? target, bool destroyed)
    {
        Strike = strike;
        Target = target;
        Destroyed = destroyed;
    }

    public Strike Strike { get; }
    public Civilization? Target { get; }
    public bool Destroyed { get; }
}
