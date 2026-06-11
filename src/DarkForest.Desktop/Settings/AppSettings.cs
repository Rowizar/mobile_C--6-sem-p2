using DarkForest.Core;

namespace DarkForest.Desktop.Settings;

/// <summary>
/// User preferences persisted to JSON: theme, default playback speed and mode, and
/// optional strategy colour overrides (name → hex; empty means use built-in defaults).
/// Plain mutable POCO so System.Text.Json round-trips it without ceremony.
/// </summary>
public sealed class AppSettings
{
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>Playback speed level 1..6 (slow..fast) a new run starts at.</summary>
    public int DefaultSpeedLevel { get; set; } = 3;

    public SimulationMode DefaultMode { get; set; } = SimulationMode.Classic;

    /// <summary>Strategy name → colour hex (e.g. "#4CAF50"). Empty entries fall back to defaults.</summary>
    public Dictionary<string, string> StrategyColors { get; set; } = new();
}
