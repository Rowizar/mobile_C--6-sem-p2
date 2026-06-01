namespace DarkForest.Core;

/// <summary>
/// A civilization was destroyed by a strike. <see cref="Aggressor"/> may be null
/// if it had itself died before its strike landed.
/// </summary>
public sealed class CivilizationDestroyedEventArgs : EventArgs
{
    public CivilizationDestroyedEventArgs(Civilization victim, Civilization? aggressor)
    {
        Victim = victim;
        Aggressor = aggressor;
    }

    public Civilization Victim { get; }
    public Civilization? Aggressor { get; }
}
