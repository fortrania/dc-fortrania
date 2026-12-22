namespace Dracocephalum.Benchmarking;

/// <summary>
/// What a run cannot go on from, and whoever started it can mend: a
/// suite's file that says what cannot be followed, a contender that does
/// not start or does not speak as a shim does.
/// </summary>
internal sealed class BenchmarkException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="BenchmarkException"/> class.</summary>
    /// <param name="message">What is wrong, and where.</param>
    public BenchmarkException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BenchmarkException"/> class.</summary>
    /// <param name="message">What is wrong, and where.</param>
    /// <param name="innerException">What it came of.</param>
    public BenchmarkException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
