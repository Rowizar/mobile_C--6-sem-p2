using System.CommandLine;
using System.Globalization;
using DarkForest.Core;

namespace DarkForest.Cli;

/// <summary>
/// The <c>sweep</c> command: ramps one parameter across a range, averages survival
/// over several seeds at each point, and writes the survival fractions used to draw
/// the phase diagram (the project's headline result).
/// </summary>
internal static class SweepCommand
{
    public static Command Create()
    {
        var param = new Option<string>("--param") { Description = "Parameter to sweep (e.g. sensitivity).", DefaultValueFactory = _ => "sensitivity" };
        var from = new Option<double>("--from") { Description = "Range start (inclusive).", Required = true };
        var to = new Option<double>("--to") { Description = "Range end (inclusive).", Required = true };
        var steps = new Option<int>("--steps") { Description = "Number of points across the range.", DefaultValueFactory = _ => 20 };
        var seeds = new Option<int>("--seeds") { Description = "Seeds averaged per point (0..N-1).", DefaultValueFactory = _ => 10 };
        var stars = new Option<int>("--stars") { Description = "Number of stars in the galaxy.", DefaultValueFactory = _ => 200 };
        var ticks = new Option<int>("--ticks") { Description = "Ticks per run.", DefaultValueFactory = _ => 1000 };
        var mode = new Option<string>("--mode") { Description = "classic | optimistic", DefaultValueFactory = _ => "classic" };
        var strategies = new Option<string>("--strategies")
        {
            Description = "Starting population, e.g. hider:5,hunter:3,broadcaster:2.",
            DefaultValueFactory = _ => "hider:5,hunter:3,broadcaster:2",
        };
        var export = new Option<string?>("--export") { Description = "Write the sweep CSV to this path." };

        var command = new Command("sweep", "Sweep a parameter across seeds and export survival fractions for the phase diagram.");
        foreach (var option in new Option[] { param, from, to, steps, seeds, stars, ticks, mode, strategies, export })
            command.Add(option);

        command.SetAction(parse =>
        {
            try
            {
                var parameterName = parse.GetValue(param)!;
                var rangeStart = parse.GetValue(from);
                var rangeEnd = parse.GetValue(to);
                var stepCount = parse.GetValue(steps);
                var seedCount = parse.GetValue(seeds);
                if (stepCount < 1) throw new FormatException("--steps must be at least 1.");
                if (seedCount < 1) throw new FormatException("--seeds must be at least 1.");

                var baseConfig = new SimulationConfig
                {
                    StarCount = parse.GetValue(stars),
                    Ticks = parse.GetValue(ticks),
                    Mode = CliParsing.ParseMode(parse.GetValue(mode)!),
                    StartingStrategies = StrategyAllocationParser.Parse(parse.GetValue(strategies)!),
                };

                var strategyNames = CliParsing.StrategyNames(baseConfig);
                var rows = new List<SweepRow>();

                foreach (var value in LinSpace(rangeStart, rangeEnd, stepCount))
                {
                    var meanFractions = AverageSurvivalOverSeeds(baseConfig, parameterName, value, seedCount, strategyNames);
                    rows.Add(new SweepRow(value, meanFractions));
                    PrintProgress(parameterName, value, meanFractions, strategyNames);
                }

                var path = parse.GetValue(export);
                if (!string.IsNullOrWhiteSpace(path))
                {
                    CsvExport.WriteSweep(path, parameterName, rows, strategyNames);
                    Console.WriteLine($"Wrote sweep to {path}");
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

    // Mean survival fraction (survivors / initial) per strategy across seeds 0..seedCount-1.
    private static Dictionary<string, double> AverageSurvivalOverSeeds(
        SimulationConfig baseConfig, string parameterName, double value, int seedCount, IReadOnlyList<string> strategyNames)
    {
        var totals = strategyNames.ToDictionary(name => name, _ => 0.0);

        for (var seed = 0; seed < seedCount; seed++)
        {
            var config = CliParsing.WithParameter(baseConfig with { Seed = seed }, parameterName, value);
            var result = new SimulationEngine(config).Run();

            foreach (var name in strategyNames)
            {
                var initial = result.InitialByStrategy.GetValueOrDefault(name, 0);
                var survivors = result.SurvivorsByStrategy.GetValueOrDefault(name, 0);
                totals[name] += initial == 0 ? 0 : (double)survivors / initial;
            }
        }

        return strategyNames.ToDictionary(name => name, name => totals[name] / seedCount);
    }

    // Inclusive linear spacing; a single step yields just the start value.
    private static IEnumerable<double> LinSpace(double start, double end, int count)
    {
        if (count == 1)
        {
            yield return start;
            yield break;
        }

        for (var i = 0; i < count; i++)
            yield return start + (end - start) * i / (count - 1);
    }

    private static void PrintProgress(string parameterName, double value, IReadOnlyDictionary<string, double> fractions, IReadOnlyList<string> strategyNames)
    {
        var parts = strategyNames.Select(n => $"{n}={fractions[n].ToString("0.00", CultureInfo.InvariantCulture)}");
        Console.WriteLine($"{parameterName}={value.ToString("0.######", CultureInfo.InvariantCulture)}  {string.Join("  ", parts)}");
    }
}
