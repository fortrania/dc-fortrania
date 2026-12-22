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
/// <param name="Scan">The scan it is of, by the set, which of the set's scans, and the type; <see langword="null"/> for a case written out.</param>
/// <param name="ScanPosition">Where in its scan it stands, from none: the cases either side of it are the ones before and after.</param>
internal sealed record BenchmarkCase(
    string Id,
    string Set,
    string Type,
    string Kind,
    string Generator,
    long Seed,
    IReadOnlyList<long> Parameters,
    CaseMeasure Measure = CaseMeasure.Time,
    string? Scan = null,
    int ScanPosition = 0);
