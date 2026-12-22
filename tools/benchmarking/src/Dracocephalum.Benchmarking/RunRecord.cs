namespace Dracocephalum.Benchmarking;

/// <summary>A run as it is written to a file: what was asked, where, and every measurement.</summary>
/// <param name="Suite">The suite's name.</param>
/// <param name="Preset">The preset the run took.</param>
/// <param name="Started">When it started.</param>
/// <param name="Machine">The machine it was taken on.</param>
/// <param name="Reference">The contender every other's time is given against.</param>
/// <param name="Settings">How it was taken.</param>
/// <param name="Cases">The cases.</param>
/// <param name="Measurements">Every measurement, in the order it was taken.</param>
/// <param name="HasRunOutOfTime">Whether the run's time ran out before its rounds did, so that the later cases have fewer rounds, or none.</param>
/// <param name="Nearness">How near each contender's result of each case that asks it came to the referee's; nothing where no case asks.</param>
/// <param name="MeasuredOn">Where on the machine the contenders were timed; nothing for a run of contenders that are no programs.</param>
internal sealed record RunRecord(
    string Suite,
    string Preset,
    DateTimeOffset Started,
    MachineContext Machine,
    string Reference,
    RunSettings Settings,
    IReadOnlyList<BenchmarkCase> Cases,
    IReadOnlyList<Measurement> Measurements,
    bool HasRunOutOfTime = false,
    IReadOnlyList<NearnessMeasurement>? Nearness = null,
    MeasuredOn? MeasuredOn = null);
