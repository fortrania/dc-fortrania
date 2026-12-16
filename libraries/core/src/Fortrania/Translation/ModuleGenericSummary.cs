namespace Fortrania.Translation;

/// <summary>A name a module of a summarized project shows that stands for several procedures.</summary>
/// <param name="Name">The name the module shows them under, in upper case.</param>
/// <param name="Specifics">The procedures it stands for, in the order the module names them.</param>
internal sealed record ModuleGenericSummary(string Name, IReadOnlyList<ModuleProcedureSummary> Specifics);
