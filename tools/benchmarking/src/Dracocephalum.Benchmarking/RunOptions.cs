namespace Dracocephalum.Benchmarking;

/// <summary>
/// What the command line of a run says: the suite, and what it says over
/// the suite's file and the preset. Whatever is left unsaid is the
/// file's, so that a quick run after a change is a few words.
/// </summary>
internal sealed class RunOptions
{
    /// <summary>Gets the suite's file.</summary>
    public required string SuiteFile { get; init; }

    /// <summary>Gets the preset, or <see langword="null"/> for the suite's own.</summary>
    public string? Preset { get; init; }

    /// <summary>Gets the sets to take in place of the preset's, or <see langword="null"/>.</summary>
    public IReadOnlyList<string>? Sets { get; init; }

    /// <summary>Gets the contender every other's time is given against, or <see langword="null"/> for the suite's.</summary>
    public string? Reference { get; init; }

    /// <summary>Gets the contenders to take beside the reference, or <see langword="null"/> for all of them.</summary>
    public IReadOnlyList<string>? Contenders { get; init; }

    /// <summary>Gets the text a case's name is to hold for the case to be taken, or <see langword="null"/> for every case.</summary>
    public string? CaseFilter { get; init; }

    /// <summary>Gets the most rounds, or <see langword="null"/> for the preset's.</summary>
    public int? Rounds { get; init; }

    /// <summary>Gets how long a contender is to keep repeating a case, in milliseconds, or <see langword="null"/> for the preset's.</summary>
    public int? MinimumMilliseconds { get; init; }

    /// <summary>Gets the part of their median a case's ratios may range over for it to be taken no further, or <see langword="null"/> for the preset's.</summary>
    public double? SettleWithin { get; init; }

    /// <summary>Gets the folder the run is written to, or <see langword="null"/> for the suite's.</summary>
    public string? Results { get; init; }

    /// <summary>Gets what the order of the contenders is drawn from, or <see langword="null"/> for one of the clock's.</summary>
    public int? OrderSeed { get; init; }

    /// <summary>Gets how many seconds the run may take before it starts no further case, none for as long as it takes, or <see langword="null"/> for the preset's.</summary>
    public int? TimeLimitSeconds { get; init; }

    /// <summary>Gets how many seconds a contender may take over one case beyond what it repeats it for, or <see langword="null"/> for the suite's.</summary>
    public int? CaseTimeoutSeconds { get; init; }

    /// <summary>Gets the processor every contender is kept to, below none for wherever the system puts each, or <see langword="null"/> for the suite's.</summary>
    public int? Core { get; init; }

    /// <summary>Gets a value indicating whether the contenders are built before they are run.</summary>
    public bool ShouldBuild { get; init; } = true;
}
