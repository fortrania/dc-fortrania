namespace Dracocephalum.Benchmarking;

/// <summary>Two runs of a suite held against each other.</summary>
/// <param name="Earlier">The run that was kept.</param>
/// <param name="Later">The run held against it.</param>
/// <param name="Beyond">The part of a time a change was to be at the least to be told.</param>
/// <param name="Changes">Each contender in each case that both runs have, in the later run's order of cases, by the contender's name within a case.</param>
/// <param name="EarlierOnly">How many cases looked at the earlier run has and the later has not.</param>
/// <param name="LaterOnly">How many the later has and the earlier has not.</param>
internal sealed record RunComparison(RunRecord Earlier, RunRecord Later, double Beyond, IReadOnlyList<CaseChange> Changes, int EarlierOnly, int LaterOnly);
