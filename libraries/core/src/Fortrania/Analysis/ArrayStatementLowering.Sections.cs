using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <content>
/// A section of an array given to a procedure of the program's. A
/// procedure of FORTRAN 77 takes an array as the address of its first
/// element and reads on from there, so a section whose elements lie one
/// after another is passed as its first element, and nothing is copied.
/// Any other is copied into a temporary array before the call, which
/// the procedure is given, and copied back after it, as the reference
/// compiler does.
/// </content>
internal sealed partial class ArrayStatementLowering
{
    // The procedures the language supplies that are given an array
    // with its size, which the emitter writes: a section given to one is
    // left as it is written.
    private static readonly HashSet<string> SizedSubroutines = new(StringComparer.Ordinal) { "RANDOM_NUMBER", "RANDOM_SEED" };

    // A construct with each section given to a procedure of the
    // program's, whose elements lie together, written as its first
    // element. It is done before anything else looks at the statement,
    // so that such an argument is nowhere taken for an array the
    // statement runs over.
    private Construct PassSections(Construct construct) => construct switch
    {
        Construct.Simple simple => simple with { Statement = PassSections(simple.Statement) },
        Construct.If block => block with { Branches = [.. block.Branches.Select(branch => branch with { Header = PassSections(branch.Header) })] },
        Construct.Loop loop => loop with { Header = PassSections(loop.Header) },
        _ => construct,
    };

    private ParsedStatement PassSections(ParsedStatement parsed)
    {
        var at = new SourceLocation(parsed.Source.Line, null);
        var hasPassed = false;
        Expression Pass(Expression argument)
        {
            var given = argument is Expression.NamedArgument named ? named.Value : argument;
            var passed = PassTogether(given, at);
            if (ReferenceEquals(passed, given))
            {
                return argument;
            }

            hasPassed = true;
            return argument is Expression.NamedArgument byName ? byName with { Value = passed } : passed;
        }

        Expression? Replace(Expression part) =>
            part is Expression.Reference call && IsFunctionOfTheProgram(call.Identifier)
                ? call with { Arguments = [.. call.Arguments.Select(argument => Pass(SyntaxRewriter.Rewrite(argument, Replace)))] }
                : null;

        Statement PassCall(Statement statement) =>
            statement is Statement.Call call && IsGivenAddresses(call.Name)
                ? call with { Arguments = [.. call.Arguments.Select(Pass)] }
                : statement;

        var rewritten = SyntaxRewriter.Rewrite(parsed.Statement, expression => SyntaxRewriter.Rewrite(expression, Replace));
        rewritten = rewritten is Statement.LogicalIf test ? test with { Body = PassCall(test.Body) } : PassCall(rewritten);
        if (!hasPassed)
        {
            return parsed;
        }

        _hasLowered = true;
        return parsed with { Statement = rewritten };
    }

    private bool IsFunctionOfTheProgram(string name) =>
        !IsIntrinsic(name) && FindSymbol(name) is null or { IsArray: false, IsStatementFunction: false };

    // Whether a subroutine takes an array as the address of its first
    // element and nothing more: every one of the program's, and those
    // the language supplies but for the ones given a size as well.
    private bool IsGivenAddresses(string name) =>
        !SizedSubroutines.Contains(name) || _table.Find(name) is { IsExternal: true } or { IsDummyArgument: true };

    // Whether an argument is a section of an array, and not the whole
    // of one.
    private bool IsSection(Expression argument) => argument is not Expression.Name and not Expression.NamedArgument && IsArray(argument);

    // A section whose elements lie together, as its first element; any
    // other argument as it is.
    private Expression PassTogether(Expression argument, SourceLocation at) =>
        IsSection(argument) && !HasVector(argument) && GetOperand(argument, at) is { } operand && IsTogether(operand, at)
            ? new Expression.Reference(operand.Symbol.Name, [.. operand.Subscripts.Select(subscript => subscript.First)])
            : argument;

