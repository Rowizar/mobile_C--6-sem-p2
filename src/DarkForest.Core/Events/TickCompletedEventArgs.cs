namespace DarkForest.Core;

/// <summary>A tick finished; carries the snapshot taken at its end.</summary>
public sealed class TickCompletedEventArgs : EventArgs
{
    public TickCompletedEventArgs(SimulationSnapshot snapshot) => Snapshot = snapshot;

    public SimulationSnapshot Snapshot { get; }
}
