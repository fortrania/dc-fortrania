using System.ComponentModel;
using System.Diagnostics;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// A shim that stays running and is spoken to by lines, as
/// <see cref="ShimProtocol"/> has them. It is started once for a run, so
/// that none pays for being started or warmed more than once and the
/// contenders can be taken in turn case by case.
/// </summary>
internal sealed class LineContenderSession : IContenderSession
{
    /// <summary>
    /// How long a shim may take to say it is ready. It waits on another
    /// process, which may never answer: one that needs a library that is
    /// not there says nothing.
    /// </summary>
    internal static readonly TimeSpan DefaultReadyTimeout = TimeSpan.FromSeconds(60);

    // How long a shim told to quit may take to end before it is ended.
    private static readonly TimeSpan ExitGrace = TimeSpan.FromSeconds(2);

    private readonly string _name;
    private readonly Process _process;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _caseTimeout;
    private readonly CasesLeftOut _leftOut;
    private int _asked;

    private LineContenderSession(string name, Process process, IReadOnlyList<string> generators, CasesLeftOut leftOut, TimeProvider timeProvider, TimeSpan caseTimeout)
    {
        _name = name;
        _process = process;
        _leftOut = leftOut;
        Generators = generators;
        _timeProvider = timeProvider;
        _caseTimeout = caseTimeout;
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Generators { get; }

    /// <inheritdoc/>
    public bool LeavesOut(BenchmarkCase @case) => _leftOut.Holds(@case.Id);

    /// <summary>Starts a shim and waits for its first line.</summary>
    /// <param name="name">The contender's name, for what is said of it.</param>
    /// <param name="contender">What it is run with.</param>
    /// <param name="workingDirectory">The folder it runs in, which its paths are from.</param>
    /// <param name="core">The processor it is kept to, or <see langword="null"/> for wherever the system puts it.</param>
    /// <param name="readyTimeout">How long it may take to say it is ready.</param>
    /// <param name="caseTimeout">How long it may take over a case beyond what it is asked to repeat it for.</param>
    /// <param name="timeProvider">The clock the limits are counted on.</param>
    /// <param name="cancellationToken">Stops the wait, and the shim with it.</param>
    /// <returns>The session, which the caller disposes of.</returns>
    /// <exception cref="BenchmarkException">The shim could not be started, or did not say it was ready.</exception>
    public static async Task<LineContenderSession> StartAsync(
        string name,
        SuiteOptions.ContenderOptions contender,
        string workingDirectory,
        int? core,
        TimeSpan readyTimeout,
        TimeSpan caseTimeout,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(CommandPath.Resolve(contender.Command, workingDirectory))
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in contender.Arguments)
        {
            start.ArgumentList.Add(argument);
        }

        foreach (var (variable, value) in contender.Environment)
        {
            start.Environment[variable] = value;
        }

        Process process;
        try
        {
            process = Process.Start(start) ?? throw new BenchmarkException($"The contender '{name}' could not be started: {contender.Command}");
        }
        catch (Win32Exception exception)
        {
            throw new BenchmarkException($"The contender '{name}' could not be started, {contender.Command}: {exception.Message}", exception);
        }

        try
        {
            KeepToCore(process, core);
            var line = await ReadLineAsync(name, process, readyTimeout, timeProvider, "to say it is ready", cancellationToken).ConfigureAwait(false);
            return new LineContenderSession(name, process, ShimProtocol.ParseReady(line), new CasesLeftOut(name, contender.LeavesOut), timeProvider, caseTimeout);
        }
        catch
        {
            Stop(process);
            process.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<CaseOutcome> RunAsync(BenchmarkCase @case, long minimumNanoseconds, CancellationToken cancellationToken)
    {
        var number = ++_asked;
        try
        {
            await _process.StandardInput.WriteLineAsync(ShimProtocol.FormatCase(number, @case, minimumNanoseconds).AsMemory(), cancellationToken).ConfigureAwait(false);
            await _process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            throw new BenchmarkException($"The contender '{_name}' has ended and takes no more cases.", exception);
        }

        var limit = _caseTimeout + TimeSpan.FromMilliseconds(minimumNanoseconds / 1_000_000.0);
        var line = await ReadLineAsync(_name, _process, limit, _timeProvider, $"over the case {@case.Id}", cancellationToken).ConfigureAwait(false);
        return ShimProtocol.ParseAnswer(line, number, out var failure)
            ?? throw new BenchmarkException($"The contender '{_name}' failed the case {@case.Id}: {failure}");
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<double>> GetValuesAsync(BenchmarkCase @case, CancellationToken cancellationToken)
    {
        var number = ++_asked;
        try
        {
            await _process.StandardInput.WriteLineAsync(ShimProtocol.FormatValuesRequest(number, @case).AsMemory(), cancellationToken).ConfigureAwait(false);
            await _process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            throw new BenchmarkException($"The contender '{_name}' has ended and takes no more cases.", exception);
        }

        var doing = $"over the values of the case {@case.Id}";
        var header = await ReadLineAsync(_name, _process, _caseTimeout, _timeProvider, doing, cancellationToken).ConfigureAwait(false);
        var count = ShimProtocol.ParseValuesHeader(header, number, out var failure)
            ?? throw new BenchmarkException($"The contender '{_name}' gave no values of the case {@case.Id}: {failure}");
        var values = new double[count];
        for (var index = 0; index < count; index++)
        {
            values[index] = ShimProtocol.ParseValue(await ReadLineAsync(_name, _process, _caseTimeout, _timeProvider, doing, cancellationToken).ConfigureAwait(false));
        }

        return values;
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                await _process.StandardInput.WriteLineAsync(ShimProtocol.Quit).ConfigureAwait(false);
                _process.StandardInput.Close();
            }
        }
        catch (IOException)
        {
            // It ended between the question and the line.
        }

        Stop(_process);
        _process.Dispose();
    }

    // Every contender of a run is kept to the same processor. They work
    // in turn and never at once, so one processor serves them all, and it
    // stays awake and at speed from one to the next: left to the system,
    // a shim that had waited its turn woke on a processor that had slept,
    // and the reference came to between three quarters and twice its own
    // time against itself.
    private static void KeepToCore(Process process, int? core)
    {
        if (core is not { } index || !(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()))
        {
            return;
        }

        try
        {
            process.ProcessorAffinity = (nint)(1L << index);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It has ended already, or the system does not allow it: it
            // runs where it is put, and its times say what that costs.
        }
    }

    // One line of a shim's, or why there is none: it took too long, or it
    // ended. The wait is on another process, which may never answer.
    private static async Task<string> ReadLineAsync(string name, Process process, TimeSpan timeout, TimeProvider timeProvider, string doing, CancellationToken cancellationToken)
    {
        try
        {
            var line = await process.StandardOutput.ReadLineAsync(cancellationToken).AsTask().WaitAsync(timeout, timeProvider, cancellationToken).ConfigureAwait(false);
            return line ?? throw new BenchmarkException($"The contender '{name}' ended where it was {doing}.");
        }
        catch (TimeoutException exception)
        {
            throw new BenchmarkException($"The contender '{name}' took more than {timeout.TotalSeconds:F0} seconds {doing}.", exception);
        }
    }

    // A shim that has not ended of itself is ended, with what it started.
    private static void Stop(Process process)
    {
        try
        {
            if (!process.WaitForExit(ExitGrace))
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // It had ended already.
        }
    }
}
