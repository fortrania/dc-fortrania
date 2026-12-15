using System.Globalization;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Gives each allocatable array of a program unit the bounds it is
/// declared without: variables made for them, which <c>ALLOCATE</c> sets.
/// With them it is an array like any other whose bounds are known only as
/// the program runs, and everything that works out where an element lies
/// takes it as it is.
/// </summary>
/// <remarks>
/// A lower bound has a variable only where some <c>ALLOCATE</c> of the
/// array writes one; otherwise it is one, as it is for most arrays, and
/// is written as the number. The bounds of an array that is kept between
/// calls are kept with it.
/// </remarks>
internal static class AllocatableLowering
{
    /// <summary>Gives a unit with the bounds of its allocatable arrays as variables, or the unit itself where it has none.</summary>
    /// <param name="unit">The unit, as it was parsed.</param>
    /// <exception cref="FortranAnalysisException">An allocatable array is of a kind not handled yet, or an <c>ALLOCATE</c> does not fit what it names.</exception>
    public static ProgramUnit Lower(ProgramUnit unit)
    {
        var ranks = FindAllocatables(unit);
        var withLower = FindLowerBounds(unit, ranks);

        // The storage of a common block is laid out once for every unit
        // that names it, and the language has no array there whose size
        // changes.
        foreach (var parsed in unit.Body.OfType<Construct.Simple>().Select(simple => simple.Statement))
        {
            if (parsed.Statement is Statement.Common common
                && common.Blocks.SelectMany(block => block.Entities).FirstOrDefault(entity => ranks.ContainsKey(entity.Name)) is { } named)
            {
                throw new SourceLocation(parsed.Source.Line, null).Error($"{named.Name} is an allocatable array and is named in a common block, which the language does not allow.");
            }
        }

        if (ranks.Count == 0)
        {
            return unit;
        }

        var taken = unit.Body.SelectMany(NameWalker.NamesIn).ToHashSet(StringComparer.Ordinal);
        var saved = unit.Body
            .Select(construct => (construct as Construct.Simple)?.Statement.Statement)
            .OfType<Statement.Save>()
            .SelectMany(save => save.Names)
            .ToHashSet(StringComparer.Ordinal);
        var body = new List<Construct>();
        foreach (var construct in unit.Body)
        {
            if (construct is not Construct.Simple { Statement: { Statement: Statement.TypeDeclaration { IsAllocatable: true } declaration } parsed } simple)
            {
                body.Add(construct);
                continue;
            }

            var made = new List<DeclaredEntity>();
            var madeKept = new List<DeclaredEntity>();
            var entities = declaration.Entities.Select(entity =>
            {
                var bounds = declaration.IsSaved || saved.Contains(entity.Name) ? madeKept : made;
                return entity with
                {
                    Dimensions =
                    [
                        .. entity.Dimensions.Select((_, index) => new DimensionBound(
                            withLower.Contains((entity.Name, index)) ? MakeBound(entity.Name, "LB", index, taken, bounds) : null,
                            MakeBound(entity.Name, "UB", index, taken, bounds))),
                    ],
                };
            }).ToList();
            body.Add(simple with { Statement = parsed with { Statement = declaration with { Entities = entities } } });
            foreach (var (bounds, isKept) in new[] { (made, false), (madeKept, true) }.Where(group => group.Item1.Count > 0))
            {
                body.Add(new Construct.Simple(parsed with { Statement = new Statement.TypeDeclaration(new TypeSpecification(DataType.Integer, null), bounds) { IsSaved = isKept } }));
            }
        }

        return unit with { Body = body };
    }

