namespace Dracocephalum.Benchmarking;

/// <summary>
/// Takes the cases in rounds: in each, every contender takes each case
/// once, close together and in an order drawn afresh, so that a time is
/// set against another taken moments from it. A machine's speed moves
/// from one minute to the next by more than most differences looked
/// for, and a ratio of two times a minute apart measures the machine.
/// </summary>
internal static class BenchmarkRunner
{
    /// <summary>The name the reference goes by where it is run a second time, as its own control.</summary>
    public const string ControlSuffix = "#control";

    /// <summary>Runs the cases.</summary>
    /// <param name="cases">The cases, in the order a round takes them.</param>
    /// <param name="sessions">The contenders, started, by name: the reference among them, and its control.</param>
    /// <param name="reference">The reference's name.</param>
    /// <param name="settings">How the run is taken.</param>
    /// <param name="progress">Told each round as it ends: the round, and how many cases are still being taken.</param>
    /// <param name="timeProvider">The clock the run's limit is counted on.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns>Every measurement, in the order it was taken, and whether the run's time ran out before its rounds did.</returns>
    public static async Task<(IReadOnlyList<Measurement> Measurements, bool HasRunOutOfTime)> RunAsync(
        IReadOnlyList<BenchmarkCase> cases,
        IReadOnlyDictionary<string, IContenderSession> sessions,
        string reference,
        RunSettings settings,
        Action<int, int>? progress,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();

        // Seeded, so that the order of a run is the run's to give again.
        var order = new Random(settings.OrderSeed);
        var measurements = new List<Measurement>();
        var open = new List<BenchmarkCase>(cases);
        var names = sessions.Keys.Order(StringComparer.Ordinal).ToArray();
        for (var round = 1; round <= settings.Rounds && open.Count > 0; round++)
        {
            foreach (var @case in open)
            {
                // Asked before a case and never within one: every
                // contender that takes a case takes it in the same round,
                // so what a run has when its time is out is whole.
                if (settings.TimeLimit is { } limit && timeProvider.GetElapsedTime(started) >= limit)
                {
                    return (measurements, true);
                }

                order.Shuffle(names);
                foreach (var name in names)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var session = sessions[name];
                    if (!session.Generators.Contains(@case.Generator, StringComparer.Ordinal) || session.LeavesOut(@case))
                    {
                        continue;
                    }

                    try
                    {
                        var outcome = await session.RunAsync(@case, settings.MinimumNanoseconds, cancellationToken).ConfigureAwait(false);
                        measurements.Add(new Measurement(@case.Id, name, round, outcome, null));
                    }
                    catch (BenchmarkException exception)
                    {
                        // One contender's failure of one case is a line of
                        // the report, and the others' times stand.
                        measurements.Add(new Measurement(@case.Id, name, round, null, exception.Message));
                    }
                }
            }

            if (settings.SettleWithin > 0 && round >= settings.MinimumRounds)
            {
                open.RemoveAll(@case => RunSummarizer.IsSettled(measurements, @case.Id, reference, settings.SettleWithin));
            }

            progress?.Invoke(round, open.Count);
        }

        return (measurements, false);
    }
}
