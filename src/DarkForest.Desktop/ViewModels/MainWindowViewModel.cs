using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DarkForest.Core;
using DarkForest.Desktop.Rendering;
using DarkForest.Desktop.Settings;

namespace DarkForest.Desktop.ViewModels;

/// <summary>
/// Drives the simulation for the GUI: owns a <see cref="SimulationEngine"/>, steps it
/// on a UI timer, and projects each tick into observable state — a galaxy frame to
/// draw, live counts per strategy and running totals. All mutation happens on the UI
/// thread via the dispatcher timer, so no locking is needed.
///
/// Transient visual effects (rings, flashes) live here too: they are spawned from
/// engine events and aged in ticks, so they are as deterministic as the run itself
/// and the core never learns about them.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    // Timer interval per speed level (level 1..6 → slow..fast).
    private static readonly int[] IntervalsMs = { 800, 400, 200, 100, 50, 25 };
    private const int MaxTicks = 3000;
    private const int MaxLogEntries = 200;

    // ---- Visual constants (galaxy units unless noted) ----
    private const double StrikeTrailLength = 30;
    private const double ExplosionRingMaxRadius = 200;
    private const int BoomLifetimeTicks = 8;
    private const int PuffLifetimeTicks = 6;
    private const double ClickSelectRadius = 18;
    private const int SparkMaxPoints = 600;

    // Dossier status colours (the dossier card is fixed console-dark, like the chronicle).
    private static readonly IBrush BeaconStatusBrush = new SolidColorBrush(Color.FromRgb(0xF5, 0xB9, 0x42));
    private static readonly IBrush HushStatusBrush = new SolidColorBrush(Color.FromRgb(0x8F, 0x9D, 0xBD));
    private static readonly IBrush RuinStatusBrush = new SolidColorBrush(Color.FromRgb(0xE8, 0x55, 0x4D));

    private readonly DispatcherTimer _timer;
    private readonly List<FxRecord> _fx = new();
    private readonly List<List<int>> _sparkValues = new(); // one list per Stats row
    private int _sparkStride = 1; // record every Nth tick; doubles when history overflows
    private StrategyPalette _palette = new();
    private SimulationEngine _engine = null!;
    private SimulationConfig _config = null!;
    private AppSettings _settings = new();
    private bool _suppressRestart; // guards against an extra restart while applying settings

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    private int _seed = 42;

    [ObservableProperty] private SimulationMode _mode = SimulationMode.Classic;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayPauseLabel))]
    private bool _isRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    private int _tick;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    private int _totalAlive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    private int _initialCount;

    [ObservableProperty] private int _strikesLaunched;
    [ObservableProperty] private int _strikesInFlightCount;
    [ObservableProperty] private int _destroyed;
    [ObservableProperty] private int _explosions;
    [ObservableProperty] private int _alliancesFormed;
    [ObservableProperty] private int _hidingCount;
    [ObservableProperty] private int _knownContactsCount;
    [ObservableProperty] private int _speedLevel = 3;
    [ObservableProperty] private GalaxyFrame? _currentFrame;
    [ObservableProperty] private SparkData? _sparkData;
    [ObservableProperty] private int? _selectedCivId;

    // ---- World parameters (sliders; take effect on the next restart) ----
    // Declared as double because Slider.Value is double; BuildConfig rounds the
    // integral ones. Defaults mirror SimulationConfig's defaults.
    [ObservableProperty] private double _starCount = 200;
    [ObservableProperty] private double _hiderCount = 8;
    [ObservableProperty] private double _hunterCount = 5;
    [ObservableProperty] private double _broadcasterCount = 8;
    [ObservableProperty] private double _sensitivity = 1000;
    [ObservableProperty] private double _signalSpeed = 20;
    [ObservableProperty] private double _strikeSpeed = 50;

    // ---- Dossier of the selected civilization ----
    [ObservableProperty] private bool _hasSelection;
    [ObservableProperty] private string _selectedName = "";
    [ObservableProperty] private string _selectedStatus = "";
    [ObservableProperty] private IBrush _selectedStatusBrush = Brushes.Gray;
    [ObservableProperty] private string _selectedTech = "";
    [ObservableProperty] private string _selectedAge = "";
    [ObservableProperty] private int _selectedContactsCount;
    [ObservableProperty] private string _selectedAllies = "";

    // Parameterless ctor for the XAML previewer; uses default settings.
    public MainWindowViewModel() : this(new AppSettings())
    {
    }

    public MainWindowViewModel(AppSettings settings)
    {
        _timer = new DispatcherTimer();
        _timer.Tick += (_, _) => StepOnce();

        ApplySettingsCore(settings, restart: false); // palette, default speed and mode
        StartNewRun();                               // build the initial world
    }

    /// <summary>Available simulation modes for the mode selector.</summary>
    public Array Modes { get; } = Enum.GetValues(typeof(SimulationMode));

    /// <summary>Live per-strategy survivor counts shown in the side panel and legend.</summary>
    public ObservableCollection<StrategyStat> Stats { get; } = new();

    /// <summary>Narrative events (newest first): contacts, strikes, kills, tech explosions.</summary>
    public ObservableCollection<EventEntry> EventLog { get; } = new();

    /// <summary>What the selected civilization knows about the others — stale by Δ.</summary>
    public ObservableCollection<ContactRow> SelectedContacts { get; } = new();

    public string PlayPauseLabel => IsRunning ? "⏸ Пауза" : "▶ Пуск";

    /// <summary>Header status line, reference style: tick, survivors, seed.</summary>
    public string StatusLine => $"t={Tick} · живы {TotalAlive}/{InitialCount} · сид {Seed}";

    // ---- Commands ----

    [RelayCommand]
    private void PlayPause()
    {
        if (IsRunning)
            Pause();
        else
            Play();
    }

    [RelayCommand]
    private void StepOne()
    {
        Pause();
        StepOnce();
    }

    /// <summary>Restart the run with the same parameters — same seed reproduces it exactly.</summary>
    [RelayCommand]
    private void Restart() => StartNewRun();

    /// <summary>Generate a different galaxy by advancing the seed.</summary>
    [RelayCommand]
    private void NewGalaxy()
    {
        Seed += 1;
        StartNewRun();
    }

    [RelayCommand]
    private void Faster()
    {
        if (SpeedLevel < IntervalsMs.Length)
            SpeedLevel++;
    }

    [RelayCommand]
    private void Slower()
    {
        if (SpeedLevel > 1)
            SpeedLevel--;
    }

    [RelayCommand]
    private void SetSpeed(object? level)
    {
        if (level is int value)
            SpeedLevel = Math.Clamp(value, 1, IntervalsMs.Length);
        else if (level is string text && int.TryParse(text, out var parsed))
            SpeedLevel = Math.Clamp(parsed, 1, IntervalsMs.Length);
    }

    // ---- Generated change hooks ----

    partial void OnSpeedLevelChanged(int value) =>
        _timer.Interval = TimeSpan.FromMilliseconds(IntervalsMs[value - 1]);

    partial void OnModeChanged(SimulationMode value)
    {
        if (!_suppressRestart)
            StartNewRun();
    }

    partial void OnSelectedCivIdChanged(int? value)
    {
        // Rebuild the frame and the dossier so the selection ring, knowledge web
        // and card (dis)appear immediately even while paused.
        if (_engine is not null)
        {
            RefreshDossier();
            CurrentFrame = BuildFrame();
        }
    }

    // ---- Selection ----

    /// <summary>Select the civilization nearest to a clicked galaxy point, or clear
    /// the selection when the click lands in the void. Dead civs stay selectable —
    /// their ruins keep their story.</summary>
    public void SelectCivAt(double galaxyX, double galaxyY)
    {
        Civilization? best = null;
        var bestDistance = ClickSelectRadius;
        foreach (var civ in _engine.Civilizations)
        {
            var dx = civ.Star.Position.X - galaxyX;
            var dy = civ.Star.Position.Y - galaxyY;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = civ;
            }
        }

        SelectedCivId = best?.Id;
    }

    // ---- Settings ----

    /// <summary>The settings currently in effect (the dialog edits a copy of this).</summary>
    public AppSettings Settings => _settings;

    /// <summary>Apply settings chosen in the dialog: palette, default speed and mode, then restart.</summary>
    public void ApplySettings(AppSettings settings) => ApplySettingsCore(settings, restart: true);

    private void ApplySettingsCore(AppSettings settings, bool restart)
    {
        _suppressRestart = true; // setting Mode below must not restart on its own
        _settings = settings;
        _palette = new StrategyPalette(ParseColors(settings.StrategyColors));
        SpeedLevel = Math.Clamp(settings.DefaultSpeedLevel, 1, IntervalsMs.Length);
        // Apply the interval explicitly: if SpeedLevel did not change above, the
        // OnSpeedLevelChanged hook never fires and the timer would keep its default
        // zero interval — i.e. run at uncontrolled maximum speed.
        _timer.Interval = TimeSpan.FromMilliseconds(IntervalsMs[SpeedLevel - 1]);
        Mode = settings.DefaultMode;
        _suppressRestart = false;

        if (restart)
            StartNewRun();
    }

    private static IReadOnlyDictionary<string, Color> ParseColors(IReadOnlyDictionary<string, string> hex)
    {
        var colors = new Dictionary<string, Color>();
        foreach (var (name, value) in hex)
            if (Color.TryParse(value, out var color))
                colors[name] = color;
        return colors;
    }

    // ---- Engine driving ----

    private void Play()
    {
        // A finished run has nothing left to step; pressing Play would silently do
        // nothing. Replaying the same seed is the least surprising interpretation.
        if (_engine.CurrentTick >= MaxTicks)
            StartNewRun();

        _timer.Start();
        IsRunning = true;
    }

    private void Pause()
    {
        _timer.Stop();
        IsRunning = false;
    }

    private void StartNewRun()
    {
        Pause();

        // The engine refuses an empty starting population; if every strategy
        // slider was dragged to zero, nudge one back in (visible on the slider).
        if ((int)Math.Round(HiderCount) + (int)Math.Round(HunterCount) + (int)Math.Round(BroadcasterCount) == 0)
            HiderCount = 1;

        _config = BuildConfig();
        _engine = new SimulationEngine(_config);
        SubscribeToEvents(_engine);
        _fx.Clear();
        SelectedCivId = null;

        Stats.Clear();
        foreach (var name in _engine.Civilizations.Select(c => c.Strategy.Name).Distinct().OrderBy(n => n))
            Stats.Add(new StrategyStat(name, _palette.ColorFor(name)));

        InitialCount = _engine.Civilizations.Count;

        _sparkValues.Clear();
        foreach (var _ in Stats)
            _sparkValues.Add(new List<int>());
        _sparkStride = 1;
        SparkData = null;

        EventLog.Clear();
        Refresh(snapshot: null);
    }

    // The new engine is the only thing that keeps these handlers alive; the previous
    // engine is no longer referenced or stepped, so it (and its handlers) are collectable.
    private void SubscribeToEvents(SimulationEngine engine)
    {
        engine.FirstContact += (_, e) =>
            Log(EventKind.Contact, $"первый контакт: {Label(e.Observer)} ← {Label(e.Source)}");

        engine.StrikeLaunched += (_, e) =>
            Log(EventKind.Strike, $"{LabelById(e.Strike.AggressorId)} → удар по {LabelAtStar(e.Strike.TargetStarId)}");

        engine.StrikeArrived += (_, e) =>
        {
            if (e.Target is null)
            {
                // The star was already empty — the strike wasted itself on a ghost.
                _fx.Add(new FxRecord(FxKind.Wasted, e.Strike.Target.X, e.Strike.Target.Y, _engine.CurrentTick));
                Log(EventKind.Info, $"удар {LabelById(e.Strike.AggressorId)} пришёл в пустоту");
            }
            else if (!e.Destroyed)
            {
                // Grew or exploded past the strike's power during its flight (thesis #3).
                Log(EventKind.Info, $"{Label(e.Target)} переросла удар и выжила");
            }
        };

        engine.CivilizationDestroyed += (_, e) =>
        {
            _fx.Add(new FxRecord(FxKind.Death, e.Victim.Star.Position.X, e.Victim.Star.Position.Y, _engine.CurrentTick));
            Log(EventKind.Kill, $"уничтожена {Label(e.Victim)}" + (e.Aggressor is null ? "" : $" ← {Label(e.Aggressor)}"));
        };

        engine.TechExplosion += (_, e) =>
        {
            _fx.Add(new FxRecord(FxKind.Explosion, e.Civilization.Star.Position.X, e.Civilization.Star.Position.Y, _engine.CurrentTick));
            Log(EventKind.Explosion, $"техвзрыв: {Label(e.Civilization)} → уровень {e.NewTechLevel:F0}");
        };

        engine.AllianceProposed += (_, e) =>
            Log(EventKind.Info, $"{Label(e.Proposer)} шлёт предложение союза → {Label(e.Target)}");

        engine.AllianceFormed += (_, e) =>
            Log(EventKind.Alliance, $"союз заключён: {Label(e.First)} ⇄ {Label(e.Second)}");

        engine.AllianceRefused += (_, e) =>
            Log(EventKind.Strike, $"{Label(e.Refuser)} отвергла союз с {Label(e.Proposer)} — ответ неизбежен");
    }

    private void Log(EventKind kind, string message)
    {
        EventLog.Insert(0, new EventEntry(_engine.CurrentTick, message, kind));
        while (EventLog.Count > MaxLogEntries)
            EventLog.RemoveAt(EventLog.Count - 1);
    }

    private static string Label(Civilization civ) => $"{civ.Strategy.Name}#{civ.Id}";

    private string LabelById(int civId) => Label(_engine.Civilizations[civId]);

    private string LabelAtStar(int starId)
    {
        foreach (var civ in _engine.Civilizations)
            if (civ.IsAlive && civ.Star.Id == starId)
                return Label(civ);
        return $"звезде #{starId}";
    }

    private void StepOnce()
    {
        if (_engine.CurrentTick >= MaxTicks)
        {
            Pause();
            return;
        }

        var snapshot = _engine.Step();
        Refresh(snapshot);

        if (_engine.CurrentTick >= MaxTicks)
            Pause();
    }

    private void Refresh(SimulationSnapshot? snapshot)
    {
        Tick = _engine.CurrentTick;
        StrikesLaunched = _engine.TotalStrikesLaunched;
        StrikesInFlightCount = _engine.StrikesInFlight.Count;
        Destroyed = _engine.TotalCivilizationsDestroyed;
        Explosions = _engine.TotalTechExplosions;
        AlliancesFormed = _engine.TotalAlliancesFormed;
        KnownContactsCount = snapshot?.TotalContacts
            ?? _engine.Civilizations.Where(c => c.IsAlive).Sum(c => c.KnownContactCount);
        HidingCount = _engine.Civilizations.Count(
            c => c.IsAlive && c.Posture == DevelopmentPosture.LayLow);

        var total = 0;
        foreach (var stat in Stats)
        {
            stat.Alive = snapshot is null
                ? _engine.Civilizations.Count(c => c.IsAlive && c.Strategy.Name == stat.Name)
                : snapshot.AliveByStrategy.GetValueOrDefault(stat.Name, 0);
            total += stat.Alive;
        }

        TotalAlive = snapshot?.TotalAlive ?? total;
        RecordSparkPoint();
        RefreshDossier();
        CurrentFrame = BuildFrame();
    }

    /// <summary>Project the selected civilization into the dossier card. The contact
    /// list shows the PERCEIVED tech level and how stale it is (Δ in ticks) — the
    /// observable embodiment of "you only ever see the other in the past".</summary>
    private void RefreshDossier()
    {
        if (SelectedCivId is not { } id || id < 0 || id >= _engine.Civilizations.Count)
        {
            HasSelection = false;
            SelectedContacts.Clear();
            return;
        }

        var civ = _engine.Civilizations[id];
        SelectedName = Label(civ);
        SelectedTech = civ.TechLevel.ToString("F1");
        SelectedAge = $"{Math.Max(0, Tick - civ.CreatedAtTick)} тиков";
        SelectedContactsCount = civ.KnownContactCount;
        SelectedAllies = civ.AllyIds().Count == 0
            ? "—"
            : string.Join(", ", civ.AllyIds().Select(allyId => Label(_engine.Civilizations[allyId])));

        if (!civ.IsAlive)
        {
            SelectedStatus = "уничтожена";
            SelectedStatusBrush = RuinStatusBrush;
        }
        else if (civ.Posture == DevelopmentPosture.LayLow)
        {
            SelectedStatus = "затаилась";
            SelectedStatusBrush = HushStatusBrush;
        }
        else
        {
            SelectedStatus = "развивается";
            SelectedStatusBrush = BeaconStatusBrush;
        }

        SelectedContacts.Clear();
        foreach (var contact in civ.KnownContacts())
        {
            var text = $"№{contact.SourceId} · видит ур. {contact.PerceivedTechLevel:F1} · Δ={contact.Delay} (t={contact.SourceStateTick})";
            SelectedContacts.Add(new ContactRow(text, contact.PerceivedTechLevel >= _config.ThreatTechThreshold));
        }

        HasSelection = true;
    }

    /// <summary>Append one sparkline sample per strategy. When the history outgrows
    /// the point budget it is halved and the sampling stride doubled (reference
    /// approach) — memory stays bounded over arbitrarily long runs.</summary>
    private void RecordSparkPoint()
    {
        if (Tick % _sparkStride != 0)
            return;

        for (var i = 0; i < Stats.Count; i++)
            _sparkValues[i].Add(Stats[i].Alive);

        if (_sparkValues.Count > 0 && _sparkValues[0].Count > SparkMaxPoints)
        {
            foreach (var values in _sparkValues)
            {
                var kept = new List<int>((values.Count + 1) / 2);
                for (var i = 0; i < values.Count; i += 2)
                    kept.Add(values[i]);
                values.Clear();
                values.AddRange(kept);
            }

            _sparkStride *= 2;
        }

        SparkData = new SparkData(
            InitialCount,
            Stats.Select((stat, i) => new SparkSeries(stat.Color, _sparkValues[i])).ToList());
    }

    private SimulationConfig BuildConfig() => new()
    {
        Seed = Seed,
        StarCount = (int)Math.Round(StarCount),
        Ticks = MaxTicks,
        Mode = Mode,
        DetectionSensitivity = Sensitivity,
        SignalSpeed = SignalSpeed,
        StrikeSpeed = StrikeSpeed,
        StartingStrategies = new[]
        {
            new StrategyAllocation(StrategyCatalog.Create("hider"), (int)Math.Round(HiderCount)),
            new StrategyAllocation(StrategyCatalog.Create("hunter"), (int)Math.Round(HunterCount)),
            new StrategyAllocation(StrategyCatalog.Create("broadcaster"), (int)Math.Round(BroadcasterCount)),
        },
    };

    // ---- Frame assembly ----

    private GalaxyFrame BuildFrame()
    {
        var galaxy = _engine.Galaxy;

        // Which civilization sits on each star: the living occupy theirs, the dead
        // leave a ruin we keep drawing (first death wins if a star ever turned over).
        var occupant = new Civilization?[galaxy.Count];
        var ruin = new Civilization?[galaxy.Count];
        foreach (var civ in _engine.Civilizations)
        {
            if (civ.IsAlive)
                occupant[civ.Star.Id] = civ;
            else
                ruin[civ.Star.Id] ??= civ;
        }

        var emptyStars = new List<StarDot>();
        var civs = new List<CivDot>();
        foreach (var star in galaxy.Stars)
        {
            if (occupant[star.Id] is { } civ)
            {
                civs.Add(new CivDot(
                    star.Position.X,
                    star.Position.Y,
                    RadiusFor(civ.TechLevel),
                    _palette.ColorFor(civ.Strategy.Name),
                    civ.Posture == DevelopmentPosture.LayLow ? CivDotState.Hiding : CivDotState.Glowing));
            }
            else if (ruin[star.Id] is { } dead)
            {
                civs.Add(new CivDot(
                    star.Position.X,
                    star.Position.Y,
                    RadiusFor(dead.TechLevel),
                    _palette.ColorFor(dead.Strategy.Name),
                    CivDotState.Dead));
            }
            else
            {
                // Faint backdrop star; size/alpha vary deterministically by id so the
                // field looks organic but identical for the same seed.
                emptyStars.Add(new StarDot(
                    star.Position.X,
                    star.Position.Y,
                    0.8 + star.Id % 3 * 0.3,
                    0.10 + star.Id % 5 * 0.04));
            }
        }

        var strikes = new List<StrikeSegment>(_engine.StrikesInFlight.Count);
        foreach (var strike in _engine.StrikesInFlight)
            strikes.Add(BuildTracer(strike));

        var (knowledgeLines, selection) = BuildSelectionOverlay();

        return new GalaxyFrame(
            galaxy.Width, galaxy.Height, emptyStars, civs, strikes, BuildEffects(),
            BuildAllianceLinks(), knowledgeLines, selection);
    }

    /// <summary>One golden thread per living allied pair (id-ordered, so each pair once).</summary>
    private List<AllianceLink> BuildAllianceLinks()
    {
        var links = new List<AllianceLink>();
        foreach (var civ in _engine.Civilizations)
        {
            if (!civ.IsAlive)
                continue;

            foreach (var allyId in civ.AllyIds())
            {
                if (allyId <= civ.Id)
                    continue; // count each pair once
                var ally = _engine.Civilizations[allyId];
                if (!ally.IsAlive)
                    continue;

                links.Add(new AllianceLink(
                    civ.Star.Position.X, civ.Star.Position.Y,
                    ally.Star.Position.X, ally.Star.Position.Y));
            }
        }

        return links;
    }

    /// <summary>Dot radius grows with tech level (log-compressed): growth IS visibility.</summary>
    private static double RadiusFor(double techLevel) =>
        Math.Min(9, 2.4 + 2.0 * Math.Log2(1 + Math.Max(0, techLevel)));

    /// <summary>A strike is drawn as a short tracer ending in its current front,
    /// not the whole flown path — long lines would smother the field.</summary>
    private static StrikeSegment BuildTracer(Strike strike)
    {
        var head = strike.CurrentPosition;
        var dx = head.X - strike.Origin.X;
        var dy = head.Y - strike.Origin.Y;
        var travelled = Math.Sqrt(dx * dx + dy * dy);

        if (travelled <= StrikeTrailLength || travelled == 0)
            return new StrikeSegment(strike.Origin.X, strike.Origin.Y, head.X, head.Y);

        var fraction = (travelled - StrikeTrailLength) / travelled;
        return new StrikeSegment(
            strike.Origin.X + dx * fraction,
            strike.Origin.Y + dy * fraction,
            head.X,
            head.Y);
    }

    private List<EffectShape> BuildEffects()
    {
        var galaxy = _engine.Galaxy;
        var diagonal = Math.Sqrt(galaxy.Width * galaxy.Width + galaxy.Height * galaxy.Height);

        _fx.RemoveAll(fx => IsExpired(fx, diagonal));

        var shapes = new List<EffectShape>(_fx.Count);
        foreach (var fx in _fx)
        {
            var age = Math.Max(0, Tick - fx.StartTick);
            switch (fx.Kind)
            {
                case FxKind.Explosion:
                {
                    // The louder signal radiates outward at signal speed — a golden front.
                    var radius = Math.Max(3, age * _config.SignalSpeed);
                    shapes.Add(new EffectShape(
                        fx.X, fx.Y, radius, 0.55 * (1 - radius / ExplosionRingMaxRadius), EffectKind.SignalRing));
                    break;
                }
                case FxKind.Death:
                {
                    // News of the destruction crosses the whole field at signal speed.
                    var radius = Math.Max(3, age * _config.SignalSpeed);
                    shapes.Add(new EffectShape(
                        fx.X, fx.Y, radius, 0.5 * (1 - radius / diagonal), EffectKind.DeathRing));

                    if (age <= BoomLifetimeTicks)
                    {
                        var progress = age / (double)BoomLifetimeTicks;
                        shapes.Add(new EffectShape(
                            fx.X, fx.Y, 3 + progress * 16, 0.5 * (1 - progress), EffectKind.Boom));
                    }

                    break;
                }
                case FxKind.Wasted:
                {
                    var progress = age / (double)PuffLifetimeTicks;
                    shapes.Add(new EffectShape(
                        fx.X, fx.Y, 2 + progress * 9, 0.45 * (1 - progress), EffectKind.Puff));
                    break;
                }
            }
        }

        return shapes;
    }

    private bool IsExpired(FxRecord fx, double diagonal)
    {
        var age = Tick - fx.StartTick;
        return fx.Kind switch
        {
            FxKind.Explosion => age * _config.SignalSpeed >= ExplosionRingMaxRadius,
            FxKind.Death => age * _config.SignalSpeed >= diagonal,
            _ => age > PuffLifetimeTicks,
        };
    }

    private (IReadOnlyList<KnowledgeLine> Lines, SelectionMarker? Marker) BuildSelectionOverlay()
    {
        if (SelectedCivId is not { } id || id < 0 || id >= _engine.Civilizations.Count)
            return (Array.Empty<KnowledgeLine>(), null);

        var civ = _engine.Civilizations[id];
        var origin = civ.Star.Position;

        var lines = new List<KnowledgeLine>();
        foreach (var contact in civ.KnownContacts())
        {
            lines.Add(new KnowledgeLine(
                origin.X, origin.Y,
                contact.Position.X, contact.Position.Y,
                contact.PerceivedTechLevel >= _config.ThreatTechThreshold));
        }

        return (lines, new SelectionMarker(origin.X, origin.Y, Label(civ)));
    }

    // ---- Transient effect bookkeeping ----

    private enum FxKind
    {
        Explosion,
        Death,
        Wasted,
    }

    private readonly record struct FxRecord(FxKind Kind, double X, double Y, int StartTick);
}
