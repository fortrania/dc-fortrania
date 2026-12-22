namespace Dracocephalum.Benchmarking;

/// <summary>
/// What a shim throws of a case it cannot take: a type, a kind of data
/// or a number of parameters it has not. Its message is what the driver
/// is told, and the shim goes on to the next case.
/// </summary>
public sealed class ShimException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ShimException"/> class.</summary>
    /// <param name="message">Why the case cannot be taken, in a line.</param>
    public ShimException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ShimException"/> class.</summary>
    /// <param name="message">Why the case cannot be taken, in a line.</param>
    /// <param name="innerException">What it came of.</param>
    public ShimException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
