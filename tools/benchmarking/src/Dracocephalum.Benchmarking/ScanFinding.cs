namespace Dracocephalum.Benchmarking;

/// <summary>Something a scan shows of one contender at one of its cases.</summary>
/// <param name="Scan">The scan's name: its set and which of the set's scans it is.</param>
/// <param name="Case">The case's name.</param>
/// <param name="Contender">The contender's name.</param>
/// <param name="AgainstNeighbours">
/// The contender's time of the case over the mean of its times of the
/// cases either side, each taken within one round and the median over
/// the rounds: above one where the case is slower than its place in the
/// scan says, below where faster. Not a number for a finding of bits.
/// </param>
/// <param name="HasTheReferenceResult">For a finding of bits, whether from this case on the contender's result has the reference's bits; <see langword="null"/> for a finding of time.</param>
internal sealed record ScanFinding(string Scan, string Case, string Contender, double AgainstNeighbours, bool? HasTheReferenceResult);
