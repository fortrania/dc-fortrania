namespace Dracocephalum.Benchmarking;

/// <summary>How near one contender's result of one case came to the referee's, or why nothing says.</summary>
/// <param name="Case">The case's name.</param>
/// <param name="Contender">The contender's name.</param>
/// <param name="Count">How many values the result has.</param>
/// <param name="Exact">How many of them are the referee's, bit for bit.</param>
/// <param name="Wrong">How many are no number or infinite where the referee's is a number, or the other way: no distance says how far those are.</param>
/// <param name="MostSteps">The farthest any other value is from the referee's, in steps of the case's type from one value to the next.</param>
/// <param name="MeanSteps">The mean of those distances over every value that has one.</param>
/// <param name="Failure">What went wrong, where something did.</param>
internal sealed record NearnessMeasurement(string Case, string Contender, int Count, int Exact, int Wrong, double MostSteps, double MeanSteps, string? Failure);
