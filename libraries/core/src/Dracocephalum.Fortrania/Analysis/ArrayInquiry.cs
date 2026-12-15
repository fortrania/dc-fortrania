using System.Collections.Frozen;
using Dracocephalum.Fortrania.Syntax;

namespace Dracocephalum.Fortrania.Analysis;

/// <summary>
/// The functions of Fortran 90 that ask about an array and not about its
/// values: whether an allocatable array is allocated, how many elements an
/// array has, and its bounds. Each is answered from what the translator
/// knows of the array's bounds, and the array itself is not read.
/// </summary>
/// <remarks>
/// <c>SHAPE</c>, and <c>LBOUND</c> or <c>UBOUND</c> with no dimension,
/// give an array of one number for each dimension, which the lowering of
/// statements over arrays writes out as such; the others give one number.
/// </remarks>
internal static class ArrayInquiry
{
    private static readonly FrozenSet<string> Names = new[] { "ALLOCATED", "SIZE", "LBOUND", "UBOUND", "SHAPE" }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Tells whether a name is one of these functions.</summary>
    /// <param name="name">The name, in upper case.</param>
    public static bool Contains(string name) => Names.Contains(name);

    /// <summary>Tells whether a reference to one of these functions gives one number, and not one for each dimension.</summary>
    /// <param name="reference">A reference to one of these functions.</param>
    public static bool GivesOneValue(Expression.Reference reference) =>
        reference.Identifier is "ALLOCATED" or "SIZE" || (reference.Identifier is "LBOUND" or "UBOUND" && reference.Arguments.Count == 2);

    /// <summary>Gives the array a reference asks about, and the dimension it asks of, where it names one.</summary>
    /// <param name="reference">A reference to one of these functions, its arguments by place or by name.</param>
    /// <param name="at">Where the reference stands.</param>
    /// <exception cref="FortranAnalysisException">An argument is missing, is one too many, or has a name the function has none of.</exception>
    public static (Expression Array, Expression? Dimension) GetArguments(Expression.Reference reference, SourceLocation at)
    {
        var name = reference.Identifier;
        var takesDimension = name is "SIZE" or "LBOUND" or "UBOUND";
        Expression? array = null;
        Expression? dimension = null;
        foreach (var (index, argument) in reference.Arguments.Index())
        {
            switch (argument)
            {
                case Expression.NamedArgument { Keyword: "ARRAY" } named when array is null:
                    array = named.Value;
                    break;
                case Expression.NamedArgument { Keyword: "DIM" } named when takesDimension && dimension is null:
                    dimension = named.Value;
                    break;
                case Expression.NamedArgument { Keyword: "KIND" }:
                    throw at.Error($"{name} with KIND= is of a later Fortran and is not handled yet; what it gives is a whole number of the default kind.");
                case Expression.NamedArgument named:
                    throw at.Error($"{name} takes no argument {named.Keyword}=, or is given it twice.");
                case var positional when index == 0:
                    array = positional;
                    break;
                case var positional when index == 1 && takesDimension:
                    dimension = positional;
                    break;
                default:
                    throw at.Error($"{name} is given {reference.Arguments.Count} arguments, which it cannot take.");
            }
        }

        return (array ?? throw at.Error($"{name} is given no array to ask about."), dimension);
    }

    /// <summary>Gives the array a reference asks about as a symbol of the unit, whose bounds are what is asked.</summary>
    /// <param name="table">The names of the unit.</param>
    /// <param name="array">The array argument as written.</param>
    /// <param name="function">The function's name, for a message.</param>
    /// <param name="at">Where the reference stands.</param>
    /// <exception cref="FortranAnalysisException">The argument is not the name of an array of the unit.</exception>
    public static Symbol FindArray(SymbolTable table, Expression array, string function, SourceLocation at) =>
        array is Expression.Name name && table.Find(name.Identifier) is { Kind: SymbolKind.Variable, IsArray: true } symbol
            ? symbol
            : throw at.Error($"{function} is asked of the name of an array, and of a section or an expression of arrays it is not handled yet.");
}
