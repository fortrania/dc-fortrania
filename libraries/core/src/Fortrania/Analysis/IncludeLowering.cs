using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Writes each <c>INCLUDE</c> of a file that holds statements that do
/// something as those statements, where it stands: in the body of a unit,
/// in the arm of a block <c>IF</c> or in a loop. It is done before the
/// names of the unit are gathered, so that nothing after it knows the
/// statements came from another file.
/// </summary>
/// <remarks>
/// A file of declarations alone is left to its <c>INCLUDE</c>, which the
/// rest takes as the declarations of several units kept in one place. A
/// file is read with its blocks closed within it, so what is written in
/// its place is whole statements and whole blocks.
/// </remarks>
internal static class IncludeLowering
{
    // Deeper than any program nests them, and taken to be a file that
    // includes itself.
    private const int MaximumDepth = 16;

    /// <summary>Gives a unit with the files of statements it includes written where they are included, or the unit itself where it includes none.</summary>
    /// <param name="unit">The unit as it was parsed.</param>
    /// <param name="resolveInclude">Gives the file an <c>INCLUDE</c> names, or <see langword="null"/> when there is none.</param>
    /// <exception cref="FortranAnalysisException">A file includes itself, by however many others.</exception>
    public static ProgramUnit Lower(ProgramUnit unit, Func<string, IncludeFile?> resolveInclude)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(resolveInclude);
        var hasLowered = false;
        var body = Lower(unit.Body, resolveInclude, depth: 0, ref hasLowered);
        return hasLowered ? unit with { Body = body } : unit;
    }

    private static List<Construct> Lower(IReadOnlyList<Construct> body, Func<string, IncludeFile?> resolveInclude, int depth, ref bool hasLowered)
    {
        var lowered = new List<Construct>();
        foreach (var construct in body)
        {
            switch (construct)
            {
                // A file that is not found is left for whoever gathers the
                // names to say so, where the statement stands.
                case Construct.Simple { Statement: { Statement: Statement.Include include } parsed }
                    when resolveInclude(include.FileName) is { } file && !file.Body.All(IsDeclaring):
                    if (depth == MaximumDepth)
                    {
                        throw new SourceLocation(parsed.Source.Line, null).Error(
                            $"Include files are nested more than {MaximumDepth} deep, which is taken to be a file that includes itself.");
                    }

                    hasLowered = true;
                    lowered.AddRange(Lower(file.Body, resolveInclude, depth + 1, ref hasLowered));
                    break;
                case Construct.If block:
                    var branches = new List<IfBranch>();
                    foreach (var branch in block.Branches)
                    {
                        branches.Add(branch with { Body = Lower(branch.Body, resolveInclude, depth, ref hasLowered) });
                    }

                    lowered.Add(block with { Branches = branches });
                    break;
                case Construct.Loop loop:
                    lowered.Add(loop with { Body = Lower(loop.Body, resolveInclude, depth, ref hasLowered) });
                    break;
                default:
                    lowered.Add(construct);
                    break;
            }
        }

        return lowered;
    }

    // Whether a statement of a file only declares, as the files of
    // declarations several units share do.
    private static bool IsDeclaring(Construct construct) => construct is Construct.Simple
    {
        Statement.Statement: Statement.TypeDeclaration or Statement.Dimension or Statement.Parameter or Statement.ImplicitNone or Statement.Implicit
            or Statement.Common or Statement.Save or Statement.External or Statement.Intrinsic or Statement.Equivalence or Statement.Include
            or Statement.Interface or Statement.Generic or Statement.Data,
    };
}
