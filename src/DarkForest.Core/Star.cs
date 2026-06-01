namespace DarkForest.Core;

/// <summary>
/// A star at a fixed position. Stars never move: a civilization is bound to a
/// star and "expands" by colonizing other stars rather than travelling.
/// Which civilization currently occupies a star is mutable world state owned
/// by the engine, so the star itself carries only identity and location and
/// stays immutable.
/// </summary>
public sealed record Star(int Id, Position Position);
