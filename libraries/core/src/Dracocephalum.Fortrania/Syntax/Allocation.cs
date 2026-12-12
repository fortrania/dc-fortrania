namespace Dracocephalum.Fortrania.Syntax;

/// <summary>One array of an <c>ALLOCATE</c> statement.</summary>
/// <param name="Name">The name of the array, in upper case.</param>
/// <param name="Bounds">The bounds it is to have, one for each dimension; a lower bound that is omitted means one.</param>
internal sealed record Allocation(string Name, IReadOnlyList<DimensionBound> Bounds);
