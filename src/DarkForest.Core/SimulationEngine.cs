namespace DarkForest.Core;

/// <summary>
/// Owns the world and advances it one tick at a time in a strictly fixed order.
/// Determinism is the engine's central contract: one seed must replay a
/// bit-for-bit identical run, so every per-tick traversal goes over the
/// id-ordered civilization list (never a dictionary/hash set) and every random
/// draw flows through the single seeded <see cref="Random"/>.
///
/// The tick order is the contract from the spec and must not be reshuffled:
///   1. grow + tech-explode developing civs (allies grow faster), record history;
///   2. advance strikes, collect arrivals;
///   2b. advance alliance proposals, deliver arrivals (revealing the proposer);
///   2c. deliver due ally notices (news of aggression, delayed by signal flight);
///   3. analytic detection with signal delay (Δ), refreshing known contacts;
///   4. poll strategies on their (stale) knowledge;
///   5. apply decisions — strikes, proposals, acceptances (conclusion roll), postures;
///   6. resolve arrived strikes against the target's *current* defence;
///   7. take a snapshot and raise TickCompleted.
/// </summary>
public sealed class SimulationEngine
{
    private readonly SimulationConfig _config;
    private readonly Random _random;
    private readonly Galaxy _galaxy;
    private readonly List<Civilization> _civilizations; // ordered by id; may grow via colonization
    private readonly List<Strike> _strikesInFlight = new();
    private readonly List<AllianceProposal> _proposalsInFlight = new();
    private readonly List<PendingAllyNotice> _pendingAllyNotices = new();
    private readonly List<SimulationSnapshot> _snapshots = new();

    private Civilization?[] _occupantByStar = null!; // index == star id; set in InitializeWorldState
    private IReadOnlyDictionary<string, int> _initialByStrategy = null!;
    private IReadOnlyList<string> _strategyNames = null!; // distinct names, sorted, for stable result columns
    private int _nextCivId;
    private int _strikesLaunched;
    private int _civilizationsDestroyed;
    private int _techExplosions;
    private int _alliancesFormed;

    /// <summary>Build a full run from a config: galaxy and starting population are seeded from it.</summary>
    public SimulationEngine(SimulationConfig config)
    {
        _config = config;
        _random = new Random(config.Seed);
        _galaxy = GalaxyGenerator.Generate(_random, config.StarCount, config.FieldWidth, config.FieldHeight);
        _civilizations = WorldBuilder.PlaceStartingCivilizations(config, _galaxy, _random).ToList();
        InitializeWorldState();
    }

    /// <summary>
    /// Build a run from an explicit galaxy, population and random source. Used by
    /// tests to inject a known world (e.g. to prove the run is independent of the
    /// order civilizations are supplied in — they are re-sorted by id here).
    /// </summary>
    public SimulationEngine(SimulationConfig config, Galaxy galaxy, IEnumerable<Civilization> civilizations, Random random)
    {
        _config = config;
        _random = random;
        _galaxy = galaxy;
        _civilizations = civilizations.OrderBy(c => c.Id).ToList();
        InitializeWorldState();
    }

    // ---- Events (classic .NET event surface; the GUI and CLI subscribe) ----
    public event EventHandler<TickCompletedEventArgs>? TickCompleted;
    public event EventHandler<SignalDetectedEventArgs>? SignalDetected;
    public event EventHandler<FirstContactEventArgs>? FirstContact;
    public event EventHandler<StrikeLaunchedEventArgs>? StrikeLaunched;
    public event EventHandler<StrikeArrivedEventArgs>? StrikeArrived;
    public event EventHandler<CivilizationDestroyedEventArgs>? CivilizationDestroyed;
    public event EventHandler<TechExplosionEventArgs>? TechExplosion;
    public event EventHandler<AllianceProposedEventArgs>? AllianceProposed;
    public event EventHandler<AllianceFormedEventArgs>? AllianceFormed;
    public event EventHandler<AllianceRefusedEventArgs>? AllianceRefused;

