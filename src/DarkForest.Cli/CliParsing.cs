using DarkForest.Core;

namespace DarkForest.Cli;

/// <summary>Small parsing helpers shared by the CLI commands.</summary>
internal static class CliParsing
{
    public static SimulationMode ParseMode(string mode) => mode.Trim().ToLowerInvariant() switch
    {
        "classic" => SimulationMode.Classic,
        "optimistic" => SimulationMode.Optimistic,
        _ => throw new FormatException($"Unknown mode '{mode}'. Use 'classic' or 'optimistic'."),
    };

    /// <summary>
    /// Returns a copy of <paramref name="config"/> with the named sweep parameter set to
    /// <paramref name="value"/>. Sensitivity is the headline knob (it darkens the forest);
    /// a few other physics knobs are exposed for experimentation.
    /// </summary>
    public static SimulationConfig WithParameter(SimulationConfig config, string parameter, double value) =>
        parameter.Trim().ToLowerInvariant() switch
        {
            "sensitivity" => config with { DetectionSensitivity = value },
            "strikepower" => config with { StrikePower = value },
            "growthrate" => config with { GrowthRate = value },
            "signalspeed" => config with { SignalSpeed = value },
            "strikespeed" => config with { StrikeSpeed = value },
            "explosionprobability" => config with { ExplosionProbability = value },
            _ => throw new FormatException(
                $"Unknown sweep parameter '{parameter}'. Known: sensitivity, strikepower, growthrate, signalspeed, strikespeed, explosionprobability."),
        };

    /// <summary>Distinct strategy names of a config's starting population, in stable order.</summary>
    public static IReadOnlyList<string> StrategyNames(SimulationConfig config) =>
        config.StartingStrategies.Select(a => a.Strategy.Name).Distinct().OrderBy(n => n).ToList();
}
