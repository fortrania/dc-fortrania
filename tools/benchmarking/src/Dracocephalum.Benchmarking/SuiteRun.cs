using System.Globalization;
using System.Text.Json;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// One run of a suite, from its file to the table: reads what is asked,
/// builds and starts the contenders, takes the rounds, and writes the
/// run to a file and what it found to the console.
/// </summary>
internal static class SuiteRun
{
    /// <summary>Takes a run.</summary>
    /// <param name="options">What the command line says.</param>
    /// <param name="launcher">What starts the contenders, or <see langword="null"/> for the programs the suite names.</param>
    /// <param name="output">Where what is found is written.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns>Whether every contender gave a time of every case it was asked.</returns>
    /// <exception cref="BenchmarkException">The suite cannot be followed, or a contender cannot be built or started.</exception>
    public static async Task<bool> RunAsync(RunOptions options, IContenderLauncher? launcher, TextWriter output, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var suiteFile = Path.GetFullPath(options.SuiteFile);
        var folder = Path.GetDirectoryName(suiteFile) ?? Directory.GetCurrentDirectory();
        var written = await SuiteLoader.ReadSuiteAsync(suiteFile, cancellationToken).ConfigureAwait(false);

        // What this machine has is put into the contenders, and one that
        // names what it has not is left out of the run, which says so.
        var variables = await SuiteLoader.ReadLocalVariablesAsync(suiteFile, cancellationToken).ConfigureAwait(false);
        var (suite, missing) = ContenderResolver.Resolve(written, variables, Environment.GetEnvironmentVariable);
        var presetName = options.Preset ?? suite.Preset;
        if (!suite.Presets.TryGetValue(presetName, out var preset))
        {
            throw new BenchmarkException($"The suite has no preset '{presetName}'; it has: {string.Join(", ", suite.Presets.Keys)}");
        }

        var reference = options.Reference ?? suite.Reference;
        if (missing.TryGetValue(reference, out var wanted))
        {
            throw new BenchmarkException($"The reference '{reference}' names what this machine has not: {wanted}. The suite's local file gives it, or an environment variable of the name.");
        }

        foreach (var (name, unknown) in missing.Where(one => (options.Contenders ?? preset.Contenders)?.Contains(one.Key, StringComparer.Ordinal) ?? true))
        {
            await output.WriteLineAsync($"{name} is left out: this machine has not {unknown}.").ConfigureAwait(false);
        }

        if (!suite.Contenders.ContainsKey(reference) || reference == suite.Referee)
        {
            throw new BenchmarkException($"The reference is to be one of the suite's contenders and not its referee, and '{reference}' is not; the suite has: {string.Join(", ", suite.Contenders.Keys)}");
        }

        var chosen = ChooseContenders(suite, missing, reference, options.Contenders ?? preset.Contenders);
        var cases = await SuiteLoader.ReadCasesAsync(suiteFile, options.Sets ?? preset.Sets, cancellationToken).ConfigureAwait(false);
        if (options.CaseFilter is { } filter)
        {
            cases = [.. cases.Where(@case => @case.Id.Contains(filter, StringComparison.OrdinalIgnoreCase))];
        }

        if (cases.Count == 0)
        {
            throw new BenchmarkException("No case is left to take: the sets are empty, or the filter fits none of their cases.");
        }

        var settings = new RunSettings(
            options.Rounds ?? preset.Rounds,
            Math.Min(preset.MinimumRounds, options.Rounds ?? preset.Rounds),
            (options.MinimumMilliseconds ?? preset.MinimumMilliseconds) * 1_000_000L,
            options.SettleWithin ?? preset.SettleWithin,
            options.OrderSeed ?? (int)(timeProvider.GetUtcNow().Ticks % int.MaxValue),
            (options.TimeLimitSeconds ?? preset.TimeLimitSeconds) is > 0 and var seconds ? TimeSpan.FromSeconds(seconds) : null);
        if (settings.Rounds < 1 || settings.MinimumNanoseconds < 1)
        {
            throw new BenchmarkException("A run takes one round at the least, and a contender repeats a case for a millisecond at the least.");
        }

        // What asks how near is taken apart from what asks how long: once
        // each, against the referee.
        var timed = cases.Where(@case => @case.Measure == CaseMeasure.Time).ToArray();
        var compared = cases.Where(@case => @case.Measure == CaseMeasure.Nearness).ToArray();
        var refereeName = compared.Length == 0
            ? null
            : suite.Referee ?? throw new BenchmarkException("A set asks how near each contender comes, and the suite names no referee to say what is exact.");
        if (refereeName is not null && !suite.Contenders.ContainsKey(refereeName))
        {
            throw new BenchmarkException($"The suite's referee is '{refereeName}', which is none of its contenders.");
        }

        // Asked before anything is built: a pattern that cannot be
        // followed is the suite's fault, and is said first.
        foreach (var (name, contender) in chosen)
        {
            _ = new CasesLeftOut(name, contender.LeavesOut);
        }

        if (options.ShouldBuild && launcher is null)
        {
            foreach (var (name, contender) in refereeName is null ? chosen : [.. chosen, new(refereeName, suite.Contenders[refereeName])])
            {
                if (contender.Build is { } build)
                {
                    await output.WriteLineAsync($"building {name}").ConfigureAwait(false);
                    await ContenderBuilder.BuildAsync(name, build, folder, ContenderBuilder.DefaultTimeout, timeProvider, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        var started = timeProvider.GetUtcNow();
        var measuredOn = MeasuredOn.Anywhere;
        var sessions = new Dictionary<string, IContenderSession>(StringComparer.Ordinal);
        IReadOnlyList<Measurement> measurements = [];
        IReadOnlyList<NearnessMeasurement> nearness = [];
        var hasRunOutOfTime = false;
        try
        {
            var core = options.Core ?? suite.Core;
            var caseTimeout = TimeSpan.FromSeconds(Math.Max(1, options.CaseTimeoutSeconds ?? suite.CaseTimeoutSeconds));
            if (launcher is null)
            {
                // The contenders on one processor, and the driver on none
                // of that one's core: left where the system puts it, it
                // may be their neighbour there and share their caches.
                int? kept = core >= 0 && core < Environment.ProcessorCount ? core : null;
                if (kept is { } processor)
                {
                    var ofCore = CoreTopology.GetProcessorsOfCore(processor);
                    measuredOn = new MeasuredOn(processor, ofCore, QuietCore.TryKeepDriverOff(ofCore));
                }

                launcher = new ProcessContenderLauncher(folder, kept, caseTimeout, timeProvider);
            }

            foreach (var (name, contender) in chosen)
            {
                sessions[name] = await launcher.StartAsync(name, contender, cancellationToken).ConfigureAwait(false);
            }

            // The reference a second time, as any other contender: what
            // it comes to against itself is what the run can tell apart.
            var control = reference + BenchmarkRunner.ControlSuffix;
            sessions[control] = await launcher.StartAsync(control, suite.Contenders[reference], cancellationToken).ConfigureAwait(false);
            WarnOfSetsLeftOut(output, cases, sessions);
            if (timed.Length > 0)
            {
                await output.WriteLineAsync($"{timed.Length} cases timed, {sessions.Count - 1} contenders, up to {settings.Rounds} rounds").ConfigureAwait(false);
                (measurements, hasRunOutOfTime) = await BenchmarkRunner.RunAsync(
                    timed,
                    sessions,
                    reference,
                    settings,
                    (round, open) => output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"round {round}: {open} cases still taken")),
                    timeProvider,
                    cancellationToken).ConfigureAwait(false);
            }

            if (refereeName is not null)
            {
                // The control is the reference again, which says nothing
                // new of how near; and the referee is started last, as it
                // is timed against nobody.
                await output.WriteLineAsync($"{compared.Length} cases set against {refereeName}").ConfigureAwait(false);
                var referee = await launcher.StartAsync(refereeName, suite.Contenders[refereeName], cancellationToken).ConfigureAwait(false);
                await using (referee.ConfigureAwait(false))
                {
                    nearness = await NearnessRunner.RunAsync(
                        compared,
                        sessions.Where(session => session.Key != control).ToDictionary(StringComparer.Ordinal),
                        referee,
                        cancellationToken).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            foreach (var session in sessions.Values)
            {
                await session.DisposeAsync().ConfigureAwait(false);
            }
        }

        var record = new RunRecord(suite.Suite, presetName, started, MachineContext.Read(), reference, settings, cases, measurements, hasRunOutOfTime, nearness, measuredOn);
        var results = Path.GetFullPath(options.Results ?? suite.Results, folder);
        Directory.CreateDirectory(results);

        // Named for what was taken: the sets where they were said, since
        // the preset then says only how, and its name beside other sets
        // was read as what the run held.
        var taken = options.Sets is { Count: > 0 } sets ? string.Join("+", sets) : presetName;
        var file = Path.Combine(results, string.Create(CultureInfo.InvariantCulture, $"{suite.Suite}-{taken}-{started:yyyyMMdd-HHmmss}.json"));
        var stream = File.Create(file);
        await using (stream.ConfigureAwait(false))
        {
            await JsonSerializer.SerializeAsync(stream, record, BenchmarkJson.Indented, cancellationToken).ConfigureAwait(false);
        }

        await output.WriteLineAsync().ConfigureAwait(false);
        ReportWriter.Write(output, record);
        await output.WriteLineAsync().ConfigureAwait(false);
        await output.WriteLineAsync($"written to {file}").ConfigureAwait(false);
        return measurements.All(measurement => measurement.Failure is null) && nearness.All(measurement => measurement.Failure is null);
    }

    // The reference and whichever others are asked for, in the order the
    // suite's file has them.
    private static List<KeyValuePair<string, SuiteOptions.ContenderOptions>> ChooseContenders(SuiteOptions suite, IReadOnlyDictionary<string, string> missing, string reference, IReadOnlyList<string>? asked)
    {
        if (asked is null)
        {
            return [.. suite.Contenders.Where(contender => contender.Key != suite.Referee)];
        }

        foreach (var name in asked)
        {
            if (!suite.Contenders.ContainsKey(name) && !missing.ContainsKey(name))
            {
                throw new BenchmarkException($"The suite has no contender '{name}'; it has: {string.Join(", ", suite.Contenders.Keys)}");
            }
        }

        return [.. suite.Contenders.Where(contender => contender.Key != suite.Referee && (contender.Key == reference || asked.Contains(contender.Key, StringComparer.Ordinal)))];
    }

    // A contender that has not a set's generator is left out of the set,
    // and the run says so before it says anything else of the set.
    private static void WarnOfSetsLeftOut(TextWriter output, IReadOnlyList<BenchmarkCase> cases, Dictionary<string, IContenderSession> sessions)
    {
        foreach (var ofGenerator in cases.GroupBy(@case => (@case.Set, @case.Generator)))
        {
            foreach (var (name, session) in sessions)
            {
                if (!session.Generators.Contains(ofGenerator.Key.Generator, StringComparer.Ordinal))
                {
                    output.WriteLine($"{name} has not the generator '{ofGenerator.Key.Generator}' and is left out of the set '{ofGenerator.Key.Set}'.");
                }
                else if (ofGenerator.Count(session.LeavesOut) is > 0 and var leftOut)
                {
                    output.WriteLine($"{name} takes no part in {leftOut} of the {ofGenerator.Count()} cases of the set '{ofGenerator.Key.Set}', as the suite says.");
                }
            }
        }
    }
}
