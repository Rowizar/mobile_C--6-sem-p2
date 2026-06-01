using System.Globalization;
using System.Text;
using DarkForest.Core;

namespace DarkForest.Cli;

/// <summary>
/// Writes CSV for the notebook and for inspection. All numbers are formatted with
/// the invariant culture so the decimal separator is always '.', regardless of the
/// machine's locale — otherwise a ru-RU machine would emit commas and break pandas.
/// </summary>
internal static class CsvExport
{
    /// <summary>Per-tick time series of a single run: alive counts per strategy plus totals.</summary>
    public static void WriteSnapshotSeries(string path, IReadOnlyList<SimulationSnapshot> snapshots, IReadOnlyList<string> strategyNames)
    {
        var sb = new StringBuilder();
        sb.Append("tick");
        foreach (var name in strategyNames)
            sb.Append(',').Append(name);
        sb.AppendLine(",total_alive,total_contacts,strikes_in_flight");

        foreach (var snapshot in snapshots)
        {
            sb.Append(snapshot.Tick);
            foreach (var name in strategyNames)
                sb.Append(',').Append(snapshot.AliveByStrategy.GetValueOrDefault(name, 0));
            sb.Append(',').Append(snapshot.TotalAlive);
            sb.Append(',').Append(snapshot.TotalContacts);
            sb.Append(',').Append(snapshot.StrikesInFlight);
            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString());
    }

    /// <summary>Sweep output: one row per parameter value, mean survival fraction per strategy.</summary>
    public static void WriteSweep(string path, string parameterName, IReadOnlyList<SweepRow> rows, IReadOnlyList<string> strategyNames)
    {
        var sb = new StringBuilder();
        sb.Append(parameterName);
        foreach (var name in strategyNames)
            sb.Append(',').Append(name);
        sb.AppendLine();

        foreach (var row in rows)
        {
            sb.Append(Format(row.ParameterValue));
            foreach (var name in strategyNames)
                sb.Append(',').Append(Format(row.SurvivalFractionByStrategy.GetValueOrDefault(name, 0)));
            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static string Format(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
