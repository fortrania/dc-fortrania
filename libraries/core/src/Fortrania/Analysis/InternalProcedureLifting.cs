using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Writes a unit that has procedures of its own after <c>CONTAINS</c> as
/// the unit without them and each of them as a unit beside it, under a
/// name no program can write, so that everything after it finds program
/// units side by side, as FORTRAN 77 has them.
/// </summary>
/// <remarks>
/// A procedure inside another sees what that one has. Of that it keeps
/// what the unit brings in by <c>USE</c>, how the unit types a name
/// that is not declared, and the named constants of the unit it names,
/// which are written into it: a constant is the same wherever it is
/// declared. A variable of the unit it names is given to it at every
/// call, as one more argument after its own: FORTRAN passes an argument
/// by its address, so the procedure reads and stores the unit's own
/// variable, which is what the language has it do.
/// </remarks>
internal static class InternalProcedureLifting
{
    /// <summary>Gives the name a procedure inside another is known by among the procedures of a translation.</summary>
    /// <param name="host">The name of the unit it stands in, in upper case.</param>
    /// <param name="name">Its own name, in upper case.</param>
    /// <returns>The name, which no program can write: a name of the language as it is read here has no small letter.</returns>
    public static string GetLiftedName(string host, string name) => $"{host}_inner_{name}";

    /// <summary>Gives the statements of a unit that declare, without those that do something as the program runs.</summary>
    /// <param name="unit">The unit.</param>
    /// <returns>The unit with its declarations alone, from which how it is called is found before its statements can be read.</returns>
    public static ProgramUnit KeepDeclarations(ProgramUnit unit) => unit with { Body = [.. unit.Body.Where(IsDeclaration)] };

    /// <summary>Gives a unit without the procedures it holds, and each of those as a unit of its own.</summary>
    /// <param name="unit">A unit that holds procedures.</param>
    /// <param name="build">What gathers the names of a unit.</param>
    /// <param name="getOrigin">What says where a procedure made here is from, by its new name, for a unit that stands in a module; nothing for one that stands in none.</param>
    /// <param name="mainProgramName">The name a main program that is given none is written under, which the procedures it holds are named after.</param>
    /// <returns>The unit first, then the procedures it held, in their order.</returns>
    /// <exception cref="FortranAnalysisException">A procedure names what the unit has, or is of a kind not handled yet.</exception>
    public static IReadOnlyList<ProgramUnit> Lift(ProgramUnit unit, Func<ProgramUnit, SymbolTable> build, Func<string, ModuleOrigin?> getOrigin, string mainProgramName)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(getOrigin);
        var host = GetName(unit) ?? mainProgramName;

        var renamed = new Dictionary<string, string>(StringComparer.Ordinal);
        var held = new List<(ProgramUnit Unit, string Name)>();
        foreach (var inner in unit.Contained)
        {
            var line = new SourceLocation((inner.Header ?? inner.End).Source.Line, null);
            if (inner.Contained.Count > 0)
            {
                throw line.Error($"A procedure inside {host} has procedures of its own, which the language does not allow.");
            }

            var name = GetName(inner) ?? throw line.Error($"What stands inside {host} after CONTAINS is no subroutine and no function.");
            if (!renamed.TryAdd(name, GetLiftedName(host, name)))
            {
                throw line.Error($"{host} has two procedures of the name {name} inside it.");
            }

            held.Add((inner, name));
        }

        // What a procedure inside the unit keeps of it: what the unit
        // brings in, and how it types a name, unless the procedure says
        // that itself.
        var uses = unit.Body
            .Where(construct => construct is Construct.Simple { Statement.Statement: Statement.Use })
            .Select(Construct (construct) => construct is Construct.Simple { Statement: { Statement: Statement.Use use } parsed } simple
                ? simple with { Statement = parsed with { Statement = use with { IsInherited = true } } }
                : construct)
            .ToList();
        var typing = unit.Body.Where(construct => construct is Construct.Simple { Statement.Statement: Statement.ImplicitNone or Statement.Implicit }).ToList();

        var constants = GetConstants(unit);

        // The variables of the unit each procedure is given, by the
        // procedure's own name.
        var variables = GetVariables(unit, [.. constants.Select(constant => constant.Name)]);
        var handed = GiveVariables(held, variables);
        RequireNotPassed(unit, held, handed, host);

