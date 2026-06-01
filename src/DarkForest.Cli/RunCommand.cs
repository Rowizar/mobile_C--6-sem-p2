using System.CommandLine;
using DarkForest.Core;

namespace DarkForest.Cli;

/// <summary>The <c>run</c> command: one simulation, printed outcome, optional CSV time series.</summary>
internal static class RunCommand
{
    public static Command Create()
    {
        var seed = new Option<int>("--seed") { Description = "Random seed; one seed reproduces the run exactly.", DefaultValueFactory = _ => 42 };
        var stars = new Option<int>("--stars") { Description = "Number of stars in the galaxy.", DefaultValueFactory = _ => 200 };
        var ticks = new Option<int>("--ticks") { Description = "Number of ticks to simulate.", DefaultValueFactory = _ => 1000 };
        var mode = new Option<string>("--mode") { Description = "classic | optimistic", DefaultValueFactory = _ => "classic" };
        var strategies = new Option<string>("--strategies")
        {
            Description = "Starting population, e.g. hider:5,hunter:3,broadcaster:2.",
            DefaultValueFactory = _ => "hider:5,hunter:3,broadcaster:2",
        };
        var sensitivity = new Option<double?>("--sensitivity") { Description = "Override detection sensitivity (higher = easier to detect)." };
        var export = new Option<string?>("--export") { Description = "Write the per-tick CSV time series to this path." };

        var command = new Command("run", "Run a single simulation and print the outcome.");
        foreach (var option in new Option[] { seed, stars, ticks, mode, strategies, sensitivity, export })
            command.Add(option);

        command.SetAction(parse =>
        {
            try
            {
                var config = new SimulationConfig
                {
                    Seed = parse.GetValue(seed),
                    StarCount = parse.GetValue(stars),
                    Ticks = parse.GetValue(ticks),
                    Mode = CliParsing.ParseMode(parse.GetValue(mode)!),
                    StartingStrategies = StrategyAllocationParser.Parse(parse.GetValue(strategies)!),
                };

                var sensitivityOverride = parse.GetValue(sensitivity);
                if (sensitivityOverride.HasValue)
                    config = config with { DetectionSensitivity = sensitivityOverride.Value };

                var engine = new SimulationEngine(config);
                var result = engine.Run();

                PrintSummary(result);

                var path = parse.GetValue(export);
                if (!string.IsNullOrWhiteSpace(path))
                {
                    CsvExport.WriteSnapshotSeries(path, engine.Snapshots, CliParsing.StrategyNames(config));
                    Console.WriteLine($"Wrote time series to {path}");
                }

                return 0;
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                return 1;
            }
        });

        return command;
    }

    private static void PrintSummary(SimulationResult result)
    {
        Console.WriteLine($"Dark Forest — seed {result.Seed}, mode {result.Mode}, {result.TicksRun} ticks");
        Console.WriteLine();
        Console.WriteLine($"{"Strategy",-14}{"start",8}{"survivors",12}");
        foreach (var name in result.InitialByStrategy.Keys.OrderBy(n => n))
        {
            var start = result.InitialByStrategy[name];
            var survivors = result.SurvivorsByStrategy.GetValueOrDefault(name, 0);
            Console.WriteLine($"{name,-14}{start,8}{survivors,12}");
        }

        Console.WriteLine();
        Console.WriteLine($"Strikes launched      : {result.TotalStrikesLaunched}");
        Console.WriteLine($"Civilizations destroyed: {result.TotalCivilizationsDestroyed}");
        Console.WriteLine($"Tech explosions       : {result.TotalTechExplosions}");
    }
}
