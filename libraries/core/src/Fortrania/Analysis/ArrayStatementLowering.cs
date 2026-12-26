using System.Globalization;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Writes each statement over arrays of a program unit as the loops of
/// FORTRAN 77 it stands for: <c>Z(I:J, C) = Z(I:J, C) + Z(I:J, D)</c>
/// becomes a <c>DO</c> over the elements, with a variable of its own. It
/// is done once the unit's names are known and before anything else looks
/// at the unit, so that what checks, summarizes and writes a unit meets
/// only what FORTRAN 77 has.
/// </summary>
/// <remarks>
/// <para>
/// It asks one thing of each array in a statement, its element at a
/// place in the loops, and knows nothing else of it. An array answers
/// from its bounds and a section from the subscripts it was written
/// with. The loops run over the subscripts of what is stored to, the
/// first dimension innermost, as the elements lie.
/// </para>
/// <para>
/// The language has the right side worked out before anything is stored.
/// So a single value in the statement that is not plainly the same at
/// every turn, an element or what a function gives, is read once into a
/// variable before the loops. Where the array stored to stands on the
/// right as well, the loops are right as they are only if each such
/// section is the stored one or lies apart from it; any other, and two
/// arrays that share storage, are worked out through a temporary array
/// first, which is refused for text.
/// </para>
/// <para>
/// <c>docs/planned/language-90.md</c>, <em>Arrays: what is still to build</em>, has the design
/// of the rest.
/// </para>
/// </remarks>
internal sealed partial class ArrayStatementLowering
{
    private static readonly Expression One = new Expression.Literal(DataType.Integer, "1");
    private static readonly Expression Zero = new Expression.Literal(DataType.Integer, "0");

    private readonly SymbolTable _table;
    private readonly ExpressionTyper _typer;
    private readonly ConstantEvaluator _constants;
    private readonly HashSet<string> _equivalenced;

    // The variables made for the loops and for values read beforehand,
    // each with its type, in the order they were made.
    private readonly List<(string Name, DataType Type, bool IsTemporary)> _made = [];
    private bool _hasLowered;

    // The last label made for a statement no program writes, past the
    // largest a program can write.
    private int _lastLabel = 99999;