    public Galaxy Galaxy => _galaxy;
    public IReadOnlyList<Civilization> Civilizations => _civilizations;
    public IReadOnlyList<Strike> StrikesInFlight => _strikesInFlight;
    public IReadOnlyList<SimulationSnapshot> Snapshots => _snapshots;
    public int CurrentTick { get; private set; }
    public int TotalStrikesLaunched => _strikesLaunched;
    public int TotalCivilizationsDestroyed => _civilizationsDestroyed;
    public int TotalTechExplosions => _techExplosions;
    public int TotalAlliancesFormed => _alliancesFormed;

    /// <summary>Advance the world by one tick and return the snapshot taken at its end.</summary>
    public SimulationSnapshot Step()
    {
        GrowAndRecord();                 // phase 1
        var arrived = AdvanceStrikes();  // phase 2
        DeliverArrivedProposals();       // phase 2b
        DeliverDueAllyNotices();         // phase 2c
        DetectContacts();                // phase 3
        var decisions = PollStrategies(); // phase 4
        ApplyDecisions(decisions);       // phase 5
        ResolveArrivedStrikes(arrived);  // phase 6
        return CompleteTick();           // phase 7
    }

    /// <summary>Run until the configured tick count and return the summary result.</summary>
    public SimulationResult Run() => Run(_config.Ticks);

    /// <summary>Run until <paramref name="maxTicks"/> ticks have been processed.</summary>
    public SimulationResult Run(int maxTicks)
    {
        while (CurrentTick < maxTicks)
            Step();
        return BuildResult(CurrentTick);
    }

    // ---- Phase 1: growth, tech explosions, emission history ----
    private void GrowAndRecord()
    {
        foreach (var civ in _civilizations)
        {
            if (!civ.IsAlive)
                continue;

            if (civ.Posture == DevelopmentPosture.Develop)
            {
                // Knowledge exchange: every living ally speeds growth up. Faster
                // growth means a brighter emission too — the alliance trades
                // visibility for strength, it does not suspend thesis #3.
                civ.TechLevel += _config.GrowthRate * (1 + _config.AllianceGrowthBonus * CountLivingAllies(civ));

                // One random draw per developing civ, in id order: developing is what
                // exposes you, so only the developing pay the explosion lottery.
                if (_random.NextDouble() < _config.ExplosionProbability)
                {
                    civ.TechLevel *= _config.ExplosionFactor;
                    _techExplosions++;
                    TechExplosion?.Invoke(this, new TechExplosionEventArgs(civ, civ.TechLevel));
                }
            }

            // Record what the universe will later perceive of this civ at this tick.
            civ.RecordHistory(ComputeEmission(civ), civ.TechLevel);
        }
    }

    private int CountLivingAllies(Civilization civ)
    {
        var count = 0;
        foreach (var allyId in civ.AllyIds()) // id-ordered, deterministic
        {
            if (_civilizations[allyId].IsAlive)
                count++;
        }

        return count;
    }

    private double ComputeEmission(Civilization civ)
    {
        var baseEmission = civ.TechLevel * _config.EmissionPerTechLevel;
        return civ.Posture == DevelopmentPosture.LayLow
            ? baseEmission * _config.LayLowEmissionFactor // actively hiding cuts the signal
            : baseEmission;
    }

    // ---- Phase 2: advance strikes, split off arrivals ----
    private List<Strike> AdvanceStrikes()
    {
        var arrived = new List<Strike>();
        var stillFlying = new List<Strike>(_strikesInFlight.Count);
        foreach (var strike in _strikesInFlight)
        {
            strike.Advance();
            if (strike.HasArrived)
                arrived.Add(strike);
            else
                stillFlying.Add(strike);
        }

        _strikesInFlight.Clear();
        _strikesInFlight.AddRange(stillFlying);
        return arrived;
    }

