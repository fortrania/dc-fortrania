using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// WHERE: assignments over arrays that store only the elements a mask
/// holds for, and after ELSEWHERE those no mask before it held for. Each
/// is the loops of the assignment with a test around what is stored, so
/// that nothing is worked out for an element the masks leave out.
/// </content>
/// <remarks>
/// The language has a mask worked out once, where it is reached, before
/// anything it governs is stored. Where no assignment of the block stores
/// to what a mask reads, that is the same as asking the mask at each
/// turn, which is what is written. Where one may, each mask is kept in a
/// temporary array where it is reached and read from there, in the order
/// the elements lie.
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    // A WHERE that holds its assignment: a block of one.
    private List<Construct> LowerWhere(Statement.WhereStatement held, SourceStatement first, SourceStatement source)
    {
        var plain = ToPlain(source);
        IReadOnlyList<Construct> body = [new Construct.Simple(new ParsedStatement(held.Body, plain))];
        return LowerWhere([(new ParsedStatement(new Statement.WhereConstruct(held.Mask), source), body)], first);
    }

    // A block WHERE, with what follows each ELSEWHERE it has.
    private List<Construct> LowerWhere(Construct.If block) =>
        LowerWhere([.. block.Branches.Select(branch => (branch.Header, branch.Body))], block.Branches[0].Header.Source);

    private List<Construct> LowerWhere(IReadOnlyList<(ParsedStatement Header, IReadOnlyList<Construct> Body)> branches, SourceStatement first)
    {
        _hasLowered = true;
        var at = new SourceLocation(first.Line, null);
        var plain = ToPlain(first);
        var assignments = branches.Select(branch => branch.Body.Select(construct => ToMaskedAssignment(construct, at)).ToList()).ToList();

        // The masks are kept where an assignment stores to what one of
        // them reads, or to what shares storage with something one reads.
        var read = branches.SelectMany(branch => NameWalker.NamesIn(branch.Header.Statement)).ToHashSet(StringComparer.Ordinal);
        var stored = assignments.SelectMany(part => part).Select(assignment => GetStoredName(assignment.Statement, at)).ToList();
        var isKept = stored.Exists(read.Contains)
            || (read.Overlaps(_equivalenced) && stored.Exists(_equivalenced.Contains));

        var lowered = new List<Construct>();
        var temporaries = new List<string>();
        var place = isKept ? new Expression.Name(MakeName("I", DataType.Integer)) : null;

        // What the masks before a branch come to: that none of them held.
        Expression? noneBefore = null;
        var masks = new List<Expression>();
        for (var index = 0; index < branches.Count; index++)
        {
            // What a mask has worked out before it, a function over
            // arrays, is worked out where the mask is reached. The first
            // had it done with the statement that opens the block.
            var header = index == 0 ? branches[index].Header : Hoist(branches[index].Header, lowered);

            // What that took is read by every assignment the mask
            // governs, and is given back with the block's own.
            temporaries.AddRange(_releasedAfter);
            _releasedAfter.Clear();
            var mask = header.Statement switch
            {
                Statement.WhereConstruct opening => opening.Mask,
                Statement.ElseWhere { Mask: var own } => own,
                _ => throw at.Error("A WHERE is opened by WHERE and goes on by ELSEWHERE."),
            };

            // Asked at each turn, a mask is the expression itself; kept,
            // it is the element of its temporary array at the turn's place.
            Expression? asked = mask;
            if (mask is not null)
            {
                masks.Add(mask);
                if (place is not null)
                {
                    asked = new Expression.Reference(WorkOut(mask, lowered, [], temporaries, at, plain), [place]);
                }
            }

            var condition = (noneBefore, asked) switch
            {
                (null, { } only) => only,
                ({ } before, null) => before,
                ({ } before, { } own) => new Expression.Binary(BinaryOperator.And, before, own),
                _ => throw at.Error("A WHERE has no mask."),
            };
            var masking = new Masking(condition, place, [.. masks]);
            foreach (var assignment in assignments[index])
            {
                // What a statement over arrays has worked out before it
                // is worked out before this one too, whatever the mask
                // says: a function over arrays takes the whole of its array.
                var hoisted = new List<Construct>();
                var simple = (Construct.Simple)HoistCalls(new Construct.Simple(LowerFunctions(assignment)), hoisted);
                lowered.AddRange(hoisted);
                var released = _releasedAfter.ToList();
                _releasedAfter.Clear();
                lowered.AddRange(LowerLoops((Statement.Assignment)simple.Statement.Statement, simple.Statement.Source, simple.Statement.Source, masking));
                lowered.AddRange(Release(released).Select(Construct (statement) => new Construct.Simple(new ParsedStatement(statement, plain))));
            }

            if (asked is not null)
            {
                var not = new Expression.Unary(UnaryOperator.Not, new Expression.Parenthesized(asked));
                noneBefore = noneBefore is null ? not : new Expression.Binary(BinaryOperator.And, noneBefore, not);
            }
        }

        lowered.AddRange(Release(temporaries).Select(Construct (statement) => new Construct.Simple(new ParsedStatement(statement, plain))));
        if (lowered.Count == 0)
        {
            lowered.Add(new Construct.Simple(new ParsedStatement(new Statement.Continue(), plain)));
        }

        lowered[0] = ToFirst(lowered[0], first);
        return lowered;
    }

    // One statement of a WHERE, which the language has an assignment to
    // an array.
    private ParsedStatement ToMaskedAssignment(Construct construct, SourceLocation at) => construct switch
    {
        Construct.Simple { Statement: { Statement: Statement.Assignment assignment } parsed } when IsArray(assignment.Target) => parsed,
        Construct.Simple { Statement: { Statement: Statement.Assignment } parsed } =>
            throw new SourceLocation(parsed.Source.Line, null).Error("An assignment in a WHERE stores to an array, and this one stores a single value."),
        Construct.If { Branches: [{ Header.Statement: Statement.WhereConstruct }, ..] } inner =>
            throw new SourceLocation(inner.Branches[0].Header.Source.Line, null).Error("A WHERE inside another, of Fortran 95, is not handled yet."),
        Construct.Simple { Statement: var other } =>
            throw new SourceLocation(other.Source.Line, null).Error("A WHERE holds assignments to arrays and no other statement."),
        _ => throw at.Error("A WHERE holds assignments to arrays and no block."),
    };

    private string GetStoredName(Statement statement, SourceLocation at) =>
        (GetOperand(((Statement.Assignment)statement).Target, at) ?? throw at.Error("An array is expected on the left.")).Symbol.Name;

    // How an assignment over arrays is masked. The condition says whether
    // a turn stores: of arrays where the masks are asked at each turn, and
    // of single values where they were kept beforehand, each read at a
    // place the loops move on, which is then given. The masks themselves
    // are what the shape of what is stored to is set against.
    private sealed record Masking(Expression Condition, Expression.Name? Place, IReadOnlyList<Expression> Masks);
}