    // Each allocatable array of the unit, and how many dimensions it has.
    private static Dictionary<string, int> FindAllocatables(ProgramUnit unit)
    {
        var arguments = unit.Header?.Statement switch
        {
            Statement.Subroutine subroutine => subroutine.Parameters,
            Statement.Function function => function.Parameters,
            _ => [],
        };
        var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var construct in unit.Body)
        {
            if (construct is not Construct.Simple { Statement: var parsed })
            {
                continue;
            }

            var at = new SourceLocation(parsed.Source.Line, null);
            var declaration = parsed.Statement as Statement.TypeDeclaration;
            var entities = parsed.Statement switch
            {
                Statement.TypeDeclaration typed => typed.Entities,
                Statement.Dimension dimension => dimension.Entities,
                _ => [],
            };
            foreach (var entity in entities)
            {
                var isDeferred = entity.Dimensions.Any(bound => bound.IsDeferred);
                if (declaration is not { IsAllocatable: true })
                {
                    if (isDeferred)
                    {
                        throw at.Error($"{entity.Name} has a colon for a dimension and is not declared ALLOCATABLE; an array that takes its shape from elsewhere is not translated yet.");
                    }

                    continue;
                }

                if (!isDeferred || !entity.Dimensions.All(bound => bound.IsDeferred))
                {
                    throw at.Error($"{entity.Name} is declared ALLOCATABLE, and each dimension of such an array is a colon; one that is no array is not translated yet.");
                }

                if (GetRefusal(unit, arguments.Contains(entity.Name)) is { } refused)
                {
                    throw at.Error($"{entity.Name} is an allocatable array {refused}, which is not translated yet.");
                }

                ranks.Add(entity.Name, entity.Dimensions.Count);
            }
        }

        return ranks;
    }

    // What kind of allocatable array a declaration makes that is not
    // handled yet, in words that follow "an allocatable array", or nothing.
    private static string? GetRefusal(ProgramUnit unit, bool isArgument)
    {
        if (unit.Header?.Statement is Statement.Module)
        {
            return "of a module";
        }

        return isArgument ? "that is an argument" : null;
    }

    // The dimensions that some ALLOCATE of the unit gives a lower bound,
    // each by its array and its place counted from zero; and every
    // ALLOCATE and DEALLOCATE held against what it names on the way.
    private static HashSet<(string Name, int Dimension)> FindLowerBounds(ProgramUnit unit, Dictionary<string, int> ranks)
    {
        var withLower = new HashSet<(string, int)>();
        void Look(Statement statement, SourceLocation at)
        {
            switch (statement)
            {
                case Statement.LogicalIf guarded:
                    Look(guarded.Body, at);
                    break;
                case Statement.Allocate allocate:
                    foreach (var array in allocate.Arrays)
                    {
                        if (GetRank(array.Name, "allocated", at) != array.Bounds.Count)
                        {
                            throw at.Error($"{array.Name} has {ranks[array.Name]} dimension(s) and is allocated with {array.Bounds.Count}.");
                        }

                        withLower.UnionWith(array.Bounds.Index().Where(bound => bound.Item.Lower is not null).Select(bound => (array.Name, bound.Index)));
                    }

                    break;
                case Statement.Deallocate deallocate:
                    foreach (var name in deallocate.Names)
                    {
                        GetRank(name, "deallocated", at);
                    }

                    break;
            }
        }

        int GetRank(string name, string done, SourceLocation at) => ranks.TryGetValue(name, out var rank)
            ? rank
            : throw at.Error($"{name} is {done} and is not declared an allocatable array.");

        SyntaxRewriter.Rewrite(unit.Body, parsed =>
        {
            Look(parsed.Statement, new SourceLocation(parsed.Source.Line, null));
            return parsed;
        });
        return withLower;
    }

    // A variable for one bound of an array, under a name no name of the
    // unit is, noted as made.
    private static Expression.Name MakeBound(string array, string which, int index, HashSet<string> taken, List<DeclaredEntity> made)
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"{array}_{which}{index + 1}");
        while (!taken.Add(name))
        {
            name += "_";
        }

        made.Add(new DeclaredEntity(name, [], null));
        return new Expression.Name(name);
    }
}
