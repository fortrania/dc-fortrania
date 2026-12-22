namespace Dracocephalum.Benchmarking;

/// <summary>What a contender gave of one case, once.</summary>
/// <param name="Nanoseconds">How long the repetitions took together, by the contender's own clock.</param>
/// <param name="Repetitions">How many repetitions that was.</param>
/// <param name="InputChecksum">A checksum of the data it worked on, which every contender's is set against.</param>
/// <param name="ResultChecksum">A checksum of what it worked out.</param>
internal sealed record CaseOutcome(long Nanoseconds, long Repetitions, string InputChecksum, string ResultChecksum)
{
    /// <summary>Gets how long one repetition took.</summary>
    public double NanosecondsEach => (double)Nanoseconds / Repetitions;
}
