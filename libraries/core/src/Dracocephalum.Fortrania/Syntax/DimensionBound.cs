namespace Dracocephalum.Fortrania.Syntax;

/// <summary>The bounds of one dimension of an array declarator.</summary>
/// <param name="Lower">The lower bound, or <see langword="null"/> when omitted, which means one.</param>
/// <param name="Upper">The upper bound, or <see langword="null"/> for <c>*</c>, an assumed size.</param>
internal sealed record DimensionBound(Expression? Lower, Expression? Upper)
{
    /// <summary>
    /// Gets a value indicating whether the dimension is written as a colon
    /// and nothing else, as that of an allocatable array is where it is
    /// declared: its bounds are given later, by <c>ALLOCATE</c>.
    /// </summary>
    public bool IsDeferred { get; init; }
}
