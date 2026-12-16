using System.Globalization;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Works out the length of the text a function gives, where whoever calls
/// it is to be told so: one inside another unit, which the unit and the
/// procedures beside it declare, and one of a module, which a unit that
/// uses the module declares. A unit of FORTRAN 77 declares a function of
/// text it calls in the same way.
/// </summary>
/// <remarks>
/// The caller makes room for the result, so the length is to be known
/// when translating. One the caller gives, <c>*(*)</c>, the language
/// allows an external function alone; one worked out from the arguments
/// as the program runs is not handled yet.
/// </remarks>
internal static class FunctionResultLength
{
    /// <summary>Gives the length of the text a function gives.</summary>
    /// <param name="table">The names of the function, from its heading and declarations at least.</param>
    /// <param name="name">The function's name, in upper case.</param>
    /// <param name="described">What the function is, for a message: "a function inside S".</param>
    /// <param name="ofKind">The kind of function the language refuses <c>*(*)</c>, for a message: "a function inside another".</param>
    /// <returns>The number of characters; one where none is declared.</returns>
    /// <exception cref="FortranAnalysisException">The length is the caller's, or is worked out as the program runs.</exception>
    public static int Get(SymbolTable table, string name, string described, string ofKind)
    {
        ArgumentNullException.ThrowIfNull(table);
        var symbol = table.Find(name)!;
        var at = new SourceLocation(symbol.Line, symbol.IncludeFile);
        return symbol.Type!.Length switch
        {
            null => 1,
            { IsAssumed: true } => throw at.Error($"{name}, {described}, gives text of the length its caller declares, *(*), which the language does not allow {ofKind}."),
            { Value: { } value } when new ConstantEvaluator(table).TryEvaluate(value, symbol.Line, symbol.IncludeFile) is Constant.Integer { Value: var known } => known,
            _ => throw at.Error($"{name}, {described}, gives text whose length is worked out as the program runs, which is not handled yet."),
        };
    }

    /// <summary>Gives a length as a declaration of the function writes it.</summary>
    /// <param name="characters">The number of characters.</param>
    /// <returns>The length, a number.</returns>
    public static LengthSpecification ToSpecification(int characters) =>
        new(new Expression.Literal(DataType.Integer, characters.ToString(CultureInfo.InvariantCulture)));
}
