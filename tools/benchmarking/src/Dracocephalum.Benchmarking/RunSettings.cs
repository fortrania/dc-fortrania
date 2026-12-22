namespace Dracocephalum.Benchmarking;

/// <summary>How one run is taken, once a preset and what the command line says over it are put together.</summary>
/// <param name="Rounds">The most rounds.</param>
/// <param name="MinimumRounds">The fewest rounds a case is taken before it may be found settled.</param>
/// <param name="MinimumNanoseconds">How long a contender is to keep repeating a case, at the least, each time.</param>
/// <param name="SettleWithin">The part of their median a case's ratios may range over for it to be taken no further; nothing settles at zero.</param>
/// <param name="OrderSeed">What the order of the contenders within a case is drawn from, so that a run can be taken again in the same order.</param>
/// <param name="TimeLimit">How long the run may take before it starts no further case, or <see langword="null"/> for as long as it takes.</param>
internal sealed record RunSettings(int Rounds, int MinimumRounds, long MinimumNanoseconds, double SettleWithin, int OrderSeed, TimeSpan? TimeLimit = null);
