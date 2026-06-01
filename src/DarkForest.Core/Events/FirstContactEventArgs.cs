namespace DarkForest.Core;

/// <summary>An observer detected a particular source for the very first time.</summary>
public sealed class FirstContactEventArgs : EventArgs
{
    public FirstContactEventArgs(Civilization observer, Civilization source)
    {
        Observer = observer;
        Source = source;
    }

    public Civilization Observer { get; }
    public Civilization Source { get; }
}
