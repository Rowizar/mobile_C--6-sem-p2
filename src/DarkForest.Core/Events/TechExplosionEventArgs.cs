namespace DarkForest.Core;

/// <summary>A civilization's tech level jumped sharply (a tech explosion).</summary>
public sealed class TechExplosionEventArgs : EventArgs
{
    public TechExplosionEventArgs(Civilization civilization, double newTechLevel)
    {
        Civilization = civilization;
        NewTechLevel = newTechLevel;
    }

    public Civilization Civilization { get; }
    public double NewTechLevel { get; }
}