    // ---- Phase 2b: advance alliance proposals, deliver arrivals ----
    private void DeliverArrivedProposals()
    {
        var stillFlying = new List<AllianceProposal>(_proposalsInFlight.Count);
        foreach (var proposal in _proposalsInFlight)
        {
            proposal.Advance();
            if (!proposal.HasArrived)
            {
                stillFlying.Add(proposal);
                continue;
            }

            var receiver = _civilizations[proposal.TargetCivId];
            if (!receiver.IsAlive)
                continue; // the message arrives at a dead star and dies with it

            // Delivery reveals the proposer even beyond detection range: the
            // message's direction points home and it carries the tech level as of
            // launch (Δ-stale by exactly the flight time — thesis #1 holds).
            var proposer = _civilizations[proposal.ProposerId];
            var proposerContact = new KnownContact(
                SourceId: proposal.ProposerId,
                ObservedAtTick: CurrentTick,
                SourceStateTick: proposal.LaunchedAtTick,
                PerceivedTechLevel: proposer.TechLevelAt(proposal.LaunchedAtTick),
                Position: proposal.Origin);
            receiver.RecordContact(proposerContact);
            receiver.ReceiveAllianceProposal(proposerContact);
        }

        _proposalsInFlight.Clear();
        _proposalsInFlight.AddRange(stillFlying);
    }

    // ---- Phase 2c: deliver due ally notices (news of aggression) ----
    private void DeliverDueAllyNotices()
    {
        var due = _pendingAllyNotices
            .Where(notice => notice.DeliverAtTick <= CurrentTick)
            .OrderBy(notice => notice.RecipientId)
            .ThenBy(notice => notice.AggressorId)
            .ToList();
        _pendingAllyNotices.RemoveAll(notice => notice.DeliverAtTick <= CurrentTick);

        foreach (var notice in due)
        {
            var recipient = _civilizations[notice.RecipientId];
            if (!recipient.IsAlive)
                continue;

            // The distress call names the aggressor as the victim knew it: exact
            // launch position, tech as of the strike's launch.
            var aggressor = _civilizations[notice.AggressorId];
            var aggressorContact = new KnownContact(
                SourceId: notice.AggressorId,
                ObservedAtTick: CurrentTick,
                SourceStateTick: notice.AggressorStateTick,
                PerceivedTechLevel: aggressor.TechLevelAt(notice.AggressorStateTick),
                Position: notice.AggressorPosition);
            recipient.RecordContact(aggressorContact);
            recipient.AddGrievance(new Grievance(aggressorContact, CurrentTick));
        }
    }

    // ---- Phase 3: analytic detection with signal delay ----
    private void DetectContacts()
    {
        foreach (var observer in _civilizations)
        {
            if (!observer.IsAlive)
                continue;

            foreach (var source in _civilizations)
            {
                if (source.Id == observer.Id)
                    continue;

                var observerStar = observer.Star.Id;
                var sourceStar = source.Star.Id;

                // The signal we receive now left the source Δ ticks ago.
                var delay = (int)Math.Floor(_galaxy.Distance(observerStar, sourceStar) / _config.SignalSpeed);
                var sourceStateTick = CurrentTick - delay;

                var pastEmission = source.EmissionAt(sourceStateTick);
                if (pastEmission <= 0)
                    continue; // source emitted nothing then (or did not yet exist)

                // Deterministic detection: the signal falls off as 1/distance², and higher
                // sensitivity makes detection easier. Detect when emission·sensitivity ≥ distance²
                // (the threshold form perceived ≥ 1/sensitivity, rearranged to avoid a division).
                if (pastEmission * _config.DetectionSensitivity < _galaxy.SquaredDistance(observerStar, sourceStar))
                    continue;

                var contact = new KnownContact(
                    SourceId: source.Id,
                    ObservedAtTick: CurrentTick,
                    SourceStateTick: sourceStateTick,
                    PerceivedTechLevel: source.TechLevelAt(sourceStateTick),
                    Position: source.Star.Position);

                var isFirstContact = !observer.TryGetContact(source.Id, out _);
                observer.RecordContact(contact);

                SignalDetected?.Invoke(this, new SignalDetectedEventArgs(observer, contact));
                if (isFirstContact)
                    FirstContact?.Invoke(this, new FirstContactEventArgs(observer, source));
            }
        }
    }

