namespace Dracocephalum.Benchmarking;

/// <summary>
/// One thing every contender is asked to do: its parameters, which the
/// driver hands on without reading, and what its data is to be made of.
/// </summary>
/// <param name="Id">The name it goes by in a run: its set, its type and its parameters.</param>
/// <param name="Set">The set it is of.</param>
/// <param name="Type">The type of its values, a word the shims agree on, <c>double</c> say.</param>
/// <param name="Kind">The kind of its data, a word the shims agree on.</param>
/// <param name="Generator">What makes its data from the seed; a contender that has it not is left out of the case.</param>
/// <param name="Seed">What the generator starts from.</param>
/// <param name="Parameters">Its parameters, in the order the suite gives them meaning.</param>
/// <param name="Measure">What is asked of every contender for it.</param>
internal sealed record BenchmarkCase(string Id, string Set, string Type, string Kind, string Generator, long Seed, IReadOnlyList<long> Parameters, CaseMeasure Measure = CaseMeasure.Time);
