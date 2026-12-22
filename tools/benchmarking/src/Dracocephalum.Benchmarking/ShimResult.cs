namespace Dracocephalum.Benchmarking;

/// <summary>What a shim gives of a case.</summary>
/// <param name="Nanoseconds">How long the repetitions took together: of several batches, the fastest.</param>
/// <param name="Repetitions">How many repetitions that was.</param>
/// <param name="InputChecksum">A checksum of the data it worked on, one word.</param>
/// <param name="ResultChecksum">A checksum of what it worked out, one word.</param>
public readonly record struct ShimResult(long Nanoseconds, long Repetitions, string InputChecksum, string ResultChecksum);