    // Whether the elements of a section lie one after another, with none
    // between that is not of it: the last dimension that runs goes by
    // ones, and every dimension before it runs over the whole of its
    // bounds. Told from what is written, so a section that lies together
    // only for the values its subscripts have as the program runs is
    // copied, which gives the same.
    private bool IsTogether(ArrayOperand operand, SourceLocation at)
    {
        var last = -1;
        for (var index = 0; index < operand.Subscripts.Count; index++)
        {
            last = operand.Subscripts[index].IsAxis ? index : last;
        }

        if (last < 0 || HasVector(operand))
        {
            return false;
        }

        bool IsSame(Expression written, Expression? bound) =>
            bound is not null && ToLinear(written, at).Subtract(ToLinear(bound, at)) is { IsConstant: true, Constant: 0 };

        for (var index = 0; index <= last; index++)
        {
            var subscript = operand.Subscripts[index];
            var bound = operand.Symbol.Dimensions[index];
            var isByOnes = subscript.Step is null || ToLinear(subscript.Step, at) is { IsConstant: true, Constant: 1 };
            var isWhole = IsSame(subscript.First, bound.Lower ?? One) && IsSame(subscript.Last, bound.Upper);
            if (!subscript.IsAxis || !isByOnes || (index < last && !isWhole))
            {
                return false;
            }
        }

        return true;
    }

    // A section whose elements lie apart, copied into a temporary array
    // before the call, and from it into the section after; the name of
    // the array, which the procedure is given. Every subscript is kept
    // in a variable first, so that the copy back goes to the elements
    // the copy was taken from whatever the procedure stored meanwhile.
    // Nothing is copied back to a named constant, which no procedure may
    // store to, nor to a section given by an array of places, which the
    // language has none store to either.
    private string PassApart(Expression argument, List<Construct> before, List<Construct> after, List<string> temporaries, SourceLocation at, SourceStatement plain)
    {
        _hasLowered = true;
        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));
        var prelude = new List<Statement>();
        Expression Keep(Expression subscript)
        {
            if (subscript is Expression.Literal)
            {
                return subscript;
            }

            var kept = new Expression.Name(MakeName("T", DataType.Integer));
            prelude.Add(new Statement.Assignment(kept, subscript));
            return kept;
        }

        var written = GetOperand(argument, at) ?? throw at.Error("A section of an array is an argument whose shape is not known.");
        var operand = written with
        {
            Subscripts =
            [
                .. written.Subscripts.Select(subscript =>
                {
                    var first = Keep(subscript.First);
                    return subscript with
                    {
                        First = first,
                        Last = subscript.IsAxis ? Keep(subscript.Last) : first,
                        Step = subscript.Step is null ? null : Keep(subscript.Step),
                    };
                }),
            ],
        };
        var (loops, subscripts) = MakeLoops(operand);
        var element = new Expression.Reference(operand.Symbol.Name, PlaceVectors(operand, loops, subscripts, prelude, temporaries, at));
        var count = loops
            .Select(GetExtent)
            .Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent));

        // A section of no elements may count below nothing, where its
        // last subscript lies before its first: no memory is taken of
        // less than none.
        Expression room = Fold(count, at) is Expression.Literal known ? known : new Expression.Reference("MAX", [count, Zero]);
        var copy = TakeTemporary(ResolveType(element, at), room, prelude, temporaries, at, ToFirstElement(operand));
        var place = new Expression.Name(MakeName("I", DataType.Integer));
        var copied = new Expression.Reference(copy.Symbol.Name, [place]);
        Statement start = new Statement.Assignment(place, Zero);
        Statement step = new Statement.Assignment(place, Add(place, One));

        before.AddRange(prelude.Select(ToSimple));
        before.Add(ToSimple(start));
        before.Add(Nest(loops, [step, new Statement.Assignment(copied, element)], plain));
        if (operand.Symbol.ConstantArrayValue is null && !HasVector(operand))
        {
            after.Add(ToSimple(start));
            after.Add(Nest(loops, [step, new Statement.Assignment(element, copied)], plain));
        }

        return copy.Symbol.Name;
    }
}
