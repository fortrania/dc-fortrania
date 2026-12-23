namespace Dracocephalum.Benchmarking;

/// <summary>What became of one contender in one case between two runs.</summary>
/// <param name="Case">The case's name.</param>
/// <param name="Contender">The contender's name.</param>
/// <param name="Before">What the earlier run found of it.</param>
/// <param name="After">What the later run found of it.</param>
/// <param name="IsTold">
/// Whether the two runs tell a change: both have a time, of the same
/// data; the ranges of the two lie apart; and the middle of the later is
/// off the earlier's by the part asked for and more.
/// </param>
/// <param name="HasOtherBits">Whether its result's checksum is another in the later run, of the same data.</param>
/// <param name="HasOtherData">Whether its data's checksum is another in the later run: the two are then not held against each other.</param>
internal sealed record CaseChange(string Case, string Contender, CaseSummary Before, CaseSummary After, bool IsTold, bool HasOtherBits, bool HasOtherData)
{
    /// <summary>Gets the later run's time over the earlier's, each a time over the reference's of its own run; not a number where either has none.</summary>
    public double Change => After.Ratio / Before.Ratio;
}