    // ---- Phase 4: poll strategies (pure decisions over stale knowledge) ----
    private List<(Civilization Civ, CivilizationDecision Decision)> PollStrategies()
    {
        var context = new SimulationContext(CurrentTick, _config.Mode, _config.ThreatTechThreshold)
        {
            HiderFearMemoryMinTicks = _config.HiderFearMemoryMinTicks,
            HiderFearMemoryMaxTicks = _config.HiderFearMemoryMaxTicks,
        };
        var decisions = new List<(Civilization, CivilizationDecision)>();
        foreach (var civ in _civilizations)
        {
            if (!civ.IsAlive)
                continue;

            // Colonization candidates are left empty for the core strategies (none
            // colonize). When an Expander is added this is where its empty-neighbour
            // list would be computed; the contract already carries it.
            var view = new CivilizationView(
                civ.Id, civ.Star, civ.TechLevel, civ.Posture, Array.Empty<Star>())
            {
                Personality = civ.Personality,
                Grievances = civ.Grievances(),
                AllyIds = civ.AllyIds(),
                IncomingAllianceProposals = civ.PendingAllianceProposals(),
                ProposedAllianceIds = civ.ProposedAllianceIds(),
            };

            decisions.Add((civ, civ.Strategy.Decide(view, civ.KnownContacts(), context)));
        }

        return decisions;
    }

    // ---- Phase 5: apply decisions ----
    private void ApplyDecisions(List<(Civilization Civ, CivilizationDecision Decision)> decisions)
    {
        foreach (var (civ, decision) in decisions)
        {
            civ.Posture = decision.Posture; // takes effect from next tick's growth

            switch (decision.Action)
            {
                case CivilizationAction.Strike strike:
                    LaunchStrike(civ, strike.Target);
                    // One answer settles the score: launching at an aggressor consumes
                    // every grievance against it (a no-op for Hunter-style strikes).
                    civ.RemoveGrievancesAgainst(strike.Target.SourceId);
                    break;
                case CivilizationAction.Colonize colonize:
                    Colonize(civ, colonize.Target);
                    break;
                case CivilizationAction.ProposeAlliance propose:
                    LaunchAllianceProposal(civ, propose.Target);
                    break;
                case CivilizationAction.AcceptAlliance accept:
                    ResolveAllianceAcceptance(civ, accept.ProposerId);
                    break;
                case CivilizationAction.StaySilent:
                    break;
            }
        }
    }

    private void LaunchAllianceProposal(Civilization proposer, KnownContact target)
    {
        if (target.SourceId < 0 || target.SourceId >= _civilizations.Count)
            return;

        var receiver = _civilizations[target.SourceId];
        if (receiver.Id == proposer.Id
            || proposer.IsAlliedWith(receiver.Id)
            || proposer.HasProposedAllianceTo(receiver.Id))
            return; // one attempt per pair, ever — no spam, no retries

        proposer.MarkAllianceProposed(receiver.Id);
        _proposalsInFlight.Add(new AllianceProposal(
            proposer.Id,
            receiver.Id,
            proposer.Star.Position,
            receiver.Star.Position,
            CurrentTick,
            _config.SignalSpeed));
        AllianceProposed?.Invoke(this, new AllianceProposedEventArgs(proposer, receiver));
    }

    private void ResolveAllianceAcceptance(Civilization acceptor, int proposerId)
    {
        acceptor.RemovePendingAllianceProposal(proposerId);
        if (proposerId < 0 || proposerId >= _civilizations.Count)
            return;

        var proposer = _civilizations[proposerId];
        if (!proposer.IsAlive)
            return; // courted a ghost: the proposer died while its message flew
        if (acceptor.IsAlliedWith(proposerId))
            return; // both proposed to each other the same tick — already bound

        // Willingness is not a deal. The conclusion chance scales with how CLOSE
        // the two tech levels are, as the acceptor honestly knows them: its own
        // true level against the level the proposal carried. Equals trust each
        // other; a large gap means one side has little to gain and much to fear.
        acceptor.TryGetContact(proposerId, out var contact);
        var ownTech = acceptor.TechLevel;
        var perceivedTech = contact?.PerceivedTechLevel ?? proposer.TechLevel;
        var closeness = ownTech <= 0 || perceivedTech <= 0
            ? 0
            : Math.Min(ownTech, perceivedTech) / Math.Max(ownTech, perceivedTech);

        // One draw through the single seeded Random, in civ-id order — deterministic.
        if (_random.NextDouble() < _config.AllianceBaseChance * closeness)
        {
            acceptor.AddAlly(proposerId);
            proposer.AddAlly(acceptor.Id);
            _alliancesFormed++;
            AllianceFormed?.Invoke(this, new AllianceFormedEventArgs(proposer, acceptor));
        }
        else
        {
            // Negotiations failed — and the stranger now knows everything about
            // us (its proposal proved that we are exactly where it thinks). The
            // refusal grievance licenses the strike that closes this exposure;
            // the pair is locked so neither side ever re-opens it.
            acceptor.MarkAllianceProposed(proposerId);
            if (contact is not null)
                acceptor.AddGrievance(new Grievance(contact, CurrentTick));
            AllianceRefused?.Invoke(this, new AllianceRefusedEventArgs(acceptor, proposer));
        }
    }

