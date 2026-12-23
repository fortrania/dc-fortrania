namespace Dracocephalum.Benchmarking;

/// <summary>
/// A suite's file: one subject, the contenders set against each other in
/// it, and the ways a run of it is taken. Every path in it is from the
/// folder the file is in.
/// </summary>
internal sealed class SuiteOptions
{
    /// <summary>Gets the suite's name.</summary>
    public required string Suite { get; init; }

    /// <summary>
    /// Gets the contender every other's time is given against. It is run
    /// a second time as its own control, and what that comes to says how
    /// small a difference the run can tell.
    /// </summary>
    public required string Reference { get; init; }

    /// <summary>
    /// Gets the contender that gives each value of a case correctly
    /// rounded, which every other's result is set against in a set that
    /// asks how near; <see langword="null"/> where the suite has none. It
    /// is timed against nobody.
    /// </summary>
    public string? Referee { get; init; }

    /// <summary>Gets the folder runs are written to, which a repository ignores.</summary>
    public string Results { get; init; } = "results";

    /// <summary>
    /// Gets the processor every contender is kept to, counted from none;
    /// below none for wherever the system puts each. The third unless
    /// given: the first takes most of what interrupts a system.
    /// </summary>
    public int Core { get; init; } = 2;

    /// <summary>
    /// Gets how many seconds a contender may take over one case beyond
    /// what it is asked to keep repeating it for, before it is taken to
    /// have failed the case: making the data of a large case, and one
    /// repetition of it.
    /// </summary>
    public int CaseTimeoutSeconds { get; init; } = 300;

    /// <summary>Gets the preset a run takes where it is told none.</summary>
    public string Preset { get; init; } = "quick";

    /// <summary>Gets the contenders, by name.</summary>
    public required IReadOnlyDictionary<string, ContenderOptions> Contenders { get; init; }

    /// <summary>Gets the ways a run is taken, by name.</summary>
    public required IReadOnlyDictionary<string, PresetOptions> Presets { get; init; }

    /// <summary>Gives the suite with other contenders in place of its own.</summary>
    /// <param name="contenders">The contenders, by name.</param>
    /// <returns>A suite alike in all else.</returns>
    public SuiteOptions WithContenders(IReadOnlyDictionary<string, ContenderOptions> contenders) => new()
    {
        Suite = Suite,
        Reference = Reference,
        Referee = Referee,
        Results = Results,
        CaseTimeoutSeconds = CaseTimeoutSeconds,
        Core = Core,
        Preset = Preset,
        Contenders = contenders,
        Presets = Presets,
    };

    /// <summary>One program set against the others, and what it is run with.</summary>
    internal sealed class ContenderOptions
    {
        /// <summary>Gets the program that is the shim: a name on the path, or a path.</summary>
        public required string Command { get; init; }

        /// <summary>Gets the shim's arguments, each as it is to arrive.</summary>
        public IReadOnlyList<string> Arguments { get; init; } = [];

        /// <summary>Gets the environment variables it is run with beside the driver's own.</summary>
        public IReadOnlyDictionary<string, string> Environment { get; init; } = new Dictionary<string, string>();

        /// <summary>Gets what builds the shim before a run, or <see langword="null"/> where nothing does.</summary>
        public BuildOptions? Build { get; init; }

        /// <summary>
        /// Gets the league it is in, a word a report groups by: whether
        /// it keeps the order a language defines, say, or takes its own.
        /// </summary>
        public string League { get; init; } = string.Empty;

        /// <summary>
        /// Gets the cases it takes no part in: patterns, each a regular
        /// expression, of which a case whose name any fits is not given
        /// to it. For what a contender cannot take, or would take hours
        /// over; a case left out is nothing in a report, and no failure.
        /// </summary>
        public IReadOnlyList<string> LeavesOut { get; init; } = [];

        /// <summary>What builds a shim.</summary>
        internal sealed class BuildOptions
        {
            /// <summary>Gets the program that builds: a name on the path, or a path.</summary>
            public required string Command { get; init; }

            /// <summary>Gets its arguments, each as it is to arrive.</summary>
            public IReadOnlyList<string> Arguments { get; init; } = [];
        }
    }

    /// <summary>A way a run is taken.</summary>
    internal sealed class PresetOptions
    {
        /// <summary>Gets the sets it takes, each a file of the suite's <c>sets</c> folder by its name.</summary>
        public required IReadOnlyList<string> Sets { get; init; }

        /// <summary>Gets the contenders it takes beside the reference, or <see langword="null"/> for all of them.</summary>
        public IReadOnlyList<string>? Contenders { get; init; }

        /// <summary>Gets the most rounds it takes.</summary>
        public int Rounds { get; init; } = 7;

        /// <summary>Gets the fewest rounds a case is taken before it may be found settled.</summary>
        public int MinimumRounds { get; init; } = 3;

        /// <summary>Gets how long a contender is to keep repeating a case, at the least, each time it is asked.</summary>
        public int MinimumMilliseconds { get; init; } = 20;

        /// <summary>
        /// Gets how near each other a case's last ratios are to be for it
        /// to be taken no further: the part of their median their range
        /// may be. Nothing settles at zero, and every round is taken.
        /// </summary>
        public double SettleWithin { get; init; }

        /// <summary>
        /// Gets how many seconds a run may take before it starts no
        /// further case; none for as long as it takes. What it has by
        /// then is written as any run is.
        /// </summary>
        public int TimeLimitSeconds { get; init; }
    }
}
