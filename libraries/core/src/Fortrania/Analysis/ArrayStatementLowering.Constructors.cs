using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// An array written out that has an array among its values, or values
/// given once for each value of a variable, an implied <c>DO</c>. It is
/// worked out before the statement that has it, as the loops FORTRAN 77
/// writes, into a temporary array of as many elements as its values come
/// to; the statement names that array whole, as any other, and it is
/// given back after the statement has run. One of single values alone is
/// given its values one after another where it stands, as before.
/// </content>
/// <remarks>
/// How many elements it has is worked out from its values where that can
/// be said before any is: an array has as many as its shape, and an
/// implied <c>DO</c> as many as its turns times what one turn gives. Where
/// what one turn gives changes with the variable, <c>( ( J, J = 1, I ), I
/// = 1, N )</c>, the same loops are run once before, to count.
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    // Whether an array written out has a value that is no single one.
    private bool IsLoopedConstructor(Expression expression) =>
        expression is Expression.ArrayConstructor constructor && constructor.Items.Any(item => item is Expression.ImpliedDo || HasArray(item));

    // Such an array worked out before the statement that has it, into a
    // temporary array the statement then names.
    private Expression.Name HoistConstructor(Expression.ArrayConstructor constructor, List<Construct> hoisted, SourceLocation at, SourceStatement plain)
    {
        _hasLowered = true;
        var temporaries = new List<string>();
        var first = ToFirstElement(constructor, at);
        var type = ResolveType(first, at);
        var items = Scope(constructor.Items);

        // How many elements: said at once, or counted by the loops.
        var before = new List<Statement>();
        var count = TryCount(items, at);
        if (count is null)
        {
            var counted = new Expression.Name(MakeName("I", DataType.Integer));
            hoisted.Add(ToSimple(new Statement.Assignment(counted, Zero), plain));
            hoisted.AddRange(Loop(items, temporaries, at, plain, isCounting: true, value => [ToSimple(new Statement.Assignment(counted, Add(counted, value)), plain)]));
            count = counted;
        }

        var result = TakeTemporary(type, [count], "An array constructor", before, temporaries, at, first);
        var place = new Expression.Name(MakeName("I", DataType.Integer));
        hoisted.AddRange(before.Select(statement => ToSimple(statement, plain)));
        hoisted.Add(ToSimple(new Statement.Assignment(place, Zero), plain));
        hoisted.AddRange(Loop(items, temporaries, at, plain, isCounting: false, value =>
        [
            ToSimple(new Statement.Assignment(place, Add(place, One)), plain),
            ToSimple(new Statement.Assignment(new Expression.Reference(result.Symbol.Name, [place]), value), plain),
        ]));

        _releasedAfter.AddRange(temporaries);
        return new Expression.Name(result.Symbol.Name);
    }

    // Values with each array written out among them as its own values
    // in its place, which is what it gives there, an implied DO's too.
    private static List<Expression> Flatten(IReadOnlyList<Expression> items) =>
        [
            .. items.SelectMany(IEnumerable<Expression> (item) => item switch
            {
                Expression.ArrayConstructor inner => Flatten(inner.Items),
                Expression.ImpliedDo loop => [loop with { Items = Flatten(loop.Items) }],
                _ => [item],
            }),
        ];

    // What is worked out before a statement is worked out once. Inside
    // an implied DO it would be another value at each turn where it is
    // given the variable, so that is refused.
    private void RequireNothingHoistedInTurns(IReadOnlyList<Expression> items, IReadOnlyList<string> variables, SourceLocation at)
    {
        foreach (var item in items)
        {
            if (item is Expression.ImpliedDo loop)
            {
                RequireNothingHoistedInTurns(loop.Items, [.. variables, loop.Variable], at);
                continue;
            }

            if (variables.Count == 0)
            {
                continue;
            }

            SyntaxRewriter.Rewrite(item, part =>
                IsHoisted(part) && NameWalker.NamesIn(part).FirstOrDefault(variables.Contains) is { } varied
                    ? throw at.Error($"What is worked out before a statement stands among the values of an implied DO and is given {varied}, which the implied DO varies; that is not handled yet.")
                    : null);
        }
    }

    // Values with the variable of each implied DO among them written as
    // a variable made for it: the language gives it one of its own,
    // whatever the unit has under the name, and the unit's keeps its value.
    private List<Expression> Scope(IReadOnlyList<Expression> items) =>
        [
            .. items.Select(item =>
            {
                if (item is not Expression.ImpliedDo loop)
                {
                    return item;
                }

                var made = MakeName("I", DataType.Integer);
                return (Expression)(loop with
                {
                    Items = Scope([.. loop.Items.Select(value => ImpliedDoValues.Substitute(value, loop.Variable, new Expression.Name(made)))]),
                    Variable = made,
                });
            }),
        ];

    // How many elements values come to, where that is the same whatever
    // the variables of the implied DOs among them are; nothing where one
    // turn of a loop gives another number than the next.
    private Expression? TryCount(IReadOnlyList<Expression> items, SourceLocation at)
    {
        Expression? total = null;
        foreach (var item in items)
        {
            Expression? count;
            if (item is Expression.ImpliedDo loop)
            {
                var inner = TryCount(loop.Items, at);
                if (inner is null || NameWalker.NamesIn(inner).Contains(loop.Variable))
                {
                    return null;
                }

                var turns = GetTurns(loop, at);
                count = inner is Expression.Literal { Text: "1" } ? turns : new Expression.Binary(BinaryOperator.Multiply, turns, inner);
            }
            else if (HasArray(item))
            {
                count = GetShaping(item, at).Subscripts
                    .Where(subscript => subscript.IsAxis)
                    .Select(subscript => GetCount(subscript, at))
                    .Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent));
            }
            else
            {
                count = One;
            }

            total = total is null ? count : Add(total, count);
        }

        return total ?? Zero;
    }

    // How many turns an implied DO makes, and none where its last value
    // lies before its first.
    private Expression GetTurns(Expression.ImpliedDo loop, SourceLocation at)
    {
        // A number, where the values the variable takes are known when
        // translating.
        var step = loop.Step ?? One;
        var apart = ToLinear(loop.Last, at).Subtract(ToLinear(loop.First, at));
        if (apart.IsConstant && ToLinear(step, at) is { IsConstant: true, Constant: not 0 } by)
        {
            return ToNumber(Math.Max((apart.Constant + by.Constant) / by.Constant, 0));
        }

        var span = loop.Step is null
            ? Add(Subtract(loop.Last, loop.First), One)
            : (Expression)new Expression.Binary(BinaryOperator.Divide, Add(Subtract(loop.Last, loop.First), step), step);
        return new Expression.Reference("MAX", [span, Zero]);
    }

    // The array that gives a value among those of an array written out
    // its shape. One written out inside another, or what a function that
    // gives an array gives, is a temporary array by now.
    private ArrayOperand GetShaping(Expression item, SourceLocation at) =>
        (FindArrayExpression(item) is { } found ? GetOperand(found, at) : null)
        ?? throw at.Error("An array among the values of an array constructor has no shape that is known.");

    // The loops that go through values in the order they are written, an
    // array's elements in the order they lie, and at each single value do
    // what is asked with it. Where they only count, an array is counted
    // by its shape and not gone through.
    private List<Construct> Loop(
        IReadOnlyList<Expression> items,
        List<string> temporaries,
        SourceLocation at,
        SourceStatement plain,
        bool isCounting,
        Func<Expression, IReadOnlyList<Construct>> turn)
    {
        var constructs = new List<Construct>();
        foreach (var item in items)
        {
            if (item is Expression.ImpliedDo loop)
            {
                constructs.Add(new Construct.Loop(
                    new ParsedStatement(new Statement.Do(null, loop.Variable, loop.First, loop.Last, loop.Step), plain),
                    Loop(loop.Items, temporaries, at, plain, isCounting, turn),
                    new ParsedStatement(new Statement.EndDo(), plain)));
            }
            else if (!HasArray(item))
            {
                constructs.AddRange(turn(isCounting ? One : item));
            }
            else if (isCounting)
            {
                constructs.AddRange(turn(TryCount([item], at) ?? One));
            }
            else
            {
                // Its element at each turn of the loops over its shape,
                // the first dimension innermost; what it reads once is
                // read before them, where the loops it stands in have it.
                var shaping = GetShaping(item, at);
                var (loops, _) = MakeLoops(shaping);
                var prelude = new List<Statement>();
                var context = new Context(shaping, loops, prelude, at) { IsStored = false };
                var element = ToElement(item, context);
                temporaries.AddRange(context.Temporaries);
                constructs.AddRange(prelude.Select(statement => ToSimple(statement, plain)));
                IReadOnlyList<Construct> body = [.. turn(element)];
                constructs.Add(Nest(loops, body, plain));
            }
        }

        return constructs;
    }
}
