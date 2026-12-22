namespace Dracocephalum.Benchmarking;

/// <summary>What a run found of one contender in one case, against the reference.</summary>
/// <param name="Case">The case's name.</param>
/// <param name="Contender">The contender's name.</param>
/// <param name="Rounds">How many rounds gave both a time of the contender's and of the reference's.</param>
/// <param name="Ratio">The median over those rounds of the contender's time over the reference's in the same round; not a number where there is none.</param>
/// <param name="Least">The least of those ratios.</param>
/// <param name="Most">The most of them.</param>
/// <param name="NanosecondsEach">The least time one repetition took the contender in any round; not a number where it never ran.</param>
/// <param name="HasTheReferenceData">Whether its data's checksum was the reference's in every round.</param>
/// <param name="HasTheReferenceResult">Whether its result's checksum was the reference's in every round: the same bits.</param>
/// <param name="Failure">What went wrong the first time something did, or <see langword="null"/>.</param>
/// <param name="DisturbedRounds">How many rounds of the case were set aside, as some contender took far longer in them than in its others: the machine's doing, and of no use to a ratio.</param>
internal sealed record CaseSummary(
    string Case,
    string Contender,
    int Rounds,
    double Ratio,
    double Least,
    double Most,
    double NanosecondsEach,
    bool HasTheReferenceData,
    bool HasTheReferenceResult,
    string? Failure,
    int DisturbedRounds = 0);
