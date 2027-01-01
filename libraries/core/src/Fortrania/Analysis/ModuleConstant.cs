using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>A named constant a module shows to the units that use it.</summary>
/// <param name="Name">Its name, in upper case.</param>
/// <param name="Value">Its value.</param>
/// <param name="Length">For text, how many characters it is declared to have; nothing for any other.</param>
internal sealed record ModuleConstant(string Name, Constant Value, int? Length = null)
{
    /// <summary>
    /// Gets the module that declares the constant, and its name there,
    /// where the module shows one it brought in from another; nothing for
    /// one of its own. Two names for one constant are one entity, as the
    /// language has it, and two equal constants of two modules are two.
    /// </summary>
    public ModuleOrigin? Origin { get; init; }

    /// <summary>
    /// Gets the expression the value was worked out of, as a program
    /// might have written it, for the note beside the value where the
    /// module's class declares it; nothing for a constant written
    /// outright, for one brought in from another module, and for one read
    /// back from a translation's summary, which declares nothing.
    /// </summary>
    public string? WorkedOutOf { get; init; }

    /// <summary>Gets the type of the constant.</summary>
    public DataType Type => Value.Type;
}
