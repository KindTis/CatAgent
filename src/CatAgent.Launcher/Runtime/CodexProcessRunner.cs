using System.Diagnostics;

namespace CatAgent.Launcher.Runtime;

public sealed class CodexProcessRunner
{
    public async Task<int> RunAttachedAsync(
        LauncherOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var startInfo = new ProcessStartInfo
        {
            FileName = options.Executable,
            UseShellExecute = false,
            RedirectStandardInput = false,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
        };
        startInfo.Environment["CODEX_HOME"] = options.CodexHome;

        foreach (var arg in options.CodexArgs)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start codex process.");
        }

        using var registration = cancellationToken.Register(() =>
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
        });

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return process.ExitCode;
    }

    public async Task<int> RunAsync(
        LauncherOptions options,
        TextReader input,
        TextWriter stdout,
        TextWriter stderr,
        Action<string>? onInputChunk = null,
        Action<string>? onOutputChunk = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        var startInfo = new ProcessStartInfo
        {
            FileName = options.Executable,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = Console.InputEncoding,
            StandardOutputEncoding = Console.OutputEncoding,
            StandardErrorEncoding = Console.OutputEncoding,
        };
        startInfo.Environment["CODEX_HOME"] = options.CodexHome;

        foreach (var arg in options.CodexArgs)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start codex process.");
        }

        using var registration = cancellationToken.Register(() =>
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
        });

        using var inputCancellationSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var inputTask = PumpInputAsync(process.StandardInput, input, onInputChunk, inputCancellationSource.Token);
        var stdoutTask = PumpOutputAsync(process.StandardOutput, stdout, onOutputChunk);
        var stderrTask = PumpOutputAsync(process.StandardError, stderr, onOutputChunk);

        await process.WaitForExitAsync().ConfigureAwait(false);
        inputCancellationSource.Cancel();
        await Task.WhenAll(stdoutTask, stderrTask).ConfigureAwait(false);

        await WaitForInputCompletionAsync(inputTask).ConfigureAwait(false);

        return process.ExitCode;
    }

    private static async Task PumpInputAsync(
        StreamWriter destination,
        TextReader source,
        Action<string>? onInputChunk,
        CancellationToken cancellationToken)
    {
        var buffer = new char[4096];

        try
        {
            while (true)
            {
                var read = await source.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                var chunk = new string(buffer, 0, read);
                await destination.WriteAsync(chunk).ConfigureAwait(false);
                await destination.FlushAsync().ConfigureAwait(false);
                onInputChunk?.Invoke(chunk);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            try
            {
                destination.Close();
            }
            catch
            {
            }
        }
    }

    private static async Task PumpOutputAsync(
        StreamReader source,
        TextWriter destination,
        Action<string>? onOutputChunk)
    {
        var buffer = new char[4096];

        while (true)
        {
            var read = await source.ReadAsync(buffer.AsMemory()).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            var chunk = new string(buffer, 0, read);
            await destination.WriteAsync(chunk).ConfigureAwait(false);
            await destination.FlushAsync().ConfigureAwait(false);
            onOutputChunk?.Invoke(chunk);
        }
    }

    private static async Task WaitForInputCompletionAsync(Task inputTask)
    {
        var completedTask = await Task.WhenAny(inputTask, Task.Delay(TimeSpan.FromMilliseconds(500))).ConfigureAwait(false);
        if (completedTask == inputTask)
        {
            await inputTask.ConfigureAwait(false);
        }
    }
}