    private ArrayStatementLowering(SymbolTable table)
    {
        _table = table;
        _typer = new ExpressionTyper(table);
        _constants = new ConstantEvaluator(table);
        _equivalenced = table.Equivalences
            .SelectMany(set => set)
            .SelectMany(NameWalker.NamesIn)
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Gives a unit with its statements over arrays written as loops, or nothing where it has none.</summary>
    /// <param name="table">The names of the unit as it was read.</param>
    /// <exception cref="FortranAnalysisException">A statement over arrays is malformed, its shapes do not agree, or it is of a kind not handled yet.</exception>
    public static ProgramUnit? TryLower(SymbolTable table)
    {
        var lowering = new ArrayStatementLowering(table);
        var body = lowering.LowerBody(table.Unit.Body);
        return lowering._hasLowered ? table.Unit with { Body = lowering.DeclareMade(body) } : null;
    }

    private static SourceStatement ToPlain(SourceStatement source) =>
        source with { Label = null, LeadingComments = [], InteriorComments = [] };

    private static Expression.Binary Add(Expression left, Expression right) => new(BinaryOperator.Add, left, right);

    private static Expression.Binary Subtract(Expression left, Expression right) => new(BinaryOperator.Subtract, left, right);

    // Whether an expression is plainly the same at every turn of the
    // loops: it reads no element and calls nothing.
    private static bool IsStable(Expression expression) => expression switch
    {
        Expression.Literal or Expression.ComplexLiteral or Expression.Name => true,
        Expression.Unary unary => IsStable(unary.Operand),
        Expression.Binary binary => IsStable(binary.Left) && IsStable(binary.Right),
        Expression.Parenthesized parenthesized => IsStable(parenthesized.Inner),
        _ => false,
    };

    private List<Construct> LowerBody(IReadOnlyList<Construct> body)
    {
        var lowered = new List<Construct>();
        foreach (var written in body)
        {
            var construct = PassSections(written) switch
            {
                Construct.Simple simple => simple with { Statement = LowerFunctions(simple.Statement) },
                Construct.If block => block with { Branches = [.. block.Branches.Select(branch => branch with { Header = LowerFunctions(branch.Header) })] },
                Construct.Loop loop => loop with { Header = LowerFunctions(loop.Header) },
                _ => written,
            };

            // A function of the program's given an array worked out is
            // called before the statement, its value kept in a variable;
            // the statement keeps no label of its own then, the first of
            // what comes before it has it.
            var hoisted = new List<Construct>();
            construct = HoistCalls(construct, hoisted);
            lowered.AddRange(hoisted);

            // What a function over arrays gave the statement as a temporary
            // array is given back once the statement has run.
            var released = _releasedAfter.ToList();
            _releasedAfter.Clear();
            switch (construct)
            {
                case Construct.Simple { Statement: { Statement: Statement.Assignment assignment } parsed } when IsArray(assignment.Target):
                    lowered.AddRange(LowerAssignment(assignment, parsed.Source, parsed.Source));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.LogicalIf { Body: Statement.Assignment guarded } test } parsed } when IsArray(guarded.Target):
                    // A logical IF holds one statement, and the loops are
                    // several: it becomes a block.
                    var plain = ToPlain(parsed.Source);
                    lowered.Add(new Construct.If(
                        [new IfBranch(new ParsedStatement(new Statement.BlockIf(test.Condition), parsed.Source), LowerAssignment(guarded, plain, plain))],
                        new ParsedStatement(new Statement.EndIf(), plain)));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.Call call } parsed } when FindHarvest(call) is { } harvest:
                    lowered.AddRange(LowerHarvest(harvest, parsed.Source, parsed.Source));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.LogicalIf { Body: Statement.Call guarded } test } parsed } when FindHarvest(guarded) is { } guardedHarvest:
                    var harvestPlain = ToPlain(parsed.Source);
                    lowered.Add(new Construct.If(
                        [new IfBranch(new ParsedStatement(new Statement.BlockIf(test.Condition), parsed.Source), LowerHarvest(guardedHarvest, harvestPlain, harvestPlain))],
                        new ParsedStatement(new Statement.EndIf(), harvestPlain)));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.Call call } parsed } when call.Arguments.Any(IsWorkedOut):
                    lowered.AddRange(LowerCall(call, parsed.Source, parsed.Source));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.LogicalIf { Body: Statement.Call guarded } test } parsed } when guarded.Arguments.Any(IsWorkedOut):
                    var bare = ToPlain(parsed.Source);
                    lowered.Add(new Construct.If(
                        [new IfBranch(new ParsedStatement(new Statement.BlockIf(test.Condition), parsed.Source), LowerCall(guarded, bare, bare))],
                        new ParsedStatement(new Statement.EndIf(), bare)));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.Read or Statement.Write or Statement.Print } transfer }:
                    lowered.AddRange(LowerItems(transfer));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.LogicalIf { Body: Statement.Read or Statement.Write or Statement.Print } test } parsed }:
                    // Where what is read beforehand or given back after
                    // makes the statement several, the IF becomes a block.
                    var guardedItems = LowerItems(new ParsedStatement(test.Body, ToPlain(parsed.Source)));
                    lowered.Add(guardedItems is [Construct.Simple { Statement.Statement: var unchanged }] && ReferenceEquals(unchanged, test.Body)
                        ? construct
                        : guardedItems is [Construct.Simple { Statement.Statement: var one }]
                            ? new Construct.Simple(parsed with { Statement = test with { Body = one } })
                            : new Construct.If(
                                [new IfBranch(new ParsedStatement(new Statement.BlockIf(test.Condition), parsed.Source), guardedItems)],
                                new ParsedStatement(new Statement.EndIf(), ToPlain(parsed.Source))));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.WhereStatement held } parsed }:
                    lowered.AddRange(LowerWhere(held, parsed.Source, parsed.Source));
                    break;
                case Construct.Simple { Statement: { Statement: Statement.LogicalIf { Body: Statement.WhereStatement heldByIf } test } parsed }:
                    // A logical IF holds one statement, and the loops are
                    // several: it becomes a block.
                    var plainOfIf = ToPlain(parsed.Source);
                    lowered.Add(new Construct.If(
                        [new IfBranch(new ParsedStatement(new Statement.BlockIf(test.Condition), parsed.Source), LowerWhere(heldByIf, plainOfIf, plainOfIf))],
                        new ParsedStatement(new Statement.EndIf(), plainOfIf)));
                    break;
                case Construct.If { Branches: [{ Header.Statement: Statement.WhereConstruct }, ..] } masked:
                    lowered.AddRange(LowerWhere(masked));
                    break;
                case Construct.If block:
                    lowered.Add(block with { Branches = [.. block.Branches.Select(branch => branch with { Body = LowerBody(branch.Body) })] });
                    break;
                case Construct.Loop loop:
                    // A loop that ends at a labelled statement has that
                    // statement as its last and as its end, and the two
                    // are to stay one. Where the statement was written as
                    // several, the loops of one over arrays among them, the
                    // first has its label, so that a jump to it runs the
                    // whole statement before the loop steps on; and the
                    // loop ends at a CONTINUE of no label after them.
                    var turned = LowerBody(loop.Body);
                    var end = loop.End;
                    if (loop.EndsAtLabel)
                    {
                        if (GetLast(turned) is { } last)
                        {
                            end = last;
                        }
                        else
                        {
                            end = new ParsedStatement(new Statement.Continue(), ToPlain(loop.End.Source));
                            turned.Add(new Construct.Simple(end));
                        }
                    }

                    lowered.Add(loop with { Body = turned, End = end });
                    break;
                default:
                    lowered.Add(construct);
                    break;
            }

            if (released.Count > 0)
            {
                var source = ToPlain(construct switch
                {
                    Construct.Simple simple => simple.Statement.Source,
                    Construct.If block => block.End.Source,
                    Construct.Loop loop => loop.End.Source,
                    _ => written is Construct.Simple first ? first.Statement.Source : _table.Unit.End.Source,
                });
                lowered.AddRange(Release(released).Select(Construct (statement) => new Construct.Simple(new ParsedStatement(statement, source))));
            }
        }

        return lowered;
    }

    private static ParsedStatement? GetLast(List<Construct> body) => body switch
    {
        [.., Construct.Simple simple] => simple.Statement,
        [.., Construct.Loop { EndsAtLabel: true } inner] => inner.End,
        _ => null,
    };

    // The array RANDOM_NUMBER is given, where it is given one, whole or a
    // section. The language's procedure stores a value in each element,
    // which is the same as calling it on each in turn, in the order the
    // elements lie, as the reference compiler draws them. Where the program
    // says the name is a procedure of its own, the call is its.
    private Expression? FindHarvest(Statement.Call call)
    {
        if (call.Name != "RANDOM_NUMBER" || _table.Find(call.Name) is { IsExternal: true } or { IsDummyArgument: true } || call.Arguments is not [var given])
        {
            return null;
        }

        var harvest = given is Expression.NamedArgument { Keyword: "HARVEST" } named ? named.Value : given;
        return IsArray(harvest) ? harvest : null;
    }

    // RANDOM_NUMBER given an array: the loops over its elements, with the
    // procedure called on the element at each turn. The first statement
    // written carries the label and the comments of the call.
    private List<Construct> LowerHarvest(Expression harvest, SourceStatement first, SourceStatement source)
    {
        _hasLowered = true;
        var plain = ToPlain(source);
        var at = new SourceLocation(source.Line, null);
        var prelude = new List<Statement>();
        var target = Stabilize(GetOperand(harvest, at) ?? throw at.Error("RANDOM_NUMBER is given an array whose shape is not known."), prelude, target: null, at);
        if (HasVector(target))
        {
            throw at.Error($"RANDOM_NUMBER is given a section of {target.Symbol.Name} through a subscript that is an array, which the language has no procedure store to.");
        }

        var (loops, subscripts) = MakeLoops(target);
        var lowered = prelude.Select(Construct (statement) => new Construct.Simple(new ParsedStatement(statement, plain))).ToList();
        lowered.Add(Nest(loops, [new Statement.Call("RANDOM_NUMBER", [new Expression.Reference(target.Symbol.Name, subscripts)])], plain));
        lowered[0] = ToFirst(lowered[0], first);
        return lowered;
    }

    // A call with each argument that is an array worked out, what
    // TRANSFER gives or an array written out, given as a temporary
    // array that holds it. The procedure has a copy, as the language
    // has it: what it stores there is gone when it returns.
    private List<Construct> LowerCall(Statement.Call call, SourceStatement first, SourceStatement source)
    {
        var at = new SourceLocation(source.Line, null);
        var plain = ToPlain(source);
        var lowered = new List<Construct>();
        var temporaries = new List<string>();
        var copiedBack = new List<Construct>();
        var arguments = call.Arguments
            .Select(argument => IsWorkedOut(argument) ? new Expression.Name(WorkOut(argument, lowered, copiedBack, temporaries, at, plain)) : argument)
            .ToList();
        Construct ToSimple(Statement statement, SourceStatement written) => new Construct.Simple(new ParsedStatement(statement, written));
        if (call.ReturnLabels.Count == 0)
        {
            lowered.Add(ToSimple(call with { Arguments = arguments }, plain));
            lowered.AddRange(copiedBack);
            lowered.AddRange(Release(temporaries).Select(statement => ToSimple(statement, plain)));
        }
        else
        {
            // A call with labels to return to copies back and gives the
            // temporary arrays back whichever way it ends: each label is
            // reached through one made here, which does both and goes on
            // to it.
            var routes = call.ReturnLabels.Select(_ => MakeLabel()).ToList();
            var after = MakeLabel();
            lowered.Add(ToSimple(call with { Arguments = arguments, ReturnLabels = routes }, plain));
            lowered.AddRange(copiedBack);
            lowered.AddRange(Release(temporaries).Select(statement => ToSimple(statement, plain)));
            lowered.Add(ToSimple(new Statement.GoTo(after), plain));
            foreach (var (route, label) in routes.Zip(call.ReturnLabels))
            {
                lowered.Add(ToSimple(new Statement.Continue(), plain with { Label = route }));
                lowered.AddRange(copiedBack);
                lowered.AddRange(Release(temporaries).Select(statement => ToSimple(statement, plain)));
                lowered.Add(ToSimple(new Statement.GoTo(label), plain));
            }

            lowered.Add(ToSimple(new Statement.Continue(), plain with { Label = after }));
        }

        lowered[0] = ToFirst(lowered[0], first);
        return lowered;
    }

    // A construct with each reference to a function of the program's
    // that is given an array worked out called before it: each such
    // argument worked out into a temporary array, the function called
    // with them, its value kept in a variable the construct then names,
    // and the arrays given back, all before the construct. The language
    // has the function called once where it is written once. A logical
    // IF whose statement has such a reference becomes a block, so that
    // the function is called only where the condition holds; the
    // condition of an ELSE IF or a DO WHILE, worked out again and again,
    // is made a statement where it is reached. A function over arrays the language supplies,
    // SUM and its like, and one that gives an array, MATMUL and its like,
    // are worked out before the construct the same way.
    private Construct HoistCalls(Construct construct, List<Construct> hoisted)
    {
        switch (construct)
        {
            // What declares, and a statement function, which is worked
            // out where it is referenced, have nothing to work out before.
            case Construct.Simple { Statement: var declaring } when IsSpecification(declaring):
                return construct;
            case Construct.Simple { Statement: { Statement: Statement.LogicalIf test } parsed } when HasHoisted(test.Body):
                var plain = ToPlain(parsed.Source);
                return HoistCalls(
                    new Construct.If(
                        [new IfBranch(new ParsedStatement(new Statement.BlockIf(test.Condition), parsed.Source), [new Construct.Simple(new ParsedStatement(test.Body, plain))])],
                        new ParsedStatement(new Statement.EndIf(), plain)),
                    hoisted);
            case Construct.Simple simple:
                return simple with { Statement = Hoist(simple.Statement, hoisted) };

            // What is worked out before a condition is worked out where
            // the condition is, each time it is. An ELSE IF with such a
            // condition becomes an ELSE that holds a block IF of its own,
            // with the arms after it, so that its condition is reached
            // only when those before it did not hold.
            case Construct.If block when IndexOfHoistedElseIf(block) is var split and > 0:
                var inner = ToPlain(block.Branches[split].Header.Source);
                var nested = new Construct.If(
                    [
                        block.Branches[split] with { Header = new ParsedStatement(new Statement.BlockIf(((Statement.ElseIf)block.Branches[split].Header.Statement).Condition), block.Branches[split].Header.Source) },
                        .. block.Branches.Skip(split + 1),
                    ],
                    new ParsedStatement(new Statement.EndIf(), inner));
                return HoistCalls(
                    block with { Branches = [.. block.Branches.Take(split), new IfBranch(new ParsedStatement(new Statement.Else(), inner), [nested])] },
                    hoisted);
            case Construct.If block:
                return block with { Branches = [block.Branches[0] with { Header = Hoist(block.Branches[0].Header, hoisted) }, .. block.Branches.Skip(1)] };

            // A DO WHILE with such a condition becomes a loop with no
            // condition whose first statement leaves it where the
            // condition does not hold: the condition is then a statement
            // of the loop, and is worked out at each turn as any is.
            case Construct.Loop { Header.Statement: Statement.DoWhile repeated } loop when HasHoisted(loop.Header.Statement):
                var leaving = new Statement.LogicalIf(
                    new Expression.Unary(UnaryOperator.Not, new Expression.Parenthesized(repeated.Condition)),
                    new Statement.Exit());
                return loop with
                {
                    Header = loop.Header with { Statement = repeated with { Condition = new Expression.Literal(DataType.Logical, ".TRUE.") } },
                    Body = [new Construct.Simple(new ParsedStatement(leaving, ToPlain(loop.Header.Source))), .. loop.Body],
                };
            case Construct.Loop loop:
                return loop with { Header = Hoist(loop.Header, hoisted) };
            default:
                return construct;
        }
    }

    // Where the first ELSE IF of a block stands whose condition has
    // something worked out before it; below nothing where none has.
    private int IndexOfHoistedElseIf(Construct.If block)
    {
        for (var index = 1; index < block.Branches.Count; index++)
        {
            if (block.Branches[index].Header.Statement is Statement.ElseIf && HasHoisted(block.Branches[index].Header.Statement))
            {
                return index;
            }
        }

        return -1;
    }

    // A reference to a function over arrays or one that gives an array,
    // or to a function of the program's given an array that is to be
    // worked out.
    private bool IsHoisted(Expression expression) =>
        IsReduction(expression)
        || IsArrayFunction(expression)
        || IsLoopedConstructor(expression)
        || (expression is Expression.Reference call
            && _table.Find(call.Identifier) is { Kind: SymbolKind.ExternalFunction }
            && call.Arguments.Any(IsWorkedOut));

    private bool HasHoisted(Statement statement)
    {
        var found = false;
        SyntaxRewriter.Rewrite(statement, expression => SyntaxRewriter.Rewrite(expression, part => (found |= IsHoisted(part)) ? part : null));
        return found || HasOpenText(statement);
    }

    private ParsedStatement Hoist(ParsedStatement parsed, List<Construct> hoisted)
    {
        var at = new SourceLocation(parsed.Source.Line, null);
        var plain = ToPlain(parsed.Source);
        var start = hoisted.Count;
        var releasedFrom = _releasedAfter.Count;
        var stored = FindProductTarget(parsed.Statement, at);

        // A function over arrays in a list given what an implied DO there
        // varies would be another value at each turn.
        HashSet<string> varying = parsed.Statement switch
        {
            Statement.Read read => GetControlVariables(read.Items),
            Statement.Write write => GetControlVariables(write.Items),
            Statement.Print print => GetControlVariables(print.Items),
            _ => [],
        };

        // Those over arrays and those that give one first, each after those
        // inside it, so that a function of the program's given one is given
        // its value.
        Expression? ReplaceOverArrays(Expression expression)
        {
            // An array written out with an array or an implied DO among
            // its values, after what is worked out inside it.
            if (expression is Expression.ArrayConstructor constructor && IsLoopedConstructor(constructor))
            {
                var values = Flatten(constructor.Items);
                RequireNothingHoistedInTurns(values, [], at);
                return HoistConstructor(
                    constructor with { Items = [.. values.Select(item => SyntaxRewriter.Rewrite(item, ReplaceOverArrays))] },
                    hoisted,
                    at,
                    plain);
            }

            var isArrayFunction = IsArrayFunction(expression);
            if (!isArrayFunction && !IsReduction(expression))
            {
                return null;
            }

            var call = (Expression.Reference)expression;
            if (NameWalker.NamesIn(call).FirstOrDefault(varying.Contains) is { } varied)
            {
                throw at.Error($"{call.Identifier} in a list is given {varied}, which an implied DO there varies; that is not handled yet.");
            }

            call = call with { Arguments = [.. call.Arguments.Select(argument => SyntaxRewriter.Rewrite(argument, ReplaceOverArrays))] };
            return isArrayFunction
                ? HoistArrayFunction(call, hoisted, at, plain, parsed.Statement is Statement.Assignment whole && ReferenceEquals(expression, whole.Value) ? stored : null)
                : HoistReduction(call, hoisted, at, plain);
        }

        Expression? Replace(Expression expression)
        {
            if (!IsHoisted(expression))
            {
                return null;
            }

            var call = (Expression.Reference)expression;
            var type = _table.Find(call.Identifier)?.Type?.Type ?? throw at.Error($"{call.Identifier} has no type.");
            var temporaries = new List<string>();
            var after = new List<Construct>();
            var arguments = call.Arguments.Select(argument => IsWorkedOut(argument) ? new Expression.Name(WorkOut(argument, hoisted, after, temporaries, at, plain)) : argument).ToList();
            var value = new Expression.Name(MakeName("T", type));
            if (type == DataType.Character)
            {
                // The text is as long as the unit declares the function
                // to give, which is known when translating.
                _textLengths[value.Identifier] = _table.Find(call.Identifier)!.Type!.Length switch
                {
                    null => One,
                    { Value: { } declared } => declared,
                    _ => throw at.Error($"{call.Identifier} gives text of a length this unit does not say, and is given an array worked out, which is not handled yet."),
                };
            }

            hoisted.Add(new Construct.Simple(new ParsedStatement(new Statement.Assignment(value, call with { Arguments = arguments }), plain)));
            hoisted.AddRange(after);
            hoisted.AddRange(Release(temporaries).Select(Construct (statement) => new Construct.Simple(new ParsedStatement(statement, plain))));
            return value;
        }

        var statement = SyntaxRewriter.Rewrite(parsed.Statement, expression => SyntaxRewriter.Rewrite(expression, ReplaceOverArrays));
        statement = SyntaxRewriter.Rewrite(statement, expression => SyntaxRewriter.Rewrite(expression, Replace));
        statement = HoistOpenText(statement, hoisted, varying, at, plain);
        statement = ReleaseBeforeJump(statement, releasedFrom, hoisted, at, plain);

        // The array stored to stood nowhere on the right, so it is the
        // whole of the right only where the product was worked out into
        // it; nothing is left to store then.
        if (stored is not null && statement is Statement.Assignment { Value: Expression.Name given } && given.Identifier == stored.Symbol.Name)
        {
            statement = new Statement.Continue();
        }

        if (hoisted.Count == start)
        {
            return parsed;
        }

        hoisted[start] = ToFirst(hoisted[start], parsed.Source);
        return parsed with { Statement = statement, Source = plain };
    }

    // The array a product of matrices may be worked out into, with no
    // temporary array between: the whole of an array the statement stores
    // MATMUL to and nothing else, which the product reads nowhere and
    // which shares storage with no other, so that no element is stored
    // before every one that is read has been.
    private ArrayOperand? FindProductTarget(Statement statement, SourceLocation at) =>
        statement is Statement.Assignment { Target: Expression.Name whole, Value: Expression.Reference { Identifier: "MATMUL" } call }
        && IsArrayFunction(call)
        && IsArray(whole)
        && !_equivalenced.Contains(whole.Identifier)
        && !NameWalker.NamesIn(call).Contains(whole.Identifier)
            ? GetOperand(whole, at)
            : null;

    // A construct with the label and the comments of the statement it
    // was written for, on its first statement.
    private static Construct ToFirst(Construct construct, SourceStatement first) => construct switch
    {
        Construct.Simple simple => simple with { Statement = simple.Statement with { Source = first } },
        Construct.Loop loop => loop with { Header = loop.Header with { Source = first } },
        var other => other,
    };

    // A label no statement of the unit has: past the largest a program
    // can write.
    private int MakeLabel() => ++_lastLabel;

    // Whether an argument is an array that is to be worked out into
    // memory of its own before a procedure is given it: one written out,
    // what TRANSFER gives, an expression of arrays, or a section whose
    // elements lie apart. A whole array is passed as it lies, and so is
    // a section whose elements lie together, which is written as its
    // first element by then.
    private bool IsWorkedOut(Expression argument) =>
        argument is not Expression.NamedArgument && (IsMade(argument) || (HasArray(argument) && !IsArray(argument)) || IsSection(argument));

    // An argument worked out into a temporary array, with what does it
    // added to what comes before the call, and what copies a section
    // back to what comes after; the name of the array.
    private string WorkOut(Expression argument, List<Construct> before, List<Construct> after, List<string> temporaries, SourceLocation at, SourceStatement plain)
    {
        if (IsSection(argument))
        {
            return PassApart(argument, before, after, temporaries, at, plain);
        }

        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));
        if (IsMade(argument))
        {
            var statements = new List<Statement>();
            var made = Materialize(argument, statements, temporaries, at);
            before.AddRange(statements.Select(ToSimple));
            return made.Symbol.Name;
        }

        // An expression of arrays: its values, element by element over
        // the shape of its first array, into a temporary array of as many,
        // one after another as the elements lie.
        _hasLowered = true;
        var found = FindArrayExpression(argument) ?? throw at.Error("An expression of arrays is an argument that has no array to take its shape from.");
        var prelude = new List<Statement>();
        var inner = IsMade(found) ? Materialize(found, prelude, temporaries, at) : null;
        var shaping = inner ?? GetOperand(found, at) ?? throw at.Error("An expression of arrays is an argument whose shape is not known.");
        var (loops, _) = MakeLoops(shaping);
        var context = new Context(shaping, loops, prelude, at) { IsStored = false };
        if (inner is not null)
        {
            context.Made[found] = inner;
        }

        var value = ToElement(argument, context);
        temporaries.AddRange(context.Temporaries);
        var count = loops
            .Select(GetExtent)
            .Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent));
        var first = ToFirstElement(argument, at);
        var copy = TakeTemporary(ResolveType(first, at), Fold(count, at), prelude, temporaries, at, first);
        var place = new Expression.Name(MakeName("I", DataType.Integer));
        prelude.Add(new Statement.Assignment(place, Zero));
        before.AddRange(prelude.Select(ToSimple));

        IReadOnlyList<Construct> body =
        [
            ToSimple(new Statement.Assignment(place, Add(place, One))),
            ToSimple(new Statement.Assignment(new Expression.Reference(copy.Symbol.Name, [place]), value)),
        ];
        foreach (var loop in loops)
        {
            body = [new Construct.Loop(new ParsedStatement(new Statement.Do(null, loop.Variable.Identifier, loop.From, loop.To, null), plain), body, new ParsedStatement(new Statement.EndDo(), plain))];
        }

        before.AddRange(body);
        return copy.Symbol.Name;
    }

    // An expression of arrays with each array as its first element, each
    // array written out as its first value and what TRANSFER gives as its
    // mold: one value of the type the elements have, for the type of an
    // array worked out to be found by.
    private Expression ToFirstElement(Expression expression, SourceLocation at) =>
        SyntaxRewriter.Rewrite(expression, part => part switch
        {
            Expression.ArrayConstructor { Items: [var item, ..] } => ToFirstElement(item, at),
            Expression.ImpliedDo { Items: [var item, ..] } => ToFirstElement(item, at),
            _ when IsTransfer(part) => ToFirstElement(((Expression.Reference)part).Arguments[1], at),
            _ when GetOperand(part, at) is { } operand => new Expression.Reference(operand.Symbol.Name, [.. operand.Subscripts.Select(subscript => subscript.First)]),
            _ => null,
        });

    // Memory taken for a temporary array of a type, of so many elements.
    // One of text is given a value its elements are as long as, which is
    // measured before the memory is taken and not worked out.
    private ArrayOperand TakeTemporary(DataType type, Expression count, List<Statement> before, List<string> temporaries, SourceLocation at, Expression? element = null)
    {
        var name = MakeName("T", type, isTemporary: true);
        LengthSpecification? length = null;
        if (type == DataType.Character)
        {
            var measured = MeasureText(name, element ?? throw at.Error("An array of text worked out in a statement is not handled yet here."), at);
            before.Add(measured);
            length = new LengthSpecification(measured.Target);
        }

        temporaries.Add(name);
        before.Add(new Statement.TakeTemporary(name, count));
        var symbol = new Symbol(name, SymbolKind.Variable, new TypeSpecification(type, length), false, [new DimensionBound(null, null)], null, false, false, false, false, false, false, null, at.Line);
        return new ArrayOperand(symbol, [new Subscript(One, count, null, IsAxis: true)]);
    }

    // Memory taken for a temporary array of a type and a shape, each
    // dimension from one to its extent, which the statement it was taken
    // for reads as any array. It is declared of one dimension, and its
    // elements are reached at the place they lie, worked out from the
    // extents; so an extent that is no number known when translating is
    // kept in a variable first, which nothing after can change.
    private ArrayOperand TakeTemporary(DataType type, IReadOnlyList<Expression> extents, string function, List<Statement> before, List<string> temporaries, SourceLocation at, Expression? element = null)
    {
        var kept = KeepExtents(extents, function, before, at);
        var total = kept.Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent));
        return GiveShape(TakeTemporary(type, Fold(total, at), before, temporaries, at, element), kept);
    }

    // Each extent as a number where it is one when translating, and
    // otherwise in a variable of its own, never below none.
    private List<Expression> KeepExtents(IReadOnlyList<Expression> extents, string function, List<Statement> before, SourceLocation at)
    {
        var kept = new List<Expression>();
        foreach (var extent in extents)
        {
            var count = ToNotBelowZero(Fold(extent, at), function, at);
            if (count is not Expression.Literal)
            {
                var variable = new Expression.Name(MakeName("I", DataType.Integer));
                before.Add(new Statement.Assignment(variable, count));
                count = variable;
            }

            kept.Add(count);
        }

        return kept;
    }

    // A temporary array taken of one dimension, as the statement it was
    // taken for reads it: of the extents kept.
    private ArrayOperand GiveShape(ArrayOperand taken, IReadOnlyList<Expression> kept)
    {
        var symbol = taken.Symbol with { Dimensions = [.. kept.Select(extent => new DimensionBound(null, extent))] };
        _madeArrays[symbol.Name] = symbol;
        return new ArrayOperand(symbol, [.. kept.Select(extent => new Subscript(One, extent, null, IsAxis: true))]);
    }

    private static IEnumerable<Statement> Release(List<string> temporaries) =>
        temporaries.AsEnumerable().Reverse().Select(Statement (temporary) => new Statement.ReleaseTemporary(temporary));

    // Statements one after another, the first with the label and the
    // comments of the statement they were written for.
    private static List<Construct> ToConstructs(IEnumerable<Statement> statements, SourceStatement first, SourceStatement plain) =>
        [.. statements.Select(Construct (statement, index) => new Construct.Simple(new ParsedStatement(statement, index == 0 ? first : plain)))];

    // TRANSFER where it gives an array. Of one value read as another,
    // with no size, it gives one value, and stands in an expression as
    // any function of the language does.
    private bool IsTransfer(Expression expression) =>
        expression is Expression.Reference { Identifier: "TRANSFER" } transfer
        && IsIntrinsic("TRANSFER")
        && !(transfer.Arguments is [var source, var mold]
            && !HasArray(source)
            && mold is not Expression.ArrayConstructor and not Expression.NamedArgument
            && !IsArray(mold));

    // Whether an expression is an array that has to be worked out into
    // memory of its own before it can be used.
    private bool IsMade(Expression expression) => expression is Expression.ArrayConstructor || IsTransfer(expression);

    // An array worked out into a temporary array, with the statements
    // that take its memory and fill it.
    private ArrayOperand Materialize(Expression expression, List<Statement> before, List<string> temporaries, SourceLocation at)
    {
        _hasLowered = true;
        ArrayOperand Take(DataType type, Expression count, Expression? element = null) => TakeTemporary(type, count, before, temporaries, at, element);

        if (expression is Expression.ArrayConstructor constructor)
        {
            if (constructor.Items.Count == 0)
            {
                throw at.Error("An array constructor with nothing in it has no type.");
            }

            if (constructor.Items.Any(HasArray))
            {
                throw at.Error("An array or an implied DO among the values of an array constructor stands where it is not handled yet: where its statement cannot have it worked out before.");
            }

            var items = constructor.Items.Select(item => LowerFunctions(item, at)).ToList();
            var itemType = ResolveType(items[0], at);
            if (itemType == DataType.Character)
            {
                RequireOneLength(items, at);
            }

            var written = Take(itemType, ToNumber(items.Count), items[0]);
            before.AddRange(items.Select(Statement (item, index) =>
                new Statement.Assignment(new Expression.Reference(written.Symbol.Name, [ToNumber(index + 1)]), item)));
            return written;
        }

        var transfer = (Expression.Reference)expression;
        if (transfer.Arguments.Count != 3)
        {
            throw at.Error("TRANSFER is taken with its size given, TRANSFER ( SOURCE, MOLD, SIZE ); what it gives without one is not handled yet.");
        }

        var source = GetOperand(transfer.Arguments[0], at)
            ?? throw at.Error("TRANSFER is taken of an array or a section of one; of a single value or an expression it is not handled yet.");
        if (source.Subscripts.Count(subscript => subscript.IsAxis) != 1 || source.Subscripts.Single(subscript => subscript.IsAxis) is not { Step: null, Vector: null })
        {
            throw at.Error("TRANSFER is taken of elements that lie together in one dimension; of any other section it is not handled yet.");
        }

        // The mold says the type and nothing else: none of its values is
        // looked at.
        var mold = transfer.Arguments[1];
        var type = mold switch
        {
            Expression.ArrayConstructor { Items: [var item, ..] } => ResolveType(item, at),
            _ when GetOperand(mold, at) is { } array => array.Symbol.Type!.Type,
            _ => ResolveType(mold, at),
        };
        var running = source.Subscripts.Single(subscript => subscript.IsAxis);
        var size = LowerFunctions(transfer.Arguments[2], at);
        var given = Take(type, size);
        before.Add(new Statement.TransferStorage(
            new Expression.Reference(given.Symbol.Name, [One]),
            size,
            new Expression.Reference(source.Symbol.Name, [.. source.Subscripts.Select(subscript => LowerFunctions(subscript.First, at))]),
            Fold(LowerFunctions(GetCount(running, at), at), at)));
        return given;
    }

    // How many elements a dimension that runs has.
    private Expression GetCount(Subscript running, SourceLocation at) => running.Step is not null
        ? new Expression.Binary(BinaryOperator.Divide, Add(Subtract(running.Last, running.First), running.Step), running.Step)
        : ToLinear(running.First, at) is { IsConstant: true, Constant: 1 }
            ? running.Last
            : Add(Subtract(running.Last, running.First), One);

    // A statement that reads or writes, with each section in its list
    // as the implied DO over its elements that FORTRAN 77 writes, and an
    // expression of arrays written as the implied DO over its shape;
    // with what such an expression reads beforehand before it, and the
    // temporary arrays it took given back after it.
    private List<Construct> LowerItems(ParsedStatement parsed)
    {
        var at = new SourceLocation(parsed.Source.Line, null);
        var prelude = new List<Statement>();
        var temporaries = new List<string>();

        // A whole array is written as it is, but a temporary array a
        // function gave, which is declared without its shape.
        bool IsSection(IOItem item) => item switch
        {
            IOItem.Value value => (value.Expression is not Expression.Name name || _madeArrays.ContainsKey(name.Identifier)) && HasArray(value.Expression),
            IOItem.ImpliedDo loop => loop.Items.Any(IsSection),
            _ => false,
        };

        var isWritten = parsed.Statement is Statement.Write or Statement.Print;
        IEnumerable<IOItem> Spread(Expression.ArrayConstructor constructor)
        {
            _hasLowered = true;
            return constructor.Items.Select(IOItem (value) => new IOItem.Value(value));
        }

        IOItem LowerValue(Expression expression, IReadOnlySet<string> varying)
        {
            if (GetOperand(expression, at) is { } operand)
            {
                return LowerItem(operand, prelude, temporaries, varying, at);
            }

            return isWritten
                ? LowerWritten(expression, prelude, temporaries, varying, at)
                : throw at.Error("An expression stands in a list that is read, which the language does not allow: what is read is stored to a variable, an element or a section.");
        }

        IReadOnlyList<IOItem> Lower(IReadOnlyList<IOItem> items, IReadOnlySet<string> varying) =>
        [
            .. items.SelectMany(IEnumerable<IOItem> (item) => item switch
            {
                // What is written of an array constructor of single values
                // is those values, one after another.
                IOItem.Value { Expression: Expression.ArrayConstructor constructor } when isWritten && !constructor.Items.Any(HasArray) => Spread(constructor),
                IOItem.Value value when IsSection(value) => [LowerValue(value.Expression, varying)],
                IOItem.ImpliedDo loop => [loop with { Items = Lower(loop.Items, new HashSet<string>(varying, StringComparer.Ordinal) { loop.ControlVariable }) }],
                _ => [item],
            }),
        ];

        var none = new HashSet<string>(StringComparer.Ordinal);
        var statement = parsed.Statement switch
        {
            Statement.Read read when read.Items.Any(IsSection) => read with { Items = Lower(read.Items, none) },
            Statement.Write write when write.Items.Any(IsSection) => write with { Items = Lower(write.Items, none) },
            Statement.Print print when print.Items.Any(IsSection) => print with { Items = Lower(print.Items, none) },
            var other => other,
        };

        return ToConstructs([.. prelude, statement, .. Release(temporaries)], parsed.Source, ToPlain(parsed.Source));
    }

    // The elements of a section in the order they lie, the first
    // dimension innermost.
    private IOItem LowerItem(ArrayOperand operand, List<Statement> prelude, List<string> temporaries, IReadOnlySet<string> varying, SourceLocation at)
    {
        _hasLowered = true;
        var loops = new List<(string Variable, Subscript Axis)>();
        var subscripts = new List<Expression>();
        var context = new Context(operand, [], prelude, at) { IsStored = false, Varying = varying };
        foreach (var subscript in operand.Subscripts)
        {
            if (subscript.IsAxis)
            {
                loops.Add((MakeName("I", DataType.Integer), subscript));
                var turn = new Expression.Name(loops[^1].Variable);
                subscripts.Add(subscript.Vector is null
                    ? turn
                    : ToVectorElement(subscript.Vector, new LoopAxis(turn, subscript, subscript.First, subscript.Last), context));
            }
            else
            {
                subscripts.Add(LowerFunctions(subscript.First, at));
            }
        }

        temporaries.AddRange(context.Temporaries);
        IOItem item = new IOItem.Value(ToElementReference(operand.Symbol, subscripts));
        foreach (var (variable, axis) in loops)
        {
            item = new IOItem.ImpliedDo([item], variable, axis.First, axis.Last, axis.Step);
        }

        return item;
    }

    // A statement with each function over a section in it given as the
    // runtime takes one: the first element, how many, and how far apart
    // they lie in the array.
    private ParsedStatement LowerFunctions(ParsedStatement parsed)
    {
        parsed = LowerInquiries(parsed);

        // A statement that names no such function is left the object
        // it is: what was noted of it by that stays true.
        if (!NameWalker.NamesIn(parsed.Statement).Any(Intrinsics.IsOverArray))
        {
            return parsed;
        }

        var at = new SourceLocation(parsed.Source.Line, null);
        return parsed with { Statement = SyntaxRewriter.Rewrite(parsed.Statement, expression => LowerFunctions(expression, at)) };
    }

    // A statement with what SIZE, SHAPE, LBOUND and UBOUND ask written
    // out where it is not left to be written from an array's bounds.
    private ParsedStatement LowerInquiries(ParsedStatement parsed)
    {
        if (!NameWalker.NamesIn(parsed.Statement).Any(ArrayInquiry.Contains))
        {
            return parsed;
        }

        var at = new SourceLocation(parsed.Source.Line, null);
        return parsed with
        {
            Statement = SyntaxRewriter.Rewrite(parsed.Statement, expression => SyntaxRewriter.Rewrite(expression, part => part is Expression.Reference call ? LowerInquiry(call, at) : null)),
        };
    }

    // What is asked of an array whole, with its arguments by place, is
    // left to be written from the array's bounds, but where it gives an
    // array, one number for each dimension, which is written out as an
    // array constructor of what each dimension is asked. Of a section or
    // an expression of arrays it is worked out here, from the subscripts
    // that run. Nothing where a reference is none of them, or is already
    // as it is to be.
    private Expression? LowerInquiry(Expression.Reference call, SourceLocation at)
    {
        var name = call.Identifier;
        if (!ArrayInquiry.Contains(name) || name == "ALLOCATED" || !IsIntrinsic(name))
        {
            return null;
        }

        var (array, dimension) = ArrayInquiry.GetArguments(call, at);
        if (array is Expression.Name whole && _table.Find(whole.Identifier) is { IsArray: true, Kind: SymbolKind.Variable } symbol)
        {
            if (ArrayInquiry.GivesOneValue(call))
            {
                Expression.Reference plain = call with { Arguments = dimension is null ? [array] : [array, dimension] };
                if (plain.Arguments.SequenceEqual(call.Arguments))
                {
                    return null;
                }

                _hasLowered = true;
                return plain;
            }

            _hasLowered = true;
            var each = name == "SHAPE" ? "SIZE" : name;
            RequireIntrinsic(each, name, at);
            return new Expression.ArrayConstructor(
                [.. Enumerable.Range(1, symbol.Dimensions.Count).Select(Expression (index) => new Expression.Reference(each, [array, ToNumber(index)]))]);
        }

        // What MATMUL and its like give has a shape of its own, which no
        // array in their arguments has.
        if (NameWalker.NamesIn(array).FirstOrDefault(named => ArrayFunctions.Contains(named) && IsIntrinsic(named)) is { } giving)
        {
            throw at.Error($"{name} is asked of what {giving} gives, which is not handled yet.");
        }

        var operand = FindOperand(array, at) ?? throw at.Error($"{name} is asked of an array, a section of one or an expression of arrays.");
        _hasLowered = true;
        var counts = operand.Subscripts.Where(subscript => subscript.IsAxis).Select(subscript => ToNotBelowZero(GetCount(subscript, at), name, at)).ToList();
        Expression Ask(int index) => name == "LBOUND" ? One : counts[index];
        if (!ArrayInquiry.GivesOneValue(call))
        {
            return new Expression.ArrayConstructor([.. Enumerable.Range(0, counts.Count).Select(Ask)]);
        }

        if (dimension is null)
        {
            return counts.Aggregate((product, count) => new Expression.Binary(BinaryOperator.Multiply, product, count));
        }

        return ToLinear(dimension, at) is { IsConstant: true, Constant: var asked }
            ? asked >= 1 && asked <= counts.Count
                ? Ask((int)asked - 1)
                : throw at.Error($"{name} is asked of dimension {asked} of what has {counts.Count}.")
            : throw at.Error($"{name} of a section or of an expression of arrays is asked of a dimension known only as the program runs, which is not handled yet; of an array whole, or of a dimension known when translating, it is.");
    }

    // The first array or section in an expression of arrays, whose shape
    // the language has be the shape of the whole.
    private ArrayOperand? FindOperand(Expression expression, SourceLocation at) =>
        FindArrayExpression(expression) is { } found ? GetOperand(found, at) : null;

    // A count of elements, which is never below none.
    private Expression ToNotBelowZero(Expression count, string function, SourceLocation at)
    {
        if (ToLinear(count, at) is { IsConstant: true, Constant: var known })
        {
            return ToNumber(Math.Max(0, known));
        }

        RequireIntrinsic("MAX", function, at);
        return new Expression.Reference("MAX", [Zero, count]);
    }

    // A function of the language that what a unit asks is written with,
    // which the unit is not to have a name of its own for.
    private void RequireIntrinsic(string name, string function, SourceLocation at)
    {
        if (_table.Find(name) is not (null or { Kind: SymbolKind.IntrinsicFunction }))
        {
            throw at.Error($"{function} is written here with the function {name}, and the unit has a {name} of its own.");
        }
    }

    private static Expression.Literal ToNumber(long value) => new(DataType.Integer, value.ToString(CultureInfo.InvariantCulture));

    private Expression LowerFunctions(Expression expression, SourceLocation at) =>
        SyntaxRewriter.Rewrite(expression, part => part is Expression.Reference call && Intrinsics.IsOverArray(call.Identifier) && IsIntrinsic(call.Identifier)
            ? LowerFunction(call, at)
            : null);

    // The runtime takes the simplest: an array or a section that runs in
    // one dimension, given nothing else but the dimension of MAXLOC and
    // MINLOC, which is the first. Anything else is left to be worked out
    // before its statement, as SUM is.
    private Expression.Reference? LowerFunction(Expression.Reference call, SourceLocation at)
    {
        var name = call.Identifier;
        var isPlace = name is "MAXLOC" or "MINLOC";
        if (call.Arguments.Count != (isPlace ? 2 : 1)
            || call.Arguments.Any(argument => argument is Expression.NamedArgument)
            || (isPlace && ToLinear(call.Arguments[1], at) is not { IsConstant: true, Constant: 1 })
            || HasVector(call.Arguments[0])
            || GetOperand(call.Arguments[0], at) is not { } operand
            || operand.Subscripts.Count(subscript => subscript.IsAxis) != 1)
        {
            return null;
        }

        _hasLowered = true;

        var dimension = operand.Subscripts.ToList().FindIndex(subscript => subscript.IsAxis);
        var running = operand.Subscripts[dimension];
        var stride = GetStride(operand, dimension);
        var count = GetCount(running, at);
        var first = new Expression.Reference(operand.Symbol.Name, [.. operand.Subscripts.Select(subscript => LowerFunctions(subscript.First, at))]);
        return call with { Arguments = [first, Fold(LowerFunctions(count, at), at), Fold(LowerFunctions(stride, at), at)] };
    }

    // What lies between one element of a dimension that runs and the next,
    // in elements of the array: its step, times the elements of every
    // dimension before it.
    private static Expression GetStride(ArrayOperand operand, int dimension)
    {
        var stride = operand.Subscripts[dimension].Step ?? One;
        foreach (var bound in operand.Symbol.Dimensions.Take(dimension))
        {
            var upper = bound.Upper
                ?? throw new InvalidOperationException($"{operand.Symbol.Name} has no upper bound in a dimension before its last, which the language does not allow.");
            var extent = bound.Lower is null ? upper : Add(Subtract(upper, bound.Lower), One);
            stride = new Expression.Binary(BinaryOperator.Multiply, stride, extent);
        }

        return stride;
    }

    // A whole-number expression as the number it is, where it is one
    // whatever the variables in it are.
    private Expression Fold(Expression expression, SourceLocation at) =>
        ToLinear(expression, at) is { IsConstant: true, Constant: >= 0 } known
            ? new Expression.Literal(DataType.Integer, known.Constant.ToString(CultureInfo.InvariantCulture))
            : expression;

    // The bounds an assignment that allocates gives its array: those of
    // an array assigned whole, and otherwise bounds that begin at one, as
    // many as a section has dimensions that run or as an array worked out
    // has elements.
    private List<DimensionBound> GetBoundsGiven(Expression shaping, Symbol target, SourceLocation at)
    {
        const string Function = "An assignment that allocates";
        switch (shaping)
        {
            case Expression.ArrayConstructor constructor:
                return [new DimensionBound(null, ToNumber(constructor.Items.Count))];
            case Expression.Reference { Arguments: [_, _, var size] } when IsTransfer(shaping):
                return [new DimensionBound(null, ToNotBelowZero(size, Function, at))];
            case Expression.Reference when IsTransfer(shaping):
                throw at.Error("TRANSFER is taken with its size given, TRANSFER ( SOURCE, MOLD, SIZE ); what it gives without one is not handled yet.");
        }

        var source = GetOperand(shaping, at) ?? throw new ArgumentOutOfRangeException(nameof(shaping));
        var isWhole = shaping is Expression.Name;
        return
        [
            .. source.Subscripts.Where(subscript => subscript.IsAxis).Select((subscript, index) =>
                !isWhole || subscript.First is Expression.Literal { Text: "1" }
                    ? new DimensionBound(null, ToNotBelowZero(GetCount(subscript, at), Function, at))
                    : index < target.Dimensions.Count && target.Dimensions[index].Lower is not null
                        ? new DimensionBound(subscript.First, subscript.Last)
                        : throw at.Error($"{target.Name} is allocated by an assignment with the bounds of {source.Symbol.Name}, which do not begin at one, and no ALLOCATE gives it lower bounds; that is not handled yet.")),
        ];
    }

    // An assignment over arrays: what allocates its array first, where
    // anything does, and the loops. The first statement written carries
    // the label and the comments of the assignment.
    private List<Construct> LowerAssignment(Statement.Assignment assignment, SourceStatement first, SourceStatement source)
    {
        var allocating = Reallocate(assignment, new SourceLocation(source.Line, null));
        if (allocating.Count == 0)
        {
            return LowerLoops(assignment, first, source);
        }

        var plain = ToPlain(source);
        return [.. ToConstructs(allocating, first, plain), .. LowerLoops(assignment, plain, source)];
    }

    // What an array assigned to an allocatable array whole does first, as
    // Fortran 2003 has it and the reference compiler follows: allocates
    // the array where it is not allocated, and again where it has another
    // shape than what is assigned, which then gives it its bounds. Where
    // the shapes agree the array keeps its own. Nothing for any other
    // assignment, and for one whose right side has the shape of the array
    // because it is the array, as in A = A + 1.
    private List<Statement> Reallocate(Statement.Assignment assignment, SourceLocation at)
    {
        if (assignment.Target is not Expression.Name whole
            || _table.Find(whole.Identifier) is not { IsAllocatable: true } target
            || !HasArray(assignment.Value))
        {
            return [];
        }

        var shaping = FindArrayExpression(assignment.Value) ?? throw at.Error($"What is assigned to {target.Name} has no array to take its shape from.");
        if (NameWalker.NamesIn(assignment.Value).Contains(target.Name))
        {
            return shaping is Expression.Name { Identifier: var named } && named == target.Name
                ? []
                : throw at.Error($"What is assigned to the allocatable array {target.Name} whole reads {target.Name} in another shape, and may have it allocated again first; that is not handled yet.");
        }

        var bounds = GetBoundsGiven(shaping, target, at);
        return bounds.Count == target.Dimensions.Count
            ? Reallocate(target, bounds, at)
            : throw at.Error($"{target.Name} has {target.Dimensions.Count} dimension(s), and what is assigned to it has {bounds.Count}.");
    }

    // The same for bounds already known: the array allocated with them
    // where it is not allocated or has another shape.
    private List<Statement> Reallocate(Symbol target, IReadOnlyList<DimensionBound> bounds, SourceLocation at)
    {
        RequireIntrinsic("ALLOCATED", "An assignment that allocates", at);
        RequireIntrinsic("SIZE", "An assignment that allocates", at);
        var name = new Expression.Name(target.Name);
        var isAllocated = new Expression.Reference("ALLOCATED", [name]);
        var differs = bounds
            .Select((bound, index) => (Expression)new Expression.Binary(
                BinaryOperator.NotEqual,
                new Expression.Reference("SIZE", [name, ToNumber(index + 1)]),
                bound.Lower is null ? bound.Upper! : ToNotBelowZero(Add(Subtract(bound.Upper!, bound.Lower), One), "An assignment that allocates", at)))
            .Aggregate((left, right) => new Expression.Binary(BinaryOperator.Or, left, right));
        return
        [
            new Statement.LogicalIf(new Expression.Binary(BinaryOperator.And, isAllocated, new Expression.Parenthesized(differs)), new Statement.Deallocate([target.Name], null)),
            new Statement.LogicalIf(new Expression.Unary(UnaryOperator.Not, isAllocated), new Statement.Allocate([new Allocation(target.Name, bounds)], null)),
        ];
    }

    // The first array or section in an expression of arrays, as it is
    // written.
    private Expression? FindArrayExpression(Expression expression) => expression switch
    {
        _ when IsArray(expression) || IsMade(expression) => expression,
        Expression.Unary unary => FindArrayExpression(unary.Operand),
        Expression.Binary binary => (HasArray(binary.Left) ? FindArrayExpression(binary.Left) : null) ?? FindArrayExpression(binary.Right),
        Expression.Parenthesized parenthesized => FindArrayExpression(parenthesized.Inner),
        Expression.Reference reference when IsIntrinsic(reference.Identifier) => reference.Arguments.Where(HasArray).Select(FindArrayExpression).FirstOrDefault(found => found is not null),
        _ => null,
    };

    // The loops of an assignment over arrays, with what is read before
    // them.
    private List<Construct> LowerLoops(Statement.Assignment assignment, SourceStatement first, SourceStatement source, Masking? masking = null)
    {
        _hasLowered = true;
        var plain = ToPlain(source);
        var at = new SourceLocation(source.Line, null);
        var prelude = new List<Statement>();
        var target = Stabilize(GetOperand(assignment.Target, at) ?? throw at.Error("An array is expected on the left."), prelude, target: null, at);
        var (loops, subscripts) = MakeLoops(target);
        var context = new Context(target, loops, prelude, at);
        var value = ToElement(assignment.Value, context);
        RequireVectorsApart(target, at);
        var element = new Expression.Reference(target.Symbol.Name, PlaceVectors(target, loops, subscripts, prelude, context.Temporaries, at));
        Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));

        // Under a mask the last statement of a turn, the one that stores,
        // is done only where the mask says. A mask kept beforehand is
        // read by a place of its own, which every turn moves on.
        Expression? condition = null;
        var maskPlace = masking?.Place;
        if (masking is not null && maskPlace is not null)
        {
            // The masks are asked all the same, with nothing of them
            // kept, for their shape to be set against what is stored to.
            foreach (var mask in masking.Masks)
            {
                ToElement(mask, new Context(target, loops, [], at) { IsStored = false });
            }

            condition = masking.Condition;
        }
        else if (masking is not null)
        {
            condition = ToElement(masking.Condition, context);
        }

        var lowered = prelude.Select(ToSimple).ToList();
        Construct Nest(params Statement[] body)
        {
            if (condition is null)
            {
                return ArrayStatementLowering.Nest(loops, body, plain);
            }

            Statement guarded = new Statement.LogicalIf(condition, body[^1]);
            if (maskPlace is null)
            {
                return ArrayStatementLowering.Nest(loops, [.. body[..^1], guarded], plain);
            }

            lowered.Add(ToSimple(new Statement.Assignment(maskPlace, Zero)));
            return ArrayStatementLowering.Nest(loops, [new Statement.Assignment(maskPlace, Add(maskPlace, One)), .. body[..^1], guarded], plain);
        }

        if (!context.NeedsCopy)
        {
            lowered.Add(Nest(new Statement.Assignment(element, value)));
        }
        else
        {
            // What is read may be what an earlier turn stored. So every
            // value is worked out into a temporary array first, and
            // stored from there, as the language has it.
            var copy = MakeName("T", target.Symbol.Type!.Type, isTemporary: true);
            if (target.Symbol.Type.Type == DataType.Character)
            {
                // A value is cut or padded to what it is stored to in
                // the end, so the copy's elements are as long as those.
                lowered.Add(ToSimple(MeasureText(copy, ToFirstElement(target), at)));
            }

            var place = new Expression.Name(MakeName("I", DataType.Integer));
            var kept = new Expression.Reference(copy, [place]);
            var count = loops
                .Select(GetExtent)
                .Aggregate((all, extent) => new Expression.Binary(BinaryOperator.Multiply, all, extent));
            var step = new Statement.Assignment(place, Add(place, One));
            lowered.Add(ToSimple(new Statement.TakeTemporary(copy, Fold(count, at))));
            lowered.Add(ToSimple(new Statement.Assignment(place, Zero)));
            lowered.Add(Nest(step, new Statement.Assignment(kept, value)));
            lowered.Add(ToSimple(new Statement.Assignment(place, Zero)));
            lowered.Add(Nest(step, new Statement.Assignment(element, kept)));
            lowered.Add(ToSimple(new Statement.ReleaseTemporary(copy)));
        }

        lowered.AddRange(Release(context.Temporaries).Select(ToSimple));

        lowered[0] = lowered[0] switch
        {
            Construct.Simple simple => simple with { Statement = simple.Statement with { Source = first } },
            Construct.Loop loop => loop with { Header = loop.Header with { Source = first } },
            var other => other,
        };
        return lowered;
    }

    // Statements inside the loops, the first loop innermost.
    private static Construct Nest(List<LoopAxis> loops, IReadOnlyList<Statement> body, SourceStatement plain) =>
        Nest(loops, [.. body.Select(Construct (statement) => new Construct.Simple(new ParsedStatement(statement, plain)))], plain);

    private static Construct Nest(IReadOnlyList<LoopAxis> loops, IReadOnlyList<Construct> body, SourceStatement plain)
    {
        Construct nested = null!;
        var inner = body;
        foreach (var loop in loops)
        {
            nested = new Construct.Loop(
                new ParsedStatement(new Statement.Do(null, loop.Variable.Identifier, loop.From, loop.To, null), plain),
                inner,
                new ParsedStatement(new Statement.EndDo(), plain));
            inner = [nested];
        }

        return nested;
    }

    // A loop for each dimension of what gives the loops their shape, and
    // the subscripts of its element at a turn of them. A dimension whose
    // subscripts are one apart runs over them; any other counts from
    // nothing, and its subscript is worked out from the count.
    private (List<LoopAxis> Loops, List<Expression> Subscripts) MakeLoops(ArrayOperand shaping)
    {
        var loops = new List<LoopAxis>();
        var subscripts = new List<Expression>();
        foreach (var subscript in shaping.Subscripts)
        {
            if (!subscript.IsAxis)
            {
                subscripts.Add(subscript.First);
                continue;
            }

            var loop = ToLoop(subscript);
            loops.Add(loop);
            subscripts.Add(subscript.Step is null ? loop.Variable : Add(subscript.First, new Expression.Binary(BinaryOperator.Multiply, loop.Variable, subscript.Step)));
        }

        return (loops, subscripts);
    }

    // The loop of one dimension that runs.
    private LoopAxis ToLoop(Subscript subscript)
    {
        var variable = new Expression.Name(MakeName("I", DataType.Integer));
        if (subscript.Step is null)
        {
            return new LoopAxis(variable, subscript, subscript.First, subscript.Last);
        }

        var count = new Expression.Binary(BinaryOperator.Divide, Add(Subtract(subscript.Last, subscript.First), subscript.Step), subscript.Step);
        return new LoopAxis(variable, subscript, Zero, Subtract(count, One)) { IsCounted = true };
    }

    // How many turns a loop makes.
    private static Expression GetExtent(LoopAxis loop) => Add(loop.IsCounted ? loop.To : Subtract(loop.To, loop.From), One);

    // An expression of arrays in a list that is written: the implied DO
    // over the shape of its first array, the first dimension innermost,
    // with the expression's value at one turn as its item. Nothing is
    // stored, so what is read needs no copy; a single value is read
    // before the statement, unless it names a variable of an implied DO
    // the expression stands in.
    private IOItem LowerWritten(Expression expression, List<Statement> prelude, List<string> temporaries, IReadOnlySet<string> varying, SourceLocation at)
    {
        _hasLowered = true;
        var found = FindArrayExpression(expression) ?? throw at.Error("An expression of arrays is written that has no array to take its shape from.");
        RequireNotVaried(found, varying, at);
        var made = IsMade(found) ? Materialize(found, prelude, temporaries, at) : null;
        var shaping = made ?? GetOperand(found, at) ?? throw at.Error("An expression of arrays is written whose shape is not known.");
        var (loops, _) = MakeLoops(shaping);
        var context = new Context(shaping, loops, prelude, at) { IsStored = false, Varying = varying };
        if (made is not null)
        {
            context.Made[found] = made;
        }

        IOItem item = new IOItem.Value(ToElement(expression, context));
        temporaries.AddRange(context.Temporaries);
        foreach (var loop in loops)
        {
            item = new IOItem.ImpliedDo([item], loop.Variable.Identifier, loop.From, loop.To, null);
        }

        return item;
    }

    // The single value an expression has at one turn of the loops.
    private Expression ToElement(Expression expression, Context context)
    {
        if (IsMade(expression))
        {
            RequireNotVaried(expression, context.Varying, context.At);
            return ToElement(
                context.Made.TryGetValue(expression, out var made) ? made : Materialize(expression, context.Prelude, context.Temporaries, context.At),
                context);
        }

        var stored = context.IsStored ? context.Target : null;
        if (GetOperand(expression, context.At) is { } operand)
        {
            return ToElement(Stabilize(operand, context, stored), context);
        }

        if (!HasArray(expression))
        {
            return Stabilize(expression, context, stored);
        }

        return expression switch
        {
            Expression.Unary unary => unary with { Operand = ToElement(unary.Operand, context) },
            Expression.Binary binary => binary with { Left = ToElement(binary.Left, context), Right = ToElement(binary.Right, context) },
            Expression.Parenthesized parenthesized => parenthesized with { Inner = ToElement(parenthesized.Inner, context) },
            Expression.Reference call when IsIntrinsic(call.Identifier) =>
                call with { Arguments = [.. call.Arguments.Select(argument => ToElement(argument, context))] },
            Expression.Reference call when _table.Find(call.Identifier) is { IsArray: true } =>
                throw context.At.Error($"An array is a subscript of {call.Identifier}, which is not handled yet."),
            Expression.Reference call =>
                throw context.At.Error($"A section of an array is given to {call.Identifier} in a statement over arrays, which is not handled yet."),
            _ => throw context.At.Error("A section of an array stands where it is not handled yet."),
        };
    }

    // An array worked out before its statement is worked out once. In a
    // list, given what an implied DO there varies, it would be another at
    // each turn, so that is refused.
    private void RequireNotVaried(Expression expression, IReadOnlySet<string> varying, SourceLocation at)
    {
        if (varying.Count > 0 && IsMade(expression) && NameWalker.NamesIn(expression).FirstOrDefault(varying.Contains) is { } varied)
        {
            throw at.Error($"An array worked out in a list is given {varied}, which an implied DO there varies; that is not handled yet.");
        }
    }

    // The element of an array or a section at one turn of the loops. Its
    // dimensions that run are matched with those of what is stored to, in
    // order.
    private Expression.Reference ToElement(ArrayOperand operand, Context context)
    {
        var axes = operand.Subscripts.Count(subscript => subscript.IsAxis);
        if (axes != context.Loops.Count)
        {
            throw context.At.Error(
                $"{operand.Symbol.Name} has {axes} dimension(s) here, and what is stored to has {context.Loops.Count}: the shapes do not agree.");
        }

        context.NeedsCopy |= context.IsStored && IsCopyNeeded(operand, context);
        var subscripts = new List<Expression>();
        var axis = 0;
        foreach (var subscript in operand.Subscripts)
        {
            if (!subscript.IsAxis)
            {
                subscripts.Add(subscript.First);
                continue;
            }

            var loop = context.Loops[axis++];
            RequireSameExtent(operand, subscript, loop, axis, context.At);
            subscripts.Add(subscript.Vector is null ? GetSubscript(subscript, loop, context.At) : ToVectorElement(subscript.Vector, loop, context));
        }

        return ToElementReference(operand.Symbol, subscripts);
    }

    // The element of an array at its subscripts. A temporary array of more
    // than one dimension is declared of one, so its element is the one at
    // the place it lies, counted from one, the first dimension innermost.
    private Expression.Reference ToElementReference(Symbol symbol, List<Expression> subscripts)
    {
        if (!_madeArrays.TryGetValue(symbol.Name, out var made) || made.Dimensions.Count < 2)
        {
            return new Expression.Reference(symbol.Name, subscripts);
        }

        Expression place = Subtract(subscripts[^1], One);
        for (var index = subscripts.Count - 2; index >= 0; index--)
        {
            var within = index == 0 ? subscripts[0] : Subtract(subscripts[index], One);
            var extent = made.Dimensions[index].Upper
                ?? throw new InvalidOperationException($"The temporary array {symbol.Name} has no extent in dimension {index + 1}, which every one of more than one dimension is given.");
            place = Add(new Expression.Binary(BinaryOperator.Multiply, place, extent), within);
        }

        return new Expression.Reference(symbol.Name, [place]);
    }

    // The subscript of a dimension that runs, at a turn of its loop: its
    // first and so many steps on.
    private Expression GetSubscript(Subscript subscript, LoopAxis loop, SourceLocation at)
    {
        if (loop.IsCounted)
        {
            return Add(subscript.First, subscript.Step is null ? loop.Variable : new Expression.Binary(BinaryOperator.Multiply, loop.Variable, subscript.Step));
        }

        // The loop runs over the subscripts of what is stored to, so the
        // turn is its variable less the first of those.
        if (subscript.Step is not null)
        {
            return Add(subscript.First, new Expression.Binary(BinaryOperator.Multiply, Subtract(loop.Variable, loop.From), subscript.Step));
        }

        var apart = ToLinear(subscript.First, at).Subtract(ToLinear(loop.From, at));
        if (!apart.IsConstant)
        {
            return Add(Subtract(loop.Variable, loop.From), subscript.First);
        }

        var distance = new Expression.Literal(DataType.Integer, Math.Abs(apart.Constant).ToString(CultureInfo.InvariantCulture));
        return apart.Constant switch
        {
            0 => loop.Variable,
            > 0 => Add(loop.Variable, distance),
            _ => Subtract(loop.Variable, distance),
        };
    }

    // Where both are known when translating, a dimension has as many
    // elements as the one it is stored to.
    private void RequireSameExtent(ArrayOperand operand, Subscript subscript, LoopAxis loop, int dimension, SourceLocation at)
    {
        if (subscript.Step is not null || loop.Stored.Step is not null)
        {
            return;
        }

        var here = ToLinear(subscript.Last, at).Subtract(ToLinear(subscript.First, at));
        var stored = ToLinear(loop.Stored.Last, at).Subtract(ToLinear(loop.Stored.First, at));
        var apart = here.Subtract(stored);
        if (apart.IsConstant && apart.Constant != 0)
        {
            var known = here.IsConstant && stored.IsConstant
                ? $"{here.Constant + 1} element(s) where {stored.Constant + 1} are stored to"
                : $"{Math.Abs(apart.Constant)} element(s) {(apart.Constant > 0 ? "more" : "fewer")} than are stored to";
            throw at.Error($"{operand.Symbol.Name} has {known}, in dimension {dimension} of the statement: the shapes do not agree.");
        }
    }

    // The array stored to may stand on the right where no turn of the
    // loops reads an element an earlier turn stored. That is so where a
    // single subscript of the two is known to differ, which keeps them
    // apart; where every dimension that runs is written as the stored
    // one's, the others being single subscripts that are either all the
    // same or keep the two apart; and where one dimension runs, by ones,
    // from no earlier than the stored one does, so that what is read
    // lies at or past what is being stored.
    private bool IsCopyNeeded(ArrayOperand operand, Context context)
    {
        var target = context.Target;
        if (operand.Symbol.Name != target.Symbol.Name)
        {
            // Two arrays that share storage may lie over each other
            // anyhow.
            return _equivalenced.Contains(operand.Symbol.Name) && _equivalenced.Contains(target.Symbol.Name);
        }

        var pairs = operand.Subscripts.Zip(target.Subscripts).ToList();
        var isAlike = pairs.TrueForAll(pair => pair.First.IsAxis == pair.Second.IsAxis);
        var isApart = pairs.Exists(pair => !pair.First.IsAxis && !pair.Second.IsAxis
            && ToLinear(pair.First.First, context.At).Subtract(ToLinear(pair.Second.First, context.At)) is { IsConstant: true, Constant: not 0 });
        var isSame = isAlike && pairs.TrueForAll(pair => !pair.First.IsAxis
            || (IsWrittenAlike(pair.First.First, pair.Second.First) && IsWrittenAlike(pair.First.Step, pair.Second.Step) && IsWrittenAlike(pair.First.Vector, pair.Second.Vector)));
        var running = pairs.Where(pair => pair.First.IsAxis).ToList();
        var isAhead = isAlike && running is [{ First: { Step: null, Vector: null }, Second: { Step: null, Vector: null } } only]
            && ToLinear(only.First.First, context.At).Subtract(ToLinear(only.Second.First, context.At)) is { IsConstant: true, Constant: >= 0 };
        return !isApart && !isSame && !isAhead;
    }

    private static bool IsWrittenAlike(Expression? left, Expression? right) =>
        (left is null && right is null) || (left is not null && right is not null && ExpressionKey.Of(left) == ExpressionKey.Of(right));

    private LinearForm ToLinear(Expression expression, SourceLocation at) => LinearForm.Make(expression, _constants, at.Line);

    // An array's subscripts with each made plainly the same at every
    // turn.
    private ArrayOperand Stabilize(ArrayOperand operand, List<Statement> prelude, ArrayOperand? target, SourceLocation at) =>
        operand with
        {
            Subscripts =
            [
                .. operand.Subscripts.Select(subscript =>
                {
                    var first = Stabilize(subscript.First, prelude, target, at);
                    return subscript with
                    {
                        First = first,
                        Last = subscript.IsAxis ? Stabilize(subscript.Last, prelude, target, at) : first,
                        Step = subscript.Step is null ? null : Stabilize(subscript.Step, prelude, target, at),
                    };
                }),
            ],
        };

    // The same, in the statement a context is of: a value that names
    // what takes other values as the statement runs stays where it is.
    private ArrayOperand Stabilize(ArrayOperand operand, Context context, ArrayOperand? target) =>
        context.Varying.Count > 0 && GetNames(operand).Any(context.Varying.Contains)
            ? operand
            : Stabilize(operand, context.Prelude, target, context.At);

    private Expression Stabilize(Expression expression, Context context, ArrayOperand? target)
    {
        if (context.Varying.Count > 0 && NameWalker.NamesIn(expression).Any(context.Varying.Contains))
        {
            return expression;
        }

        // Text that reads what the statement stores to is not the same
        // at every turn where it stands: it is kept in memory taken for
        // it, as long as it is.
        if (target is not null
            && !IsStable(expression)
            && NameWalker.NamesIn(expression).Contains(target.Symbol.Name)
            && ResolveType(expression, context.At) == DataType.Character)
        {
            var kept = TakeTemporary(DataType.Character, One, context.Prelude, context.Temporaries, context.At, expression);
            var place = new Expression.Reference(kept.Symbol.Name, [One]);
            context.Prelude.Add(new Statement.Assignment(place, expression));
            return place;
        }

        return Stabilize(expression, context.Prelude, target, context.At);
    }

    private static IEnumerable<string> GetNames(ArrayOperand operand) =>
        operand.Subscripts.SelectMany(subscript => NameWalker.NamesIn(subscript.First).Concat(NameWalker.NamesIn(subscript.Last)).Concat(NameWalker.NamesIn(subscript.Step)));

    // A single value read into a variable before the loops, unless it is
    // plainly the same at every turn.
    private Expression Stabilize(Expression expression, List<Statement> prelude, ArrayOperand? target, SourceLocation at)
    {
        if (IsStable(expression))
        {
            return expression;
        }

        var type = ResolveType(expression, at);
        if (type == DataType.Character)
        {
            // Text has a length a variable made here would have to be
            // given. It is left where it stands, which is right as long
            // as no turn of the loops can change it.
            var names = NameWalker.NamesIn(expression).ToList();
            return target is not null && names.Contains(target.Symbol.Name)
                ? throw at.Error($"Text read from {target.Symbol.Name}, which the statement stores to, is not handled yet.")
                : expression;
        }

        var name = MakeName("T", type);
        prelude.Add(new Statement.Assignment(new Expression.Name(name), expression));
        return new Expression.Name(name);
    }

    // A name no name of the unit is, for a variable of a type.
    private string MakeName(string prefix, DataType type, bool isTemporary = false)
    {
        for (var number = _made.Count + 1; ; number++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"{prefix}_{number}");
            if (_table.Find(name) is null && _made.TrueForAll(made => made.Name != name))
            {
                _made.Add((name, type, isTemporary));
                return name;
            }
        }
    }

    // The variables made are declared before the first statement that
    // does something.
    private List<Construct> DeclareMade(List<Construct> body)
    {
        var first = body.FindIndex(construct => construct is not Construct.Simple { Statement: var parsed } || !IsSpecification(parsed));
        var source = ToPlain(body[first] switch
        {
            Construct.Simple simple => simple.Statement.Source,
            Construct.If block => block.Branches[0].Header.Source,
            Construct.Loop loop => loop.Header.Source,
            _ => _table.Unit.End.Source,
        });
        var declarations = _made
            .GroupBy(made => made.Type)
            .Select(Construct (group) => new Construct.Simple(new ParsedStatement(
                new Statement.TypeDeclaration(
                    new TypeSpecification(group.Key, null),
                    [.. group.Select(ToEntity)]),
                source)));
        body.InsertRange(first, declarations);
        return body;
    }

    // A variable made, as its declaration names it: a temporary array
    // with no upper bound, and one of text with the length made for it.
    private DeclaredEntity ToEntity((string Name, DataType Type, bool IsTemporary) made) => new(
        made.Name,
        made.IsTemporary ? [new DimensionBound(null, null)] : [],
        _textLengths.TryGetValue(made.Name, out var length) ? new LengthSpecification(length) : null);

    private bool IsSpecification(ParsedStatement parsed) => parsed.Statement
        is Statement.TypeDeclaration or Statement.Dimension or Statement.Parameter or Statement.ImplicitNone or Statement.Implicit
        or Statement.Save or Statement.Common or Statement.External or Statement.Intrinsic or Statement.Include or Statement.Data
        or Statement.Equivalence or Statement.FormatSpecification
        || _table.StatementFunctions.Contains(parsed);

    private bool IsIntrinsic(string name) =>
        Intrinsics.Contains(name) && _table.Find(name) is null or { IsArray: false, IsExternal: false, IsStatementFunction: false, IsDummyArgument: false };

    private bool IsArray(Expression expression) => expression switch
    {
        Expression.Name name => FindSymbol(name.Identifier) is { IsArray: true, Kind: SymbolKind.Variable },
        Expression.Substring { Target: Expression.Name name } => _table.Find(name.Identifier) is { IsArray: true },
        Expression.Reference reference => FindSymbol(reference.Identifier) is { IsArray: true } && reference.Arguments.Any(argument => argument is Expression.Range || IsVector(argument)),
        _ => false,
    };

    // Whether an expression has an array or a section in it that makes
    // it one value for each turn of the loops. A whole array given to a
    // function of the program's is passed as FORTRAN 77 passes one, and
    // is not such; nor is one given to a function that asks about its
    // argument, its length or its type, and gives one answer.
    private bool HasArray(Expression? expression) => expression switch
    {
        null or Expression.Literal or Expression.ComplexLiteral => false,
        Expression.Range or Expression.ArrayConstructor or Expression.ImpliedDo => true,
        Expression.NamedArgument named => HasArray(named.Value),
        _ when IsArray(expression) || IsTransfer(expression) => true,
        Expression.Name => false,
        Expression.Unary unary => HasArray(unary.Operand),
        Expression.Binary binary => HasArray(binary.Left) || HasArray(binary.Right),
        Expression.Parenthesized parenthesized => HasArray(parenthesized.Inner),
        Expression.Substring substring => HasArray(substring.Target) || HasArray(substring.First) || HasArray(substring.Last),
        Expression.Reference reference when IsIntrinsic(reference.Identifier) && (reference.Identifier == "LEN" || NumericInquiry.Contains(reference.Identifier)) => false,
        Expression.Reference reference when IsIntrinsic(reference.Identifier) && ArrayInquiry.Contains(reference.Identifier) && ArrayInquiry.GivesOneValue(reference) => false,
        Expression.Reference reference when IsIntrinsic(reference.Identifier) || _table.Find(reference.Identifier) is { IsArray: true } =>
            reference.Arguments.Any(HasArray),
        Expression.Reference reference => reference.Arguments.Any(argument => argument is not Expression.Name && HasArray(argument)),
        _ => false,
    };

    // An array as it stands in a statement over arrays: every dimension
    // either runs, from a first subscript to a last, or has one
    // subscript. A whole array runs in all of them, over its bounds.
    private ArrayOperand? GetOperand(Expression expression, SourceLocation at)
    {
        if (!IsArray(expression))
        {
            return null;
        }

        var (name, written) = expression switch
        {
            Expression.Name whole => (whole.Identifier, (IReadOnlyList<Expression>?)null),
            Expression.Substring { Target: Expression.Name of } range => (of.Identifier, [new Expression.Range(range.First, range.Last, null)]),
            Expression.Reference reference => (reference.Identifier, reference.Arguments),
            _ => throw new ArgumentOutOfRangeException(nameof(expression)),
        };
        var symbol = FindSymbol(name) ?? throw new ArgumentOutOfRangeException(nameof(expression));
        if (written is not null && written.Count != symbol.Dimensions.Count)
        {
            throw at.Error($"{name} has {symbol.Dimensions.Count} dimension(s), and {written.Count} subscript(s) are written.");
        }

        var subscripts = new List<Subscript>();
        for (var index = 0; index < symbol.Dimensions.Count; index++)
        {
            var bound = symbol.Dimensions[index];
            switch (written?[index])
            {
                case null:
                    subscripts.Add(new Subscript(
                        bound.Lower ?? One,
                        bound.Upper ?? throw at.Error($"{symbol.Name} has no upper bound in its last dimension, so the whole of it is not known and cannot stand in a statement over arrays."),
                        null,
                        IsAxis: true));
                    break;
                case Expression.Range range:
                    subscripts.Add(new Subscript(range.First ?? bound.Lower ?? One, range.Last ?? RequireUpper(symbol, bound, at), range.Step, IsAxis: true));
                    break;
                case var vector when IsVector(vector):
                    subscripts.Add(ToVectorAxis(vector, symbol, at));
                    break;
                case var single:
                    subscripts.Add(new Subscript(single, single, null, IsAxis: false));
                    break;
            }
        }

        return new ArrayOperand(symbol, subscripts);
    }

    private static Expression RequireUpper(Symbol symbol, DimensionBound bound, SourceLocation at) =>
        bound.Upper ?? throw at.Error($"{symbol.Name} has no upper bound in its last dimension, so a section of it has to say where it ends.");

    // One dimension of an array in a statement: where it runs from and
    // to and by how much, or its one subscript, which is then both.
    private sealed record Subscript(Expression First, Expression Last, Expression? Step, bool IsAxis)
    {
        // The array of places the dimension is given by, where it is
        // given by one: it then runs from one to as many as that has.
        public Expression? Vector { get; init; }
    }

    private sealed record ArrayOperand(Symbol Symbol, IReadOnlyList<Subscript> Subscripts);

    // The loop of one dimension of what is stored to: its variable, what
    // it runs from and to, and the dimension. One that is counted runs
    // from nothing, and a subscript is its first and so many steps.
    private sealed record LoopAxis(Expression.Name Variable, Subscript Stored, Expression From, Expression To)
    {
        public bool IsCounted { get; init; }
    }

    private sealed record Context(ArrayOperand Target, IReadOnlyList<LoopAxis> Loops, List<Statement> Prelude, SourceLocation At)
    {
        // Whether a turn of the loops may read what an earlier turn
        // stored, so that the values are to be worked out first.
        public bool NeedsCopy { get; set; }

        // The temporary arrays taken for the statement, in the order
        // they were taken.
        public List<string> Temporaries { get; } = [];

        // Whether the statement stores to Target, as an assignment does;
        // what is written out only gives its loops their shape.
        public bool IsStored { get; init; } = true;

        // Names that take other values as the statement runs, the
        // variables of the implied DO a list puts the expression in: a
        // value that names one is not read beforehand.
        public IReadOnlySet<string> Varying { get; init; } = new HashSet<string>(StringComparer.Ordinal);

        // Arrays already worked out into temporary arrays, by the
        // expression they were written as.
        public Dictionary<Expression, ArrayOperand> Made { get; } = new(ReferenceEqualityComparer.Instance);
    }
}
