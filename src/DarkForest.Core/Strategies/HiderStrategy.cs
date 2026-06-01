namespace DarkForest.Core;

/// <summary>
/// Embodies the dark-forest hypothesis from the prey's side: never attack first,
/// and the moment a meaningful other is known to exist, go dark and stay dark —
/// trading progress for invisibility. Alone, it develops normally.
///
/// Unlike the Hunter (which reacts only to what it currently sees), the Hider
/// never forgets: once it has learned a threat is out there it keeps laying low,
/// because it cannot know the threat has gone away — it can only ever see the
/// past (thesis #1).
/// </summary>
public sealed class HiderStrategy : ICivilizationStrategy
{
    public string Name => "Hider";

    public CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context)
    {
        // Any known meaningful other — even one no longer visible — is reason to hide.
        var threatened = known.Any(context.IsThreat);

        var posture = threatened ? DevelopmentPosture.LayLow : DevelopmentPosture.Develop;

        // A Hider never strikes; it only ever chooses how visible to be.
        return CivilizationDecision.Silent(posture);
    }
}
