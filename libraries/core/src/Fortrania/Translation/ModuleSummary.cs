using Fortrania.Analysis;

namespace Fortrania.Translation;

/// <summary>
/// A module of a summarized project, as a unit of another project that
/// uses it has to know it: what a <c>USE</c> of it brings in. A project
/// that is read from its summary shows its modules so, as one translated
/// in the same run shows them from its sources.
/// </summary>
/// <param name="Name">The module's name, in upper case.</param>
/// <param name="Constants">Its named constants, in the order it declares them.</param>
/// <param name="Procedures">The procedures it shows: its own, and those it uses of other modules.</param>
/// <param name="Generics">The names it shows that stand for several procedures each.</param>
internal sealed record ModuleSummary(
    string Name,
    IReadOnlyList<ModuleConstantSummary> Constants,
    IReadOnlyList<ModuleProcedureSummary> Procedures,
    IReadOnlyList<ModuleGenericSummary> Generics)
{
    /// <summary>Gives what a module shows as its project's summary writes it.</summary>
    /// <param name="module">What the module shows.</param>
    /// <returns>Its summary.</returns>
    public static ModuleSummary From(ModuleExports module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return new ModuleSummary(
            module.Name,
            [.. module.Constants.Select(ModuleConstantSummary.From)],
            [.. module.Procedures.Select(ModuleProcedureSummary.From)],
            [.. module.Generics.Select(generic => new ModuleGenericSummary(generic.Name, [.. generic.Specifics.Select(ModuleProcedureSummary.From)]))]);
    }

    /// <summary>Gives what the module shows to a unit that uses it.</summary>
    /// <param name="owner">The class the module is written into, with its namespace, as the summary's source names it.</param>
    /// <returns>What the module shows.</returns>
    public ModuleExports ToExports(string owner) =>
        new(Name, owner, [.. Constants.Select(constant => constant.ToConstant())])
        {
            Procedures = [.. Procedures.Select(procedure => procedure.ToProcedure())],
            Generics = [.. Generics.Select(generic => new ModuleGeneric(generic.Name, [.. generic.Specifics.Select(specific => specific.ToProcedure())]))],
        };
}
