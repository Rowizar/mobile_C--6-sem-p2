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
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    // Timer interval per speed level (level 1..6 → slow..fast).
    private static readonly int[] IntervalsMs = { 800, 400, 200, 100, 50, 25 };
    private const int StartingStars = 200;
    private const int MaxTicks = 3000;
    private const int MaxLogEntries = 200;

    private readonly DispatcherTimer _timer;
    private StrategyPalette _palette = new();
    private SimulationEngine _engine = null!;
    private AppSettings _settings = new();
    private bool _suppressRestart; // guards against an extra restart while applying settings

    [ObservableProperty] private int _seed = 42;
    [ObservableProperty] private SimulationMode _mode = SimulationMode.Classic;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayPauseLabel))]
    private bool _isRunning;

    [ObservableProperty] private int _tick;
    [ObservableProperty] private int _totalAlive;
    [ObservableProperty] private int _strikesLaunched;
    [ObservableProperty] private int _destroyed;
    [ObservableProperty] private int _explosions;
    [ObservableProperty] private int _speedLevel = 3;
    [ObservableProperty] private GalaxyFrame? _currentFrame;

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

    /// <summary>Narrative events (newest first): first contacts, kills, tech explosions.</summary>
    public ObservableCollection<string> EventLog { get; } = new();

    public string PlayPauseLabel => IsRunning ? "Pause (Space)" : "Play (Space)";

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

    // ---- Generated change hooks ----

    partial void OnSpeedLevelChanged(int value) =>
        _timer.Interval = TimeSpan.FromMilliseconds(IntervalsMs[value - 1]);

    partial void OnModeChanged(SimulationMode value)
    {
        if (!_suppressRestart)
            StartNewRun();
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
        _engine = new SimulationEngine(BuildConfig());
        SubscribeToEvents(_engine);

        Stats.Clear();
        foreach (var name in _engine.Civilizations.Select(c => c.Strategy.Name).Distinct().OrderBy(n => n))
            Stats.Add(new StrategyStat(name, _palette.ColorFor(name)));

        EventLog.Clear();
        Refresh(snapshot: null);
    }

    // The new engine is the only thing that keeps these handlers alive; the previous
    // engine is no longer referenced or stepped, so it (and its handlers) are collectable.
    private void SubscribeToEvents(SimulationEngine engine)
    {
        engine.FirstContact += (_, e) => Log($"первый контакт: {Label(e.Observer)} ← {Label(e.Source)}");
        engine.CivilizationDestroyed += (_, e) =>
            Log($"уничтожен {Label(e.Victim)}" + (e.Aggressor is null ? "" : $" ← {Label(e.Aggressor)}"));
        engine.TechExplosion += (_, e) => Log($"тех. взрыв: {Label(e.Civilization)} → {e.NewTechLevel:F0}");
    }

    private void Log(string message)
    {
        EventLog.Insert(0, $"[{_engine.CurrentTick,4}] {message}");
        while (EventLog.Count > MaxLogEntries)
            EventLog.RemoveAt(EventLog.Count - 1);
    }

    private static string Label(Civilization civ) => $"{civ.Strategy.Name}#{civ.Id}";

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
        Destroyed = _engine.TotalCivilizationsDestroyed;
        Explosions = _engine.TotalTechExplosions;

        var total = 0;
        foreach (var stat in Stats)
        {
            stat.Alive = snapshot is null
                ? _engine.Civilizations.Count(c => c.IsAlive && c.Strategy.Name == stat.Name)
                : snapshot.AliveByStrategy.GetValueOrDefault(stat.Name, 0);
            total += stat.Alive;
        }

        TotalAlive = snapshot?.TotalAlive ?? total;
        CurrentFrame = BuildFrame();
    }

    private SimulationConfig BuildConfig() => new()
    {
        Seed = Seed,
        StarCount = StartingStars,
        Ticks = MaxTicks,
        Mode = Mode,
        StartingStrategies = new[]
        {
            new StrategyAllocation(StrategyCatalog.Create("hider"), 8),
            new StrategyAllocation(StrategyCatalog.Create("hunter"), 5),
            new StrategyAllocation(StrategyCatalog.Create("broadcaster"), 8),
        },
    };

    private GalaxyFrame BuildFrame()
    {
        var galaxy = _engine.Galaxy;

        // Which living civilization sits on each star (empty stars stay null).
        var occupant = new Civilization?[galaxy.Count];
        foreach (var civ in _engine.Civilizations)
            if (civ.IsAlive)
                occupant[civ.Star.Id] = civ;

        var dots = new List<StarDot>(galaxy.Count);
        foreach (var star in galaxy.Stars)
        {
            var civ = occupant[star.Id];
            if (civ is null)
            {
                dots.Add(new StarDot(star.Position.X, star.Position.Y, 1.5, StrategyPalette.Empty));
                continue;
            }

            // Laying low = dimmer and smaller, i.e. visibly "in the shadows".
            var layingLow = civ.Posture == DevelopmentPosture.LayLow;
            var color = _palette.ColorFor(civ.Strategy.Name);
            dots.Add(new StarDot(
                star.Position.X,
                star.Position.Y,
                layingLow ? 2.5 : 4.0,
                layingLow ? Dim(color) : color));
        }

        var strikes = _engine.StrikesInFlight
            .Select(s => new StrikeSegment(s.Origin.X, s.Origin.Y, s.CurrentPosition.X, s.CurrentPosition.Y))
            .ToList();

        return new GalaxyFrame(galaxy.Width, galaxy.Height, dots, strikes);
    }

    private static Color Dim(Color color) => Color.FromArgb(0x66, color.R, color.G, color.B);
}