    private void LaunchStrike(Civilization aggressor, KnownContact target)
    {
        var targetCiv = _civilizations[target.SourceId]; // ids are contiguous: index == id
        if (targetCiv.Star.Id == aggressor.Star.Id)
            return; // never strike yourself

        var strike = new Strike(
            aggressorId: aggressor.Id,
            targetStarId: targetCiv.Star.Id,
            origin: aggressor.Star.Position,
            target: targetCiv.Star.Position, // exact position; only the tech estimate was stale
            launchedAtTick: CurrentTick,
            speed: _config.StrikeSpeed,
            power: _config.StrikePower);

        _strikesInFlight.Add(strike);
        _strikesLaunched++;
        StrikeLaunched?.Invoke(this, new StrikeLaunchedEventArgs(strike));
    }

    private void Colonize(Civilization colonizer, Star target)
    {
        if (_occupantByStar[target.Id] is { IsAlive: true })
            return; // already taken

        // Born after this tick's growth phase, so it first emits next tick — hence
        // createdAtTick = CurrentTick + 1 keeps its emission history aligned.
        var colony = new Civilization(
            id: _nextCivId++,
            star: target,
            strategy: colonizer.Strategy,
            initialTechLevel: _config.InitialTechLevel,
            createdAtTick: CurrentTick + 1,
            personality: _random.NextDouble());

        _civilizations.Add(colony);
        _occupantByStar[target.Id] = colony;
    }

    // ---- Phase 6: resolve arrivals against current defence ----
    private void ResolveArrivedStrikes(List<Strike> arrived)
    {
        foreach (var strike in arrived)
        {
            var occupant = _occupantByStar[strike.TargetStarId];
            if (occupant is not { IsAlive: true })
            {
                // The star is empty (target already gone, or was never there): a wasted strike.
                StrikeArrived?.Invoke(this, new StrikeArrivedEventArgs(strike, null, false));
                continue;
            }

            // Defence scales with the target's CURRENT tech level — a civ that grew or
            // exploded during the strike's flight may now out-defend it and survive.
            var defence = occupant.TechLevel * _config.DefensePerTechLevel;
            var destroyed = strike.Power >= defence;

            // Allies learn of the aggression either way — vengeance for the dead,
            // joint answer for the living. The news leaves the victim's star at
            // signal speed, so each ally acts only Δ ticks later (thesis #1).
            ScheduleAllyNotices(occupant, strike);

            if (destroyed)
            {
                occupant.Kill();
                _occupantByStar[strike.TargetStarId] = null;
                _civilizationsDestroyed++;
                CivilizationDestroyed?.Invoke(
                    this, new CivilizationDestroyedEventArgs(occupant, _civilizations[strike.AggressorId]));
            }
            else
            {
                // Attribution: a strike that fails to kill betrays its origin — the
                // trajectory points back at the launch star. The survivor gains an
                // exact contact (tech as of launch, still Δ-stale: the flight took
                // time) and a grievance licensing one counter-strike.
                var aggressor = _civilizations[strike.AggressorId];
                var aggressorContact = new KnownContact(
                    SourceId: strike.AggressorId,
                    ObservedAtTick: CurrentTick,
                    SourceStateTick: strike.LaunchedAtTick,
                    PerceivedTechLevel: aggressor.TechLevelAt(strike.LaunchedAtTick),
                    Position: strike.Origin);
                occupant.RecordContact(aggressorContact);
                occupant.AddGrievance(new Grievance(aggressorContact, CurrentTick));
            }

            StrikeArrived?.Invoke(this, new StrikeArrivedEventArgs(strike, occupant, destroyed));
        }
    }

