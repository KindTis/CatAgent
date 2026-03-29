using System.Diagnostics;

namespace CatAgent.Launcher.Runtime;

public enum CodexPrerequisiteStatus
{
    Available,
    Missing,
    Unhealthy,
}

public readonly record struct CodexPrerequisiteResult(
    CodexPrerequisiteStatus Status,
    string Message);

public sealed class CodexPrerequisiteChecker
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(5);
    private readonly Func<string, bool> _commandExists;
    private readonly Func<string, int> _runVersionProbe;

    public CodexPrerequisiteChecker(
        Func<string, bool>? commandExists = null,
        Func<string, int>? runVersionProbe = null)
    {
        _commandExists = commandExists ?? CommandExistsOnPath;
        _runVersionProbe = runVersionProbe ?? RunVersionProbe;
    }

    public CodexPrerequisiteResult Check(string executable)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);

        if (!_commandExists(executable))
        {
            return new CodexPrerequisiteResult(
                CodexPrerequisiteStatus.Missing,
                "Codex CLI was not found on PATH. Install Codex CLI and verify with `codex --version`.");
        }

        try
        {
            var exitCode = _runVersionProbe(executable);
            if (exitCode != 0)
            {
                return new CodexPrerequisiteResult(
                    CodexPrerequisiteStatus.Unhealthy,
                    $"Codex CLI is installed but `--version` failed with exit code {exitCode}. Run `codex --version` directly.");
            }
        }
        catch (Exception error)
        {
            return new CodexPrerequisiteResult(
                CodexPrerequisiteStatus.Unhealthy,
                $"Codex CLI is installed but failed to run: {error.Message}");
        }

        return new CodexPrerequisiteResult(
            CodexPrerequisiteStatus.Available,
            "Codex CLI prerequisite check passed.");
    }

    private static bool CommandExistsOnPath(string executable)
    {
        if (Path.IsPathRooted(executable))
        {
            return File.Exists(executable);
        }

        var locator = OperatingSystem.IsWindows() ? "where.exe" : "which";
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = locator,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add(executable);

        if (!process.Start())
        {
            return false;
        }

        if (!process.WaitForExit((int)ProbeTimeout.TotalMilliseconds))
        {
            TryKill(process);
            return false;
        }

        return process.ExitCode == 0;
    }

    private static int RunVersionProbe(string executable)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        process.StartInfo.ArgumentList.Add("--version");

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start codex version probe.");
        }

        if (!process.WaitForExit((int)ProbeTimeout.TotalMilliseconds))
        {
            TryKill(process);
            throw new TimeoutException("Timed out while waiting for codex --version.");
        }

        return process.ExitCode;
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
        }
    }
}
