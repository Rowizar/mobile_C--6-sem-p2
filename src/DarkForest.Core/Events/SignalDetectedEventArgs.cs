namespace DarkForest.Core;

/// <summary>An observer detected (or refreshed its stale knowledge of) a source this tick.</summary>
public sealed class SignalDetectedEventArgs : EventArgs
{
    public SignalDetectedEventArgs(Civilization observer, KnownContact contact)
    {
        Observer = observer;
        Contact = contact;
    }

    public Civilization Observer { get; }
    public KnownContact Contact { get; }
}
