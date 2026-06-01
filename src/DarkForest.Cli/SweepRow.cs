namespace DarkForest.Cli;

/// <summary>One point of a sweep: the parameter value and the mean survival fraction per strategy.</summary>
internal sealed record SweepRow(double ParameterValue, IReadOnlyDictionary<string, double> SurvivalFractionByStrategy);
