using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Translation;

/// <summary>
/// A procedure a module of a summarized project shows, as a unit that uses
/// the module has to know it: where it is from, how it is called, and the
/// length of the text it gives where it gives text. How deep a call of it
/// goes is in the summary of the procedure itself, under its module's name
/// and its own.
/// </summary>
/// <param name="Name">The name the module shows it under, in upper case.</param>
/// <param name="Origin">The module that has the procedure, and its name there.</param>
/// <param name="Result">The type of the value it returns; nothing for a subroutine.</param>
/// <param name="Arguments">Its dummy arguments, in order.</param>
/// <param name="ResultLength">How many characters the text it gives has; nothing for any other procedure.</param>
/// <param name="AlternateReturns">How many alternate returns a subroutine takes; nothing where it takes none.</param>
internal sealed record ModuleProcedureSummary(
    string Name,
    ModuleOrigin Origin,
    DataType? Result,
    IReadOnlyList<ArgumentSummary> Arguments,
    int? ResultLength,
    int? AlternateReturns)
{
    /// <summary>Gives a procedure a module shows as its project's summary writes it.</summary>
    /// <param name="procedure">The procedure.</param>
    /// <returns>Its summary.</returns>
    public static ModuleProcedureSummary From(ModuleProcedure procedure)
    {
        ArgumentNullException.ThrowIfNull(procedure);
        var called = procedure.Interface;
        return new ModuleProcedureSummary(
            procedure.Name,
            procedure.Origin,
            called.ResultType,
            [.. called.Arguments.Select(argument => new ArgumentSummary(argument.Name, argument.Kind, argument.Type, argument.Rank, argument.Uses, argument.Shape))],
            procedure.ResultLength,
            called.AlternateReturns > 0 ? called.AlternateReturns : null);
    }

    /// <summary>Gives the procedure as a unit that uses its module is told of it.</summary>
    /// <returns>The procedure, called as it was translated.</returns>
    public ModuleProcedure ToProcedure() => new(
        Name,
        Origin,
        new ProcedureInterface(Origin.Name, Result, [.. Arguments.Select(argument => argument.ToDummyArgument())], 0) { AlternateReturns = AlternateReturns ?? 0 },
        ResultLength);
}