        var lifted = new List<(string Name, ProgramUnit Unit, HashSet<string> Own, ProcedureInterface Interface, LengthSpecification? Length)>();
        foreach (var (inner, name) in held)
        {
            var own = UseLowering.GetOwnNames(inner);
            var hasTyping = inner.Body.Any(construct => construct is Construct.Simple { Statement.Statement: Statement.ImplicitNone or Statement.Implicit });

            // A name the procedure declares itself is its own, whatever
            // stands beside it under that name.
            var seen = renamed.Where(pair => pair.Key == name || !own.Contains(pair.Key)).ToDictionary(StringComparer.Ordinal);

            // The constants of the unit the procedure names, and those
            // they are given by, stand before its own declarations, which
            // may be of a kind one of them says.
            var first = inner.Body
                .TakeWhile(construct => construct is Construct.Simple { Statement.Statement: Statement.Use or Statement.ImplicitNone or Statement.Implicit })
                .Count();

            // The variables of the unit it is given are arguments after
            // its own, declared as the unit declares them; and a call it
            // makes of a procedure beside it gives that one its own.
            //
            // One it only hands on may have the name of a variable of its
            // own, which hides the unit's from it: it then takes the
            // unit's under a name no program writes, and hands that on.
            var passed = handed.Where(pair => pair.Key == name || !own.Contains(pair.Key)).ToDictionary(StringComparer.Ordinal);
            var spelled = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var variable in handed[name])
            {
                var spelling = variable;
                while (own.Contains(spelling) || spelled.ContainsValue(spelling))
                {
                    spelling = spelling == variable ? $"{variable}_of_{host}" : spelling + "_";
                }

                spelled[variable] = spelling;
            }

            var taking = AddArguments(
                inner with
                {
                    Header = AddParameters(inner.Header, [.. handed[name].Select(variable => spelled[variable])]),
                    Body = [.. inner.Body.Take(first), .. handed[name].Select(variable => Redeclare(variables[variable], spelled[variable])), .. inner.Body.Skip(first)],
                },
                passed,
                variable => spelled[variable]);
            own.UnionWith(spelled.Values);
            var kept = KeepConstants(constants, taking, own);
            own.UnionWith(kept.Select(constant => constant.Name));
            var whole = taking with
            {
                Body = [.. uses, .. hasTyping ? [] : typing, .. taking.Body.Take(first), .. kept.SelectMany(constant => constant.Declared), .. taking.Body.Skip(first)],
                Contained = [],
            };

            // How it is called is found under its own name: a function
            // that is given no type has the one its first letter says,
            // and is given that one in so many words under the new name.
            var declared = build(KeepDeclarations(whole));
            var called = UnitSummarizer.Summarize(declared).EntryPoints[0] with { Name = renamed[name] };
            var written = Rename(whole, seen);

            // What holds the result is typed where it is declared: the
            // function, or the name RESULT gives the result.
            var result = inner.Header?.Statement is Statement.Function { Result: { } named } ? named : name;
            var isTyped = inner.Body.Any(construct =>
                construct is Construct.Simple { Statement.Statement: Statement.TypeDeclaration declaration } && declaration.Entities.Any(entity => entity.Name == result));
            if (written.Header is { Statement: Statement.Function { ReturnType: null } function } header && !isTyped && called.ResultType is { } given)
            {
                written = written with { Header = header with { Statement = function with { ReturnType = new TypeSpecification(given, null) } } };
            }

