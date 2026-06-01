namespace DarkForest.Core;

/// <summary>
/// How the simulation handles the chain of suspicion (the preventive strike).
/// </summary>
public enum SimulationMode
{
    /// <summary>Full dark-forest logic: Hunter strikes detected others preventively.</summary>
    Classic,

    /// <summary>
    /// The chain of suspicion is switched off — Hunter never strikes first. Shows
    /// how fragile a peaceful galaxy is once someone defects.
    /// </summary>
    Optimistic,
}
