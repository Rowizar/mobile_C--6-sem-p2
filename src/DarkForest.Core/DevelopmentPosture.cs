namespace DarkForest.Core;

/// <summary>
/// The stance a civilization takes on technological growth this tick — the core
/// dilemma of the model.
/// </summary>
public enum DevelopmentPosture
{
    /// <summary>Normal growth and normal emission: progress, but stay visible.</summary>
    Develop,

    /// <summary>
    /// Growth halted and current emission cut by a factor: actively hiding in the
    /// dark at the cost of falling behind.
    /// </summary>
    LayLow,
}
