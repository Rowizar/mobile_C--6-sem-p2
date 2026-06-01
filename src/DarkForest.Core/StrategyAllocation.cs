namespace DarkForest.Core;

/// <summary>
/// "Put <see cref="Count"/> civilizations using this <see cref="Strategy"/> into
/// the starting galaxy." Strategies are stateless pure policies, so a single
/// instance is shared by every civilization allocated from it.
/// </summary>
public sealed record StrategyAllocation(ICivilizationStrategy Strategy, int Count);
