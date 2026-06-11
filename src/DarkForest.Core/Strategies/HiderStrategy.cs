namespace DarkForest.Core;

/// <summary>
/// Embodies the dark-forest hypothesis from the prey's side: never attack first,
/// and the moment a meaningful other is known to exist, go dark — trading
/// progress for invisibility. Alone, it develops normally.
///
/// Fear is not eternal, though: a threat that has not been OBSERVED for the
/// civilization's personal fear-memory span (60–100 ticks, stretched by its
/// seeded personality) is bet to be gone, and the Hider comes out of the shadow.
/// The bet rides on stale knowledge — the Hider only ever sees the past
/// (thesis #1) — so coming out can be precisely the mistake that kills it.
/// </summary>
public sealed class HiderStrategy : ICivilizationStrategy
{
    public string Name => "Hider";

    public CivilizationDecision Decide(
        CivilizationView self,
        IReadOnlyList<KnownContact> known,
        SimulationContext context)
    {
        // When did we LAST actually observe a meaningful threat? A loud neighbour
        // refreshes its contact every tick and keeps the fear alive forever; a
        // threat that died or went dark itself stops refreshing — and from that
        // moment its silence slowly argues that it is gone.
        var lastThreatObservedAt = -1;
        foreach (var contact in known)
        {
            if (context.IsThreat(contact) && contact.ObservedAtTick > lastThreatObservedAt)
                lastThreatObservedAt = contact.ObservedAtTick;
        }

        if (lastThreatObservedAt < 0)
            return CivilizationDecision.Silent(DevelopmentPosture.Develop); // alone, as far as we know

        // Personal fear memory: the cautious (personality → 1) hide up to the
        // maximum span, the bold (→ 0) only the minimum. Seeded at birth, so the
        // same world replays identically.
        var fearMemory = context.HiderFearMemoryMinTicks
            + (int)Math.Round(self.Personality * (context.HiderFearMemoryMaxTicks - context.HiderFearMemoryMinTicks));

        var ticksSinceThreatSeen = context.CurrentTick - lastThreatObservedAt;
        var posture = ticksSinceThreatSeen > fearMemory
            ? DevelopmentPosture.Develop // the forest has been quiet long enough — come out
            : DevelopmentPosture.LayLow;

        // A Hider never strikes; it only ever chooses how visible to be.
        return CivilizationDecision.Silent(posture);
    }
}
