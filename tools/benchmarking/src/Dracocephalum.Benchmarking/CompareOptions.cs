namespace Dracocephalum.Benchmarking;

/// <summary>
/// What the command line of a comparison says: the two runs, and which
/// of their contenders and cases are looked at.
/// </summary>
internal sealed class CompareOptions
{
    /// <summary>The least a time is to change by for the change to be told, unless said: a tenth.</summary>
    public const double DefaultBeyond = 0.1;

    /// <summary>Gets the file of the run that was kept, which the other is held against.</summary>
    public required string EarlierFile { get; init; }

    /// <summary>Gets the file of the run held against it.</summary>
    public required string LaterFile { get; init; }

    /// <summary>Gets the contenders to look at, or <see langword="null"/> for every one both runs have.</summary>
    public IReadOnlyList<string>? Contenders { get; init; }

    /// <summary>Gets the text a case's name is to hold for the case to be looked at, or <see langword="null"/> for every case.</summary>
    public string? CaseFilter { get; init; }

    /// <summary>Gets the part of a time a change is to be at the least for it to be told.</summary>
    public double Beyond { get; init; } = DefaultBeyond;
}
