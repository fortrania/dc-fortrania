namespace Dracocephalum.Benchmarking;

/// <summary>Where on the machine a run's contenders were timed.</summary>
/// <param name="Processor">The logical processor every contender was kept to, counted from none; <see langword="null"/> where each ran wherever the system put it.</param>
/// <param name="ProcessorsOfCore">The logical processors of that one's core, itself among them, as the system says; one alone where it does not say.</param>
/// <param name="IsDriverKeptOff">Whether the driver kept itself off every processor of that core while the contenders ran, so that nothing of the run's own was their neighbour.</param>
internal sealed record MeasuredOn(int? Processor, IReadOnlyList<int> ProcessorsOfCore, bool IsDriverKeptOff)
{
    /// <summary>Gets where a run is timed that keeps its contenders to no processor.</summary>
    public static MeasuredOn Anywhere { get; } = new(null, [], false);
}
