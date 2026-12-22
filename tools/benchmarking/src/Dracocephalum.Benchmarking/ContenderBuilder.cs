using System.ComponentModel;
using System.Diagnostics;

namespace Dracocephalum.Benchmarking;

/// <summary>Builds a contender's shim before a run, by the command its suite gives.</summary>
internal static class ContenderBuilder
{
    /// <summary>
    /// How long a build may take. It waits on a compiler, another
    /// process, which may wait in turn on something that never comes.
    /// </summary>
    internal static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(15);

    /// <summary>Runs a contender's build to its end.</summary>
    /// <param name="name">The contender's name, for what is said of it.</param>
    /// <param name="build">The command.</param>
    /// <param name="workingDirectory">The suite's folder, which the command runs in.</param>
    /// <param name="timeout">How long it may take.</param>
    /// <param name="timeProvider">The clock the limit is counted on.</param>
    /// <param name="cancellationToken">Stops the wait, and the build with it.</param>
    /// <returns>A task that ends when the build has.</returns>
    /// <exception cref="BenchmarkException">The build could not be started, took too long, or failed; what it wrote is in the message.</exception>
    public static async Task BuildAsync(
        string name,
        SuiteOptions.ContenderOptions.BuildOptions build,
        string workingDirectory,
        TimeSpan timeout,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(CommandPath.Resolve(build.Command, workingDirectory))
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in build.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        Process started;
        try
        {
            started = Process.Start(start) ?? throw new BenchmarkException($"The build of '{name}' could not be started: {build.Command}");
        }
        catch (Win32Exception exception)
        {
            throw new BenchmarkException($"The build of '{name}' could not be started, {build.Command}: {exception.Message}", exception);
        }

        using var process = started;

        // Both are read while it runs: a build that fills either and is
        // not read waits for good.
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        using var limit = new CancellationTokenSource(timeout, timeProvider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
        try
        {
            await process.WaitForExitAsync(either.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            cancellationToken.ThrowIfCancellationRequested();
            throw new BenchmarkException($"The build of '{name}' took more than {timeout.TotalMinutes:F0} minutes and was stopped.");
        }

        if (process.ExitCode != 0)
        {
            var written = (await output.ConfigureAwait(false)) + (await error.ConfigureAwait(false));
            throw new BenchmarkException($"The build of '{name}' ended with {process.ExitCode}:{Environment.NewLine}{written.Trim()}");
        }
    }
}
