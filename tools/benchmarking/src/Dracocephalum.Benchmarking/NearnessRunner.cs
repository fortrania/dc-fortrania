namespace Dracocephalum.Benchmarking;

/// <summary>
/// Sets every contender's result of a case against the referee's, a
/// contender that gives each value correctly rounded. The driver wants
/// nothing of what a case is for this either: values are values, and
/// their distance is counted in steps of the case's type.
/// </summary>
internal static class NearnessRunner
{
    /// <summary>The type of value whose steps are a single's; every other type's are a double's.</summary>
    public const string SingleType = "single";

    /// <summary>Takes the cases, once each.</summary>
    /// <param name="cases">The cases.</param>
    /// <param name="sessions">The contenders, started, by name.</param>
    /// <param name="referee">The referee, started.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns>A measurement for each case and contender that has the case's generator.</returns>
    public static async Task<IReadOnlyList<NearnessMeasurement>> RunAsync(
        IReadOnlyList<BenchmarkCase> cases,
        IReadOnlyDictionary<string, IContenderSession> sessions,
        IContenderSession referee,
        CancellationToken cancellationToken)
    {
        var measurements = new List<NearnessMeasurement>();
        foreach (var @case in cases)
        {
            IReadOnlyList<double> exact;
            try
            {
                exact = await referee.GetValuesAsync(@case, cancellationToken).ConfigureAwait(false);
            }
            catch (BenchmarkException exception)
            {
                // Without the referee's nothing says how near any is.
                measurements.AddRange(sessions.Keys.Order(StringComparer.Ordinal).Select(name => new NearnessMeasurement(@case.Id, name, 0, 0, 0, double.NaN, double.NaN, $"The referee gave nothing: {exception.Message}")));
                continue;
            }

            foreach (var name in sessions.Keys.Order(StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var session = sessions[name];
                if (!session.Generators.Contains(@case.Generator, StringComparer.Ordinal) || session.LeavesOut(@case))
                {
                    continue;
                }

                try
                {
                    var values = await session.GetValuesAsync(@case, cancellationToken).ConfigureAwait(false);
                    measurements.Add(Measure(@case, name, values, exact));
                }
                catch (BenchmarkException exception)
                {
                    measurements.Add(new NearnessMeasurement(@case.Id, name, 0, 0, 0, double.NaN, double.NaN, exception.Message));
                }
            }
        }

        return measurements;
    }

    /// <summary>Sets a result against the referee's.</summary>
    /// <param name="case">The case.</param>
    /// <param name="contender">The contender's name.</param>
    /// <param name="values">Its result.</param>
    /// <param name="exact">The referee's.</param>
    /// <returns>How near it came, or that it is of another length and so of something else.</returns>
    internal static NearnessMeasurement Measure(BenchmarkCase @case, string contender, IReadOnlyList<double> values, IReadOnlyList<double> exact)
    {
        if (values.Count != exact.Count)
        {
            return new NearnessMeasurement(@case.Id, contender, values.Count, 0, 0, double.NaN, double.NaN, $"It gave {values.Count} values where the referee gave {exact.Count}.");
        }

        var isSingle = @case.Type == SingleType;
        var same = 0;
        var wrong = 0;
        var measured = 0;
        double most = 0;
        double sum = 0;
        for (var index = 0; index < values.Count; index++)
        {
            var steps = isSingle ? StepDistance.GetSteps((float)values[index], (float)exact[index]) : StepDistance.GetSteps(values[index], exact[index]);
            if (steps is not { } distance)
            {
                wrong++;
                continue;
            }

            measured++;
            same += distance == 0 ? 1 : 0;
            most = Math.Max(most, distance);
            sum += distance;
        }

        return new NearnessMeasurement(@case.Id, contender, values.Count, same, wrong, most, measured == 0 ? double.NaN : sum / measured, null);
    }
}
