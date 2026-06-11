namespace DarkForest.Core;

/// <summary>
/// The naive optimist (an analogue of METI): always develops at full emission and
/// never hides, regardless of what it detects. It is the control case — the
/// civilization that bets the forest is friendly.
///
/// The bet is not pacifism, though: the Broadcaster answers confirmed aggression.
/// Like the Hunter's chain of suspicion, this doctrine is commented step by step —
/// it is read aloud at the defence.
/// </summary>
public sealed class BroadcasterStrategy : ICivilizationStrategy
{
    public string Name => "Broadcaster";

    public CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context)
    {
        // --- The retaliation doctrine ---
        //
        // (1) Never strike first. Detecting someone is a suspicion, not a crime;
        //     answering suspicion with violence is the Hunter's logic, and the
        //     Broadcaster's whole identity is refusing it.
        // (2) A grievance is different. A strike we survived betrayed its origin —
        //     the trajectory points home. That the neighbour is hostile is no
        //     longer unverifiable (thesis #2 does not apply): it is a proven fact.
        // (3) Therefore: answer exactly the aggression we can prove. We strike the
        //     most recently confirmed aggressor (freshest information first, ties
        //     broken by id for determinism). The engine consumes the grievance as
        //     the counter-strike launches — one answer per offence, not a vendetta.
        var grievance = self.Grievances
            .OrderByDescending(g => g.LearnedAtTick)
            .ThenBy(g => g.Aggressor.SourceId)
            .FirstOrDefault();

        if (grievance is not null)
            return new CivilizationDecision(
                new CivilizationAction.Strike(grievance.Aggressor), DevelopmentPosture.Develop);

        // No proven aggressor — keep shining. Whether that bet survives is exactly
        // what the sensitivity sweep measures.
        return CivilizationDecision.Silent(DevelopmentPosture.Develop);
    }
}
