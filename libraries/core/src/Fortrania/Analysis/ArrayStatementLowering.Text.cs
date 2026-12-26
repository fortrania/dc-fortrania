using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// Text joined of pieces whose lengths together are known only as the
/// program runs: joined before the statement that has it, in memory taken
/// for it as long as the pieces then are, which the statement reads and
/// which is given back after.
/// </content>
/// <remarks>
/// A value joined anywhere but straight into the variable it is assigned
/// to needs a place to lie. Where every piece has a length known when
/// translating, the method keeps such a place for its whole run. A piece
/// of the length a caller gives, a dummy argument declared <c>*(*)</c>, has
/// none, so the place is taken where the statement is: the length is
/// measured first, which joins nothing, and the memory is a temporary
/// array of one element of that length.
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    private static readonly string[] JumpKeywords = ["END", "ERR", "EOR"];

    // The lengths of the temporary arrays of text, each a variable made
    // for it, by the array's name.
    private readonly Dictionary<string, Expression> _textLengths = new(StringComparer.Ordinal);

    // Whether an expression is text joined of pieces with no limit to its
    // length known when translating: the one kind of value the method has
    // no place for. One with an array among its pieces is as many values
    // as the array has elements, and is not taken here.
    private bool IsOpenText(Expression expression) =>
        expression is Expression.Binary { Operator: BinaryOperator.Concatenate } && !IsBounded(expression) && !HasArray(expression);

    // Whether the length of a character value has a limit known when
    // translating: what the emitter asks before it keeps a place for one,
    // answered the same way.
    private bool IsBounded(Expression expression)
    {
        bool IsKnown(Expression? value) => value is not null && _constants.TryEvaluate(value, 0) is Constant.Integer;
        bool IsDeclaredBounded(Symbol? symbol) => symbol?.Type is { } type && type.Length switch
        {
            null => true,
            { IsAssumed: true } => false,
            var length => IsKnown(length.Value),
        };

        switch (expression)
        {
            case Expression.Parenthesized parenthesized:
                return IsBounded(parenthesized.Inner);
            case Expression.Binary { Operator: BinaryOperator.Concatenate } joined:
                return IsBounded(joined.Left) && IsBounded(joined.Right);
            case Expression.Literal:
                return true;
            case Expression.Substring substring:
                return IsKnown(substring.Last) || IsBounded(substring.Target);
            case Expression.Name name:
                return _table.Find(name.Identifier) is { Kind: SymbolKind.Constant } || IsDeclaredBounded(_table.Find(name.Identifier));
            case Expression.Reference reference when IsIntrinsic(reference.Identifier):
                // TRIM and its like give no more than they are given, and
                // the rest of what the language supplies one character.
                return reference.Identifier is not ("TRIM" or "ADJUSTL" or "ADJUSTR") || IsBounded(reference.Arguments[0]);
            case Expression.Reference reference:
                return IsDeclaredBounded(_table.Find(reference.Identifier));
            default:
                return false;
        }
    }

    // Whether a statement has such text anywhere but as the whole of what
    // it assigns, which is joined where it is stored and needs no place.
    private bool HasOpenText(Statement statement)
    {
        var found = false;
        Expression Look(Expression expression) =>
            SyntaxRewriter.Rewrite(expression, part => (found |= IsOpenText(part)) ? part : null);
        switch (statement)
        {
            case Statement.Assignment assignment when IsOpenText(assignment.Value):
                RewriteJoined(assignment.Value, Look);
                Look(assignment.Target);
                return found;

            // The statement of a logical IF is asked by itself, so that
            // one that assigns such text and no more stays as it is.
            case Statement.LogicalIf test:
                Look(test.Condition);
                return found || HasOpenText(test.Body);
            default:
                SyntaxRewriter.Rewrite(statement, Look);
                return found;
        }
    }

    // Text joined of pieces with each piece given again by a function, and
    // the joining itself left as it is.
    private static Expression RewriteJoined(Expression joined, Func<Expression, Expression> rewrite) => joined switch
    {
        Expression.Binary { Operator: BinaryOperator.Concatenate } binary =>
            binary with { Left = RewriteJoined(binary.Left, rewrite), Right = RewriteJoined(binary.Right, rewrite) },
        Expression.Parenthesized { Inner: Expression.Binary { Operator: BinaryOperator.Concatenate } } parenthesized =>
            parenthesized with { Inner = RewriteJoined(parenthesized.Inner, rewrite) },
        _ => rewrite(joined),
    };

    // A statement with each such text joined before it, into memory the
    // statement then reads. The memory is given back after the statement;
    // where the statement may jump, a test or what a loop counts by, the
    // value the text is part of is kept in a variable first and the
    // memory given back before the statement, so that no path leaves with
    // it taken.
    private Statement HoistOpenText(Statement statement, List<Construct> hoisted, HashSet<string> varying, SourceLocation at, SourceStatement plain)
    {
        if (!HasOpenText(statement))
        {
            return statement;
        }

        // An input or output statement jumps once it has run where it
        // names a label, and a call where it gives labels to return to:
        // the memory would stay taken on that path.
        var isJumping = statement switch
        {
            Statement.Call call => call.ReturnLabels.Count > 0,
            Statement.Read read => HasJump(read.Controls),
            Statement.Write write => HasJump(write.Controls),
            Statement.Open open => HasJump(open.Controls),
            Statement.Close close => HasJump(close.Controls),
            Statement.Inquire inquire => HasJump(inquire.Controls),
            Statement.Rewind rewind => HasJump(rewind.Controls),
            Statement.Backspace backspace => HasJump(backspace.Controls),
            Statement.EndFile endFile => HasJump(endFile.Controls),
            _ => false,
        };
        if (isJumping)
        {
            throw at.Error("Text joined of pieces whose length is known only as the program runs is in a statement that names a label to go on at, which is not handled yet; join it into a variable first.");
        }

        _hasLowered = true;
        void Add(Statement added) => hoisted.Add(new Construct.Simple(new ParsedStatement(added, plain)));
        Expression? Replace(Expression expression)
        {
            if (!IsOpenText(expression))
            {
                return null;
            }

            if (NameWalker.NamesIn(expression).FirstOrDefault(varying.Contains) is { } varied)
            {
                throw at.Error($"Text joined in a list has {varied} in it, which an implied DO there varies, and a length known only as the program runs; that is not handled yet.");
            }

            // What stands inside it first, so that it is joined of values.
            var joined = RewriteJoined(expression, piece => SyntaxRewriter.Rewrite(piece, Replace));
            var name = MakeName("T", DataType.Character, isTemporary: true);
            _releasedAfter.Add(name);
            var place = new Expression.Reference(name, [One]);
            Add(MeasureText(name, joined, at));
            Add(new Statement.TakeTemporary(name, One));
            Add(new Statement.Assignment(place, joined));
            return place;
        }

        Expression Rewrite(Expression expression) => SyntaxRewriter.Rewrite(expression, Replace);
        return statement switch
        {
            Statement.Assignment assignment when IsOpenText(assignment.Value) =>
                assignment with { Target = Rewrite(assignment.Target), Value = RewriteJoined(assignment.Value, Rewrite) },

            // What a logical IF holds has none by now but as the whole of
            // what it assigns: one with more became a block before this.
            Statement.LogicalIf held => held with { Condition = Rewrite(held.Condition) },
            _ => SyntaxRewriter.Rewrite(statement, Rewrite),
        };
    }

    // A statement that may jump, a test or what a loop counts by, with
    // the memory taken for it given back before it and not after, so
    // that no path leaves with it taken: each value that reads such
    // memory is kept in a variable first.
    private Statement ReleaseBeforeJump(Statement statement, int releasedFrom, List<Construct> hoisted, SourceLocation at, SourceStatement plain)
    {
        var taken = _releasedAfter.Skip(releasedFrom).ToList();
        if (taken.Count == 0)
        {
            return statement;
        }

        void Add(Statement added) => hoisted.Add(new Construct.Simple(new ParsedStatement(added, plain)));
        Expression Keep(Expression tested)
        {
            if (!NameWalker.NamesIn(tested).Any(taken.Contains))
            {
                return tested;
            }

            var kept = new Expression.Name(MakeName("T", ResolveType(tested, at)));
            Add(new Statement.Assignment(kept, tested));
            return kept;
        }

        Statement? tests = statement switch
        {
            Statement.LogicalIf test => test with { Condition = Keep(test.Condition) },
            Statement.BlockIf block => block with { Condition = Keep(block.Condition) },
            Statement.ArithmeticIf branch => branch with { Value = Keep(branch.Value) },
            Statement.ComputedGoTo jump => jump with { Selector = Keep(jump.Selector) },
            Statement.Do loop => loop with { First = Keep(loop.First), Last = Keep(loop.Last), Step = loop.Step is null ? null : Keep(loop.Step) },
            _ => null,
        };
        if (tests is null)
        {
            return statement;
        }

        foreach (var release in Release(taken))
        {
            Add(release);
        }

        _releasedAfter.RemoveRange(releasedFrom, taken.Count);
        return tests;
    }

    // The statement that measures how long the elements of a temporary
    // array of text are to be, into a variable made for it: as long as
    // a value given, which LEN asks without working it out.
    private Statement.Assignment MeasureText(string name, Expression element, SourceLocation at)
    {
        RequireIntrinsic("LEN", "Text worked out in a statement", at);
        var length = new Expression.Name(MakeName("L", DataType.Integer));
        _textLengths[name] = length;
        return new Statement.Assignment(length, new Expression.Reference("LEN", [element]));
    }

    // The first element of an array as it stands in a statement.
    private static Expression.Reference ToFirstElement(ArrayOperand operand) =>
        new(operand.Symbol.Name, [.. operand.Subscripts.Select(subscript => subscript.First)]);

    // The values of an array written out are of one length, as the
    // language has it; where they are constants, that is seen here.
    private void RequireOneLength(IReadOnlyList<Expression> items, SourceLocation at)
    {
        var lengths = items
            .Select(item => (_constants.TryEvaluate(item, at.Line) as Constant.Character)?.Value.Length)
            .Where(length => length is not null)
            .Distinct()
            .ToList();
        if (lengths.Count > 1)
        {
            throw at.Error($"The values of an array written out are text of {lengths[0]} and of {lengths[1]} characters, and the language has them all of one length.");
        }
    }

    private static bool HasJump(IReadOnlyList<IOControl> controls) =>
        controls.Any(control => control.Keyword is { } keyword && JumpKeywords.Contains(keyword, StringComparer.Ordinal));
}
