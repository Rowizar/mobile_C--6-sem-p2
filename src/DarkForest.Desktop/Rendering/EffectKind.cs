namespace DarkForest.Desktop.Rendering;

/// <summary>Kind of a transient visual effect. These are pure GUI decoration
/// driven by engine events — the core stays analytic and knows nothing of them.</summary>
public enum EffectKind
{
    /// <summary>Expanding golden ring: a tech explosion made the civ suddenly louder.</summary>
    SignalRing,

    /// <summary>Expanding red ring: news of a destruction radiating outward.</summary>
    DeathRing,

    /// <summary>Filled fading disc at the impact point of a kill.</summary>
    Boom,

    /// <summary>Small grey ring: a strike arrived at an already-empty star.</summary>
    Puff,
}
