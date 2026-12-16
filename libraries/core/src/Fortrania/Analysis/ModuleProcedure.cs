using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// A procedure a module shows to the units that use it: one of its own,
/// or one it uses of another module, which it shows in its turn.
/// </summary>
/// <param name="Name">The name the module shows it under, in upper case.</param>
/// <param name="Origin">The module that has the procedure, and its name there.</param>
/// <param name="Interface">How it is called, under its name in the module that has it.</param>
/// <param name="ResultLength">How many characters the text it gives has, where it is a function that gives text, which a unit that calls it declares it with; nothing for any other.</param>
internal sealed record ModuleProcedure(string Name, ModuleOrigin Origin, ProcedureInterface Interface, int? ResultLength = null);
