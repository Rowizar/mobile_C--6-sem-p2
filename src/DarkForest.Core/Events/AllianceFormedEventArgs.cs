namespace DarkForest.Core;

/// <summary>Two civilizations concluded an alliance (the conclusion roll passed).</summary>
public sealed class AllianceFormedEventArgs : EventArgs
{
    public AllianceFormedEventArgs(Civilization first, Civilization second)
    {
        First = first;
        Second = second;
    }

    public Civilization First { get; }
    public Civilization Second { get; }
}
