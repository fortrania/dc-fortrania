namespace Dracocephalum.Benchmarking;

/// <summary>
/// A set's file: cases under one name, written out or given by scans,
/// and what their data is made of.
/// </summary>
internal sealed class SetOptions
{
    /// <summary>Gets what makes the cases' data from a seed. A contender takes the set only if it has it.</summary>
    public required string Generator { get; init; }

    /// <summary>Gets the kind of the cases' data, a word the suite's shims agree on.</summary>
    public required string Kind { get; init; }

    /// <summary>Gets what is asked of every contender for the set's cases: their time unless given.</summary>
    public CaseMeasure Measure { get; init; }

    /// <summary>Gets the types of value each case is taken in, a case for each.</summary>
    public IReadOnlyList<string> Types { get; init; } = ["double"];

    /// <summary>Gets the seed of the first case; each case after takes the next.</summary>
    public long Seed { get; init; } = 1;

    /// <summary>
    /// Gets how the parameters of a case stand together in its name: so
    /// many, then so many, each group parted from the next by a colon
    /// where the parameters of a group have an <c>x</c> between them,
    /// as <c>3x4x5:2x-1x8</c> for groups of three. Whatever the groups
    /// leave over is a last group; with none given, a name is one group.
    /// </summary>
    public IReadOnlyList<int> NameGroups { get; init; } = [];

    /// <summary>Gets the cases written out, each its parameters.</summary>
    public IReadOnlyList<IReadOnlyList<long>> Cases { get; init; } = [];

    /// <summary>Gets the scans, each a case for every value of its range.</summary>
    public IReadOnlyList<ScanOptions> Scans { get; init; } = [];

    /// <summary>
    /// Cases that differ in one number: each parameter is given, or
    /// follows the range.
    /// </summary>
    internal sealed class ScanOptions
    {
        /// <summary>The word that marks a parameter as following the range.</summary>
        public const string Follows = "n";

        /// <summary>Gets the parameters: a number where it is given, and <see cref="Follows"/> where it follows the range.</summary>
        public required IReadOnlyList<string> Parameters { get; init; }

        /// <summary>Gets the first value of the range.</summary>
        public required long From { get; init; }

        /// <summary>Gets the last value of the range, which is taken where a step lands on it.</summary>
        public required long To { get; init; }

        /// <summary>Gets how far one value of the range is from the next.</summary>
        public long Step { get; init; } = 1;
    }
}
