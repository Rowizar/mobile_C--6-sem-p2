namespace DarkForest.Core;

/// <summary>
/// The naive optimist (an analogue of METI): always develops at full emission,
/// never hides, and bets the forest is friendly — it courts every stranger it
/// detects with an alliance proposal. The bet is not pacifism, though: confirmed
/// aggression gets answered. Like the Hunter's chain of suspicion, this doctrine
/// is commented step by step — it is read aloud at the defence.
/// </summary>
public sealed class BroadcasterStrategy : ICivilizationStrategy
{
    public string Name => "Broadcaster";

    public CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context)
    {
        // --- The optimist's doctrine, in priority order ---

        // (1) Answer proven aggression first. A strike we (or an ally) survived,
        //     or a refusal that followed our own proposal, is not a suspicion —
        //     attribution made it a fact, so answering it does not enter the
        //     chain of suspicion, it closes one. Freshest grievance first, ties
        //     by id; the engine consumes it as the counter-strike launches —
        //     one answer per offence, not a vendetta.
        //
        //     One exception: an ALLY is never answered. Alliance graphs overlap,
        //     so news can blame our ally for striking its own enemy who happens
        //     to be our other ally; firing back would dissolve the very pact
        //     that makes us strong. Loyalty outranks the licence to answer.
        var grievance = self.Grievances
            .Where(g => !self.AllyIds.Contains(g.Aggressor.SourceId))
            .OrderByDescending(g => g.LearnedAtTick)
            .ThenBy(g => g.Aggressor.SourceId)
            .FirstOrDefault();

        if (grievance is not null)
            return new CivilizationDecision(
                new CivilizationAction.Strike(grievance.Aggressor), DevelopmentPosture.Develop);

        // (2) Say yes to whoever asks. An incoming proposal is the one message
        //     this strategy hoped the universe would send; it agrees to the first
        //     proposer by id (deterministic). Whether the deal actually closes is
        //     the engine's conclusion roll — willingness is not a guarantee.
        var incoming = self.IncomingAllianceProposals.FirstOrDefault();
        if (incoming is not null)
            return new CivilizationDecision(
                new CivilizationAction.AcceptAlliance(incoming.SourceId), DevelopmentPosture.Develop);

        // (3) Court the strangers. Every detected civilization is a potential
        //     friend — the Broadcaster cannot read strategies (thesis #2), so it
        //     extends its hand blindly, nearest first (ties by id). One attempt
        //     per pair: a proposal maximally exposes us, and repeating a failed
        //     one would only repeat the exposure.
        var candidate = known
            .Where(contact => contact.SourceId != self.Id
                && !self.AllyIds.Contains(contact.SourceId)
                && !self.ProposedAllianceIds.Contains(contact.SourceId))
            .OrderBy(contact => self.Position.DistanceTo(contact.Position))
            .ThenBy(contact => contact.SourceId)
            .FirstOrDefault();

        if (candidate is not null)
            return new CivilizationDecision(
                new CivilizationAction.ProposeAlliance(candidate), DevelopmentPosture.Develop);

        // (4) Nobody to answer, court or befriend — keep shining. Whether that
        //     bet survives is exactly what the sensitivity sweep measures.
        return CivilizationDecision.Silent(DevelopmentPosture.Develop);
    }
}
