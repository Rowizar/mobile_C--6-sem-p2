namespace DarkForest.Core;

/// <summary>
/// The dark-forest hypothesis from the predator's side. The Hunter implements the
/// chain of suspicion explicitly so that, at the defence, the reasoning can be
/// read aloud straight from the code. (This is the one place where comments
/// describe the "what" as well as the "why" — they are the argument itself.)
/// </summary>
public sealed class HunterStrategy : ICivilizationStrategy
{
    public string Name => "Hunter";

    public CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context)
    {
        // In Optimistic mode the chain of suspicion is switched off: the Hunter
        // never strikes first. Running the same galaxy in Optimistic vs Classic is
        // how we show how fragile a peaceful forest is once one actor defects.
        if (context.Mode == SimulationMode.Optimistic)
            return CivilizationDecision.Silent(DevelopmentPosture.Develop);

        // --- The chain of suspicion ---

        // (1) Detection. Do we actually see anyone right now? A contact we can no
        //     longer perceive (its light has already passed us) is not actionable, so
        //     we look only at contacts refreshed on this very tick. If we see no one,
        //     we are — as far as we can tell — alone, so we simply keep growing.
        var visibleThreats = known
            .Where(contact => contact.ObservedAtTick == context.CurrentTick && context.IsThreat(contact))
            .ToList();

        if (visibleThreats.Count == 0)
            return CivilizationDecision.Silent(DevelopmentPosture.Develop);

        // (2) Significance. The mere fact that a civilization is detectable means it
        //     is technologically capable — capable enough to threaten us.
        // (3) Unverifiability (thesis #2). We cannot read its strategy. Its silence is
        //     not evidence of peace; we have no way to know whether it intends us harm.
        // (4) Cost asymmetry (thesis #3). A pre-emptive strike is cheap. Guessing
        //     "friendly" about a neighbour that later strikes us is fatal. So the
        //     expected cost of striking is lower than the expected cost of trusting.
        // (5) Therefore: strike pre-emptively, and aim at the most technologically
        //     significant threat we can see (ties broken by id so the choice is
        //     deterministic). Because we only ever see the past (thesis #1) we cannot
        //     confirm a kill — so we keep firing while the threat is still visible
        //     rather than assume a single shot was enough.
        var target = visibleThreats
            .OrderByDescending(contact => contact.PerceivedTechLevel)
            .ThenBy(contact => contact.SourceId)
            .First();

        return new CivilizationDecision(new CivilizationAction.Strike(target), DevelopmentPosture.Develop);
    }
}
