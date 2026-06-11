namespace DarkForest.Core;

/// <summary>
/// A willing receiver failed the conclusion roll and refused the proposal. The
/// proposer has revealed itself for nothing — the refuser now holds a grievance
/// and will answer the exposure with a strike.
/// </summary>
public sealed class AllianceRefusedEventArgs : EventArgs
{
    public AllianceRefusedEventArgs(Civilization refuser, Civilization proposer)
    {
        Refuser = refuser;
        Proposer = proposer;
    }

    public Civilization Refuser { get; }
    public Civilization Proposer { get; }
}
