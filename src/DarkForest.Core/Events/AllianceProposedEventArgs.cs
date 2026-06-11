namespace DarkForest.Core;

/// <summary>A civilization launched an alliance proposal this tick (it will take
/// Δ ticks of signal flight to arrive).</summary>
public sealed class AllianceProposedEventArgs : EventArgs
{
    public AllianceProposedEventArgs(Civilization proposer, Civilization target)
    {
        Proposer = proposer;
        Target = target;
    }

    public Civilization Proposer { get; }
    public Civilization Target { get; }
}
