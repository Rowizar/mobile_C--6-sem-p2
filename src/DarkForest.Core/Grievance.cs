namespace DarkForest.Core;

/// <summary>
/// A confirmed act of aggression this civilization knows about and is entitled
/// to answer. A strike that fails to kill betrays its origin — the trajectory
/// points straight back at the aggressor's star — so unlike everything else in
/// the dark forest, this knowledge is not a suspicion but a fact.
///
/// <see cref="Aggressor"/> is the contact reconstructed from that trajectory
/// (exact position; tech level as it was at launch — still Δ-stale, the flight
/// took time). Grievances are the only licence a Broadcaster has to strike:
/// each one is consumed by the single counter-strike it justifies.
/// </summary>
public sealed record Grievance(KnownContact Aggressor, int LearnedAtTick);
