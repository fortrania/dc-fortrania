namespace Dracocephalum.Benchmarking;

/// <summary>One contender's outcome of one case in one round, or why it has none.</summary>
/// <param name="Case">The case's name.</param>
/// <param name="Contender">The contender's name.</param>
/// <param name="Round">The round, from one.</param>
/// <param name="Outcome">What it gave, or <see langword="null"/> where it failed.</param>
/// <param name="Failure">What went wrong, where something did.</param>
internal sealed record Measurement(string Case, string Contender, int Round, CaseOutcome? Outcome, string? Failure);
