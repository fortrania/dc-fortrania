namespace Dracocephalum.Benchmarking;

/// <summary>
/// A suite's local file, beside the suite's own and of its name with
/// <c>.local</c> before the ending: what this machine has that a suite
/// cannot say for every machine, where a library is above all. A
/// repository ignores it.
/// </summary>
internal sealed class LocalOptions
{
    /// <summary>Gets the values a suite's file names in braces, by name: <c>{blis}</c> for the one named <c>blis</c>.</summary>
    public IReadOnlyDictionary<string, string> Variables { get; init; } = new Dictionary<string, string>();
}