    private void ScheduleAllyNotices(Civilization victim, Strike strike)
    {
        foreach (var allyId in victim.AllyIds())
        {
            if (allyId == strike.AggressorId)
                continue; // the aggressor needs no news of its own strike

            var ally = _civilizations[allyId];
            if (!ally.IsAlive)
                continue;

            var delay = (int)Math.Ceiling(
                victim.Star.Position.DistanceTo(ally.Star.Position) / _config.SignalSpeed);
            _pendingAllyNotices.Add(new PendingAllyNotice(
                DeliverAtTick: CurrentTick + Math.Max(1, delay),
                RecipientId: allyId,
                AggressorId: strike.AggressorId,
                AggressorStateTick: strike.LaunchedAtTick,
                AggressorPosition: strike.Origin));
        }
    }

    /// <summary>News of an aggression travelling from a struck ally; delivered as a
    /// grievance (plus the aggressor's contact) once the signal covers the distance.</summary>
    private readonly record struct PendingAllyNotice(
        int DeliverAtTick,
        int RecipientId,
        int AggressorId,
        int AggressorStateTick,
        Position AggressorPosition);

    // ---- Phase 7: snapshot ----
    private SimulationSnapshot CompleteTick()
    {
        var snapshot = BuildSnapshot();
        _snapshots.Add(snapshot);
        TickCompleted?.Invoke(this, new TickCompletedEventArgs(snapshot));
        CurrentTick++;
        return snapshot;
    }

    private SimulationSnapshot BuildSnapshot()
    {
        var aliveByStrategy = new Dictionary<string, int>();
        var totalAlive = 0;
        var totalContacts = 0;
        foreach (var civ in _civilizations)
        {
            if (!civ.IsAlive)
                continue;
            totalAlive++;
            totalContacts += civ.KnownContactCount;
            aliveByStrategy[civ.Strategy.Name] = aliveByStrategy.GetValueOrDefault(civ.Strategy.Name) + 1;
        }

        return new SimulationSnapshot(CurrentTick, aliveByStrategy, totalAlive, totalContacts, _strikesInFlight.Count);
    }

    private SimulationResult BuildResult(int ticksRun)
    {
        var survivors = _strategyNames.ToDictionary(name => name, _ => 0);
        foreach (var civ in _civilizations)
        {
            if (civ.IsAlive)
                survivors[civ.Strategy.Name]++;
        }

        return new SimulationResult(
            _config.Seed,
            _config.Mode,
            ticksRun,
            _initialByStrategy,
            survivors,
            _strikesLaunched,
            _civilizationsDestroyed,
            _techExplosions);
    }

    private void InitializeWorldState()
    {
        // The engine indexes both civilizations and star occupancy by id, so ids must
        // be contiguous from 0. WorldBuilder guarantees this; validate injected worlds.
        for (var i = 0; i < _civilizations.Count; i++)
        {
            if (_civilizations[i].Id != i)
                throw new ArgumentException(
                    $"Civilization ids must be contiguous and ordered from 0; expected {i} but got {_civilizations[i].Id}.");
        }

        _occupantByStar = new Civilization?[_galaxy.Count];
        foreach (var civ in _civilizations)
            _occupantByStar[civ.Star.Id] = civ;

        _nextCivId = _civilizations.Count;

        var initial = new Dictionary<string, int>();
        foreach (var civ in _civilizations)
            initial[civ.Strategy.Name] = initial.GetValueOrDefault(civ.Strategy.Name) + 1;
        _initialByStrategy = initial;
        _strategyNames = initial.Keys.OrderBy(n => n).ToList();
    }
}