            var length = called.ResultType is DataType.Character
                ? FunctionResultLength.ToSpecification(FunctionResultLength.Get(declared, name, $"a function inside {host}", "a function inside another"))
                : null;
            lifted.Add((name, written, own, called, length));
        }

        // Each is declared wherever it can be called: in the unit, and in
        // the procedures beside it.
        var outer = Declare(Rename(AddArguments(unit with { Contained = [] }, handed, variable => variable), renamed), lifted.Select(one => (one.Interface, one.Length)), getOrigin);
        var table = build(outer);

        // What was taken for a variable of the unit by how it is declared
        // is one by what the unit's names come to as well.
        foreach (var variable in handed.Values.SelectMany(names => names).Distinct(StringComparer.Ordinal))
        {
            if (table.Find(variable) is not { Kind: SymbolKind.Variable, IsStatementFunction: false })
            {
                throw new SourceLocation((unit.Header ?? unit.End).Source.Line, null).Error(
                    $"{variable} of {host} is named by a procedure inside it, and is no variable there; a procedure inside another that uses what that one has, other than its variables and constants, is not handled yet.");
            }
        }

        var units = new List<ProgramUnit> { outer };
        foreach (var (name, written, own, _, _) in lifted)
        {
            var inner = held.First(one => one.Name == name).Unit;
            foreach (var used in inner.Body.SelectMany(NameWalker.NamesIn).Distinct(StringComparer.Ordinal))
            {
                if (!own.Contains(used)
                    && !renamed.ContainsKey(used)
                    && table.Find(used) is { Origin: null, Kind: SymbolKind.Variable or SymbolKind.Constant or SymbolKind.StatementFunction })
                {
                    throw new SourceLocation((inner.Header ?? inner.End).Source.Line, null).Error(
                        $"{name}, a procedure inside {host}, names {used} of {host}; a procedure inside another that uses what that one has is not handled yet.");
                }
            }

            units.Add(Declare(written, lifted.Where(one => one.Name != name).Select(one => (one.Interface, one.Length)), getOrigin));
        }

        return units;
    }

    // The variables a unit declares by a type, each with the statement
    // that declares it by itself: its type, its bounds and its length,
    // and none of what it is given or how long it is kept, which are the
    // unit's. One whose bounds or length are not the same wherever they
    // are written, since they name another variable of the unit, has no
    // such statement, and nor has an allocatable array, which is more
    // than its address.
    private static Dictionary<string, Construct> GetVariables(ProgramUnit unit, HashSet<string> constants)
    {
        var bounds = new Dictionary<string, IReadOnlyList<DimensionBound>>(StringComparer.Ordinal);
        foreach (var construct in unit.Body)
        {
            if (construct is Construct.Simple { Statement.Statement: Statement.Dimension dimension })
            {
                foreach (var entity in dimension.Entities)
                {
                    bounds[entity.Name] = entity.Dimensions;
                }
            }
        }

        var variables = new Dictionary<string, Construct>(StringComparer.Ordinal);
        foreach (var construct in unit.Body)
        {
            if (construct is not Construct.Simple { Statement: { Statement: Statement.TypeDeclaration { Constants.Count: 0, IsExternal: false, IsAllocatable: false } declaration } parsed })
            {
                continue;
            }

            var plain = parsed.Source with { Label = null, LeadingComments = [], InteriorComments = [] };
            foreach (var entity in declaration.Entities.Where(entity => !constants.Contains(entity.Name)))
            {
                var alone = entity.Dimensions.Count == 0 && bounds.TryGetValue(entity.Name, out var declared) ? entity with { Dimensions = declared } : entity;
                variables[entity.Name] = new Construct.Simple(new ParsedStatement(
                    new Statement.TypeDeclaration(declaration.Type, [alone]),
                    plain));
            }
        }

        // A name with no bounds that is assigned to with arguments is a
        // statement function, and no variable.
        foreach (var construct in unit.Body)
        {
            if (construct is Construct.Simple { Statement.Statement: Statement.Assignment { Target: Expression.Reference defined } }
                && variables.TryGetValue(defined.Identifier, out var declared)
                && declared is Construct.Simple { Statement.Statement: Statement.TypeDeclaration { Entities: [{ Dimensions.Count: 0 }] } })
            {
                variables.Remove(defined.Identifier);
            }
        }

        // A bound or a length that names a variable of the unit.
        foreach (var name in variables.Keys.ToList())
        {
            var named = GetNames([variables[name]]);
            named.Remove(name);
            if (named.Overlaps(variables.Keys))
            {
                variables.Remove(name);
            }
        }

        return variables;
    }

    // The variables of the unit each procedure inside it is to be given:
    // those it names without declaring the name itself, and those a
    // procedure beside it that it calls is given, which it hands on. In
    // the order the unit declares them.
    private static Dictionary<string, List<string>> GiveVariables(List<(ProgramUnit Unit, string Name)> held, Dictionary<string, Construct> variables)
    {
        var order = variables.Keys.Select((name, index) => (name, index)).ToDictionary(pair => pair.name, pair => pair.index, StringComparer.Ordinal);
        var named = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var taken = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var (inner, name) in held)
        {
            var names = GetNames([.. inner.Header is { } header ? [new Construct.Simple(header)] : Array.Empty<Construct>(), .. inner.Body]);
            names.ExceptWith(UseLowering.GetOwnNames(inner));
            named[name] = names;
            taken[name] = [.. names.Where(variables.ContainsKey)];
        }

        // What one is given, every one that calls it is given too, until
        // nothing more is added.
        for (var hasGrown = true; hasGrown;)
        {
            hasGrown = false;
            foreach (var (_, name) in held)
            {
                foreach (var called in named[name].Where(called => called != name && taken.ContainsKey(called)))
                {
                    var before = taken[name].Count;
                    taken[name].UnionWith(taken[called]);
                    hasGrown |= taken[name].Count != before;
                }
            }
        }

        return taken.ToDictionary(pair => pair.Key, pair => pair.Value.OrderBy(variable => order[variable]).ToList(), StringComparer.Ordinal);
    }

    // A procedure that is given variables of the unit is called and never
    // passed: whatever was given it as a procedure would call it without
    // them.
    private static void RequireNotPassed(ProgramUnit unit, List<(ProgramUnit Unit, string Name)> held, Dictionary<string, List<string>> given, string host)
    {
        var taking = given.Where(pair => pair.Value.Count > 0).Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal);
        if (taking.Count == 0)
        {
            return;
        }

        void Check(ProgramUnit within, string? self)
        {
            var own = self is null ? [] : UseLowering.GetOwnNames(within);
            Expression? Find(Expression part) => part is Expression.Name { Identifier: var name } && taking.Contains(name) && name != self && !own.Contains(name)
                ? throw new SourceLocation((within.Header ?? within.End).Source.Line, null).Error(
                    $"{name}, a procedure inside {host}, uses variables of {host} and is passed as an argument, which is not handled yet.")
                : null;
            SyntaxRewriter.Rewrite(within.Body, parsed =>
            {
                SyntaxRewriter.Rewrite(parsed.Statement, expression => SyntaxRewriter.Rewrite(expression, Find));
                return parsed;
            });
        }

        Check(unit, null);
        foreach (var (inner, name) in held)
        {
            Check(inner, name);
        }
    }

    // A heading with more arguments after its own.
    private static ParsedStatement? AddParameters(ParsedStatement? header, List<string> more) => header?.Statement switch
    {
        _ when more.Count == 0 => header,
        Statement.Subroutine subroutine => header with { Statement = subroutine with { Parameters = [.. subroutine.Parameters, .. more] } },
        Statement.Function function => header with { Statement = function with { Parameters = [.. function.Parameters, .. more] } },
        _ => header,
    };

    // The statement that declares a variable, under another name.
    private static Construct Redeclare(Construct declared, string name) =>
        declared is Construct.Simple { Statement: { Statement: Statement.TypeDeclaration { Entities: [var entity] } declaration } parsed } && entity.Name != name
            ? new Construct.Simple(parsed with { Statement = declaration with { Entities = [entity with { Name = name }] } })
            : declared;

    // A unit with each call and reference of a procedure that is given
    // variables giving them, after the arguments it has, each under the
    // name the unit has it by.
    private static ProgramUnit AddArguments(ProgramUnit unit, Dictionary<string, List<string>> given, Func<string, string> spell)
    {
        IEnumerable<Expression> Get(string name) => given[name].Select(Expression (variable) => new Expression.Name(spell(variable)));

        bool IsGiven(string name) => given.TryGetValue(name, out var names) && names.Count > 0;

        Expression? Replace(Expression part) => part is Expression.Reference reference && IsGiven(reference.Identifier)
            ? reference with { Arguments = [.. reference.Arguments.Select(argument => SyntaxRewriter.Rewrite(argument, Replace)), .. Get(reference.Identifier)] }
            : null;

        Statement.Call Give(Statement.Call call) => IsGiven(call.Name) ? call with { Arguments = [.. call.Arguments, .. Get(call.Name)] } : call;

        Statement Write(Statement statement) => SyntaxRewriter.Rewrite(
            statement switch
            {
                Statement.Call call => Give(call),
                Statement.LogicalIf { Body: Statement.Call call } logical => logical with { Body = Give(call) },
                _ => statement,
            },
            expression => SyntaxRewriter.Rewrite(expression, Replace));

        return given.Values.All(names => names.Count == 0)
            ? unit
            : unit with { Body = SyntaxRewriter.Rewrite(unit.Body, parsed => parsed with { Statement = Write(parsed.Statement) }) };
    }

    // The named constants a unit declares itself, in their order, each
    // with the statements that make it one by themselves: its type with
    // its value, or its type where it has one and its PARAMETER.
    private static List<(string Name, IReadOnlyList<Construct> Declared)> GetConstants(ProgramUnit unit)
    {
        var constants = new List<(string Name, IReadOnlyList<Construct> Declared)>();
        var typed = new Dictionary<string, Construct>(StringComparer.Ordinal);
        foreach (var construct in unit.Body)
        {
            if (construct is not Construct.Simple { Statement: var parsed })
            {
                continue;
            }

            var plain = parsed.Source with { Label = null, LeadingComments = [], InteriorComments = [] };
            Construct ToSimple(Statement statement) => new Construct.Simple(new ParsedStatement(statement, plain));
            switch (parsed.Statement)
            {
                case Statement.TypeDeclaration { Constants.Count: > 0 } declaration:
                    constants.AddRange(declaration.Entities.Zip(declaration.Constants).Select(pair =>
                        (pair.First.Name, (IReadOnlyList<Construct>)[ToSimple(declaration with { Entities = [pair.First], Constants = [pair.Second] })])));
                    break;
                case Statement.TypeDeclaration { Initials.Count: 0, IsExternal: false, IsAllocatable: false } declaration:
                    foreach (var entity in declaration.Entities)
                    {
                        typed[entity.Name] = ToSimple(declaration with { Entities = [entity] });
                    }

                    break;
                case Statement.Parameter parameter:
                    constants.AddRange(parameter.Constants.Select(constant =>
                        (constant.Name, (IReadOnlyList<Construct>)[.. typed.TryGetValue(constant.Name, out var type) ? [type] : Array.Empty<Construct>(), ToSimple(new Statement.Parameter([constant]))])));
                    break;
            }
        }

        return constants;
    }

    // Those of a unit's constants a procedure inside it names without
    // declaring the name itself, and those such a constant is given by,
    // in the unit's order.
    private static List<(string Name, IReadOnlyList<Construct> Declared)> KeepConstants(
        List<(string Name, IReadOnlyList<Construct> Declared)> constants,
        ProgramUnit inner,
        HashSet<string> own)
    {
        var wanted = GetNames([.. inner.Header is { } header ? [new Construct.Simple(header)] : Array.Empty<Construct>(), .. inner.Body]);
        wanted.ExceptWith(own);
        var kept = new HashSet<string>(StringComparer.Ordinal);

        // A constant is given by those before it, so one pass from the
        // last to the first finds every one that is needed.
        for (var index = constants.Count - 1; index >= 0; index--)
        {
            var (name, declared) = constants[index];
            if (wanted.Contains(name) && !own.Contains(name) && kept.Add(name))
            {
                wanted.UnionWith(GetNames(declared));
            }
        }

        return [.. constants.Where(constant => kept.Contains(constant.Name))];
    }

    // Every name statements have in them: in their expressions, in the
    // kinds of their types, and as the kind of a number.
    private static HashSet<string> GetNames(IReadOnlyList<Construct> body)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        Expression? Note(Expression part)
        {
            if (part is Expression.Literal { Kind: { } kind })
            {
                names.Add(kind);
            }

            return null;
        }

        SyntaxRewriter.Rewrite(body, parsed =>
        {
            names.UnionWith(NameWalker.NamesIn(parsed.Statement));
            var type = parsed.Statement switch
            {
                Statement.TypeDeclaration declaration => declaration.Type,
                Statement.Function function => function.ReturnType,
                _ => null,
            };
            names.UnionWith(NameWalker.NamesIn(type?.Kind));
            names.UnionWith(NameWalker.NamesIn(type?.Length?.Value));

            // The bounds and the lengths of what a statement declares.
            var entities = parsed.Statement switch
            {
                Statement.TypeDeclaration declaration => declaration.Entities,
                Statement.Dimension dimension => dimension.Entities,
                _ => [],
            };
            foreach (var entity in entities)
            {
                names.Add(entity.Name);
                names.UnionWith(entity.Dimensions.SelectMany(bound => NameWalker.NamesIn(bound.Lower).Concat(NameWalker.NamesIn(bound.Upper))));
                names.UnionWith(NameWalker.NamesIn(entity.Length?.Value));
            }

            SyntaxRewriter.Rewrite(parsed.Statement, expression => SyntaxRewriter.Rewrite(expression, Note));
            return parsed;
        });
        return names;
    }

    private static string? GetName(ProgramUnit unit) => unit.Header?.Statement switch
    {
        Statement.Subroutine subroutine => subroutine.Name,
        Statement.Function function => function.Name,
        Statement.Program program => program.Name,
        _ => null,
    };

    private static bool IsDeclaration(Construct construct) => construct is Construct.Simple
    {
        Statement.Statement: Statement.TypeDeclaration or Statement.Dimension or Statement.Parameter or Statement.ImplicitNone or Statement.Implicit
            or Statement.Save or Statement.External or Statement.Intrinsic or Statement.Include or Statement.Use,
    };

    // A unit with procedures declared as those of other units are: a
    // function with its type, and each with where it is from. They stand
    // after what the unit brings in and how it types names, which come
    // first in a unit.
    private static ProgramUnit Declare(ProgramUnit unit, IEnumerable<(ProcedureInterface Procedure, LengthSpecification? Length)> procedures, Func<string, ModuleOrigin?> getOrigin)
    {
        var source = (unit.Header ?? unit.End).Source with { Label = null, LeadingComments = [], InteriorComments = [] };
        var declarations = new List<Construct>();
        foreach (var (procedure, length) in procedures)
        {
            if (procedure.ResultType is { } result)
            {
                declarations.Add(new Construct.Simple(new ParsedStatement(
                    new Statement.TypeDeclaration(new TypeSpecification(result, length), [new DeclaredEntity(procedure.Name, [], null)]),
                    source)));
            }

            var origins = new Dictionary<string, ModuleOrigin>(StringComparer.Ordinal);
            if (getOrigin(procedure.Name) is { } origin)
            {
                origins[procedure.Name] = origin;
            }

            declarations.Add(new Construct.Simple(new ParsedStatement(new Statement.External([procedure.Name]) { Origins = origins }, source)));
        }

        var first = unit.Body
            .TakeWhile(construct => construct is Construct.Simple { Statement.Statement: Statement.Use or Statement.ImplicitNone or Statement.Implicit })
            .Count();
        return unit with { Body = [.. unit.Body.Take(first), .. declarations, .. unit.Body.Skip(first)] };
    }

    // A unit with some of its names written as others, wherever a
    // procedure can be named: its heading, a CALL, a declaration and any
    // expression.
    private static ProgramUnit Rename(ProgramUnit unit, Dictionary<string, string> names)
    {
        string Get(string name) => names.GetValueOrDefault(name, name);

        Expression? Replace(Expression part) => part switch
        {
            Expression.Name name when names.ContainsKey(name.Identifier) => name with { Identifier = Get(name.Identifier) },
            Expression.Reference reference when names.ContainsKey(reference.Identifier) => reference with
            {
                Identifier = Get(reference.Identifier),
                Arguments = [.. reference.Arguments.Select(argument => SyntaxRewriter.Rewrite(argument, Replace))],
            },
            _ => null,
        };

        Statement Write(Statement statement) => SyntaxRewriter.Rewrite(
            statement switch
            {
                Statement.Subroutine subroutine => subroutine with { Name = Get(subroutine.Name) },
                Statement.Function function => function with { Name = Get(function.Name) },
                Statement.Call call => call with { Name = Get(call.Name) },
                Statement.LogicalIf { Body: Statement.Call call } logical => logical with { Body = call with { Name = Get(call.Name) } },
                Statement.TypeDeclaration declaration => declaration with { Entities = [.. declaration.Entities.Select(entity => entity with { Name = Get(entity.Name) })] },
                Statement.External external when external.Origins.Count == 0 => external with { Names = [.. external.Names.Select(Get)] },
                _ => statement,
            },
            expression => SyntaxRewriter.Rewrite(expression, Replace));

        return unit with
        {
            Header = unit.Header is { } header ? header with { Statement = Write(header.Statement) } : null,
            Body = SyntaxRewriter.Rewrite(unit.Body, parsed => parsed with { Statement = Write(parsed.Statement) }),
        };
    }
}
