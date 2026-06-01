using System.CommandLine;
using DarkForest.Cli;

var root = new RootCommand(
    "Dark Forest — agent-based simulation of the dark-forest hypothesis. " +
    "Civilizations with hidden strategies detect each other through a finite-speed signal and decide whether to hide, grow or strike.");

root.Add(RunCommand.Create());
root.Add(SweepCommand.Create());

return root.Parse(args).Invoke();
