using CatAgent.Launcher;

var options = LauncherOptions.Parse(args);

Console.WriteLine($"Executable: {options.Executable}");
Console.WriteLine($"CodexArgs: {string.Join(" ", options.CodexArgs)}");
