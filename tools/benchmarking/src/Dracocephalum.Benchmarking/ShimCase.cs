namespace Dracocephalum.Benchmarking;

/// <summary>A case as a shim is asked for it.</summary>
/// <param name="Type">The type of its values, a word the suite's shims agree on.</param>
/// <param name="Kind">The kind of its data.</param>
/// <param name="Generator">What makes its data from the seed.</param>
/// <param name="Seed">What the generator starts from.</param>
/// <param name="MinimumNanoseconds">How long the shim is to keep repeating it, at the least.</param>
/// <param name="Parameters">Its parameters, in the order the suite gives them meaning.</param>
public sealed record ShimCase(string Type, string Kind, string Generator, long Seed, long MinimumNanoseconds, IReadOnlyList<long> Parameters);
