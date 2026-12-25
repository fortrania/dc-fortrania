using System.Globalization;
using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// Writes each <c>USE</c> of a program unit as the declarations of what it
/// brings in: for a module of constants, a named constant of the unit for
/// each, under the name the <c>USE</c> gives it, with its value and with
/// where it came from. It is done on the unit as it was parsed, before
/// kinds are written as types, since a kind is often a constant of a
/// module.
/// </summary>
/// <remarks>
/// <c>docs/planned/language-90.md</c>, <em>Modules: what is still to build</em>, has the design
/// of the rest.
/// </remarks>
internal static class UseLowering
{
    /// <summary>Gives a unit with each <c>USE</c> written as declarations, or the unit itself where it has none.</summary>
    /// <param name="unit">The unit as it was parsed.</param>
    /// <param name="resolveModule">What gives a module by its name, in upper case, or nothing where no source has one.</param>
    /// <exception cref="FortranAnalysisException">A module is not known, or does not have a name the unit asks of it.</exception>
    public static ProgramUnit Lower(ProgramUnit unit, Func<string, ModuleExports?> resolveModule) => Lower(unit, resolveModule, null);

    /// <summary>
    /// Gives a unit with each <c>USE</c> written as declarations, and, for
    /// a procedure of a module, with what its module has declared for it
    /// as well: a procedure sees the names of the module it stands in,
    /// but for those it declares itself or brings in under the same name.
    /// </summary>
    /// <param name="unit">The unit as it was parsed.</param>
    /// <param name="resolveModule">What gives a module by its name, in upper case, or nothing where no source has one.</param>
    /// <param name="host">The module the unit is a procedure of, in upper case; nothing for a unit that stands in none.</param>
    /// <exception cref="FortranAnalysisException">A module is not known, or does not have a name the unit asks of it.</exception>
    public static ProgramUnit Lower(ProgramUnit unit, Func<string, ModuleExports?> resolveModule, string? host)
    {
        if (host is null && !unit.Body.Any(construct => construct is Construct.Simple { Statement.Statement: Statement.Use }))
        {
            return unit;
        }

        // What each USE brings in, under the position of the statement in
        // the unit. The unit's own come first. What it sees of the module
        // it stands in, or of the unit it stood inside, gives way to a
        // name the unit declares or brings in by a USE of its own.
        var heading = (unit.Header ?? unit.End).Source with { Label = null, LeadingComments = [], InteriorComments = [] };
        var declared = GetDeclaredNames(unit);
        var uses = unit.Body
            .Select((construct, index) => (Construct: construct, Index: index))
            .Where(pair => pair.Construct is Construct.Simple { Statement.Statement: Statement.Use })
            .Select(pair => (pair.Index, Parsed: ((Construct.Simple)pair.Construct).Statement))
            .Select(pair => (pair.Index, Use: (Statement.Use)pair.Parsed.Statement, At: new SourceLocation(pair.Parsed.Source.Line, null)))
            .ToList();

        var own = uses
            .Where(one => !one.Use.IsInherited)
            .SelectMany(one => Gather(one.Use, resolveModule, one.At).Select(brought => (one.Index, one.At, Brought: brought)))
            .ToList();
        foreach (var (_, at, brought) in own.Where(one => declared.Contains(one.Brought.Local)))
        {
            throw at.Error($"{brought.Local} is brought in from the module {brought.Module.Name}, and declared by the unit as well, which the language does not allow.");
        }

        var ownNames = own.Select(one => one.Brought.Local).ToHashSet(StringComparer.Ordinal);
        var hosted = host is null
            ? []
            : Gather(new Statement.Use(host, false, false, []), resolveModule, new SourceLocation(heading.Line, null)).Select(brought => (Index: -1, At: new SourceLocation(heading.Line, null), Brought: brought));
        var inherited = hosted
            .Concat(uses
                .Where(one => one.Use.IsInherited)
                .SelectMany(one => Gather(one.Use, resolveModule, one.At).Select(brought => (one.Index, one.At, Brought: brought))))
            .Where(one => !declared.Contains(one.Brought.Local) && !ownNames.Contains(one.Brought.Local))
            .ToList();

        var used = GetNamesUsed(unit);
        var isModule = unit.Header?.Statement is Statement.Module;
        var written = Resolve(own, used, isModule, unit)
            .Concat(Resolve(inherited, used, isModule, unit))
            .ToLookup(one => one.Index, one => one.Declarations);

        // The declarations of what the module the unit stands in has come
        // first; those of a USE stand where it did, the first of them with
        // its comments.
        var body = new List<Construct>();
        body.AddRange(written[-1].SelectMany(declarations => declarations).Select(Construct (declaration) => new Construct.Simple(new ParsedStatement(declaration, heading))));
        for (var index = 0; index < unit.Body.Count; index++)
        {
            if (unit.Body[index] is not Construct.Simple { Statement: { Statement: Statement.Use } parsed })
            {
                body.Add(unit.Body[index]);
                continue;
            }

            var source = parsed.Source;
            foreach (var declaration in written[index].SelectMany(declarations => declarations))
            {
                body.Add(new Construct.Simple(new ParsedStatement(declaration, source)));
                source = source with { Label = null, LeadingComments = [], InteriorComments = [] };
            }
        }

        return unit with { Body = body };
    }

    // One name a USE brings in, under the name the unit has it by, and
    // what it is: a constant, a procedure, or a name for several.
    private sealed record Brought(string Local, ModuleExports Module, ModuleConstant? Constant = null, ModuleProcedure? Procedure = null, ModuleGeneric? Generic = null)
    {
        // What the name is, as the language tells two entities apart: one
        // reached through two modules is one, and two of the same value
        // are two. A name for several is told apart by its specifics.
        public ModuleOrigin Identity => this switch
        {
            { Constant: { } constant } => constant.Origin ?? new ModuleOrigin(Module.Name, constant.Name, Module.Owner),
            { Procedure: { } procedure } => procedure.Origin,
            _ => new ModuleOrigin(Module.Name, Generic!.Name, Module.Owner),
        };

        // How a message names it: by its module, and by the class the
        // module stands in where two modules of one name are in question.
        public string Describe(bool withOwner) =>
            $"{Constant?.Name ?? Procedure?.Name ?? Generic!.Name} of the module {Identity.Module}{(withOwner && Identity.Owner is { } owner ? $" in {owner}" : string.Empty)}";
    }

    // The declarations of what one tier brings in, each under the position
    // of the USE that first brought it. A name brought in twice is the one
    // entity it is, or a name for several, whose procedures are joined.
    // Otherwise it is ambiguous, which the language allows a unit as long
    // as the unit does not name it.
    private static IEnumerable<(int Index, IReadOnlyList<Statement> Declarations)> Resolve(
        List<(int Index, SourceLocation At, Brought Brought)> tier,
        HashSet<string> used,
        bool isModule,
        ProgramUnit unit)
    {
        foreach (var named in tier.GroupBy(one => one.Brought.Local, StringComparer.Ordinal))
        {
            var (index, at, first) = named.First();
            var brought = named.Select(one => one.Brought).ToList();
            if (brought.All(one => one.Generic is not null))
            {
                var specifics = brought.SelectMany(one => one.Generic!.Specifics).DistinctBy(specific => specific.Origin).ToList();
                yield return (index, [.. WriteGeneric(first.Local, specifics, at)]);
                continue;
            }

            var distinct = brought.DistinctBy(one => one.Identity).ToList();
            if (distinct.Count == 1)
            {
                yield return (index, [.. Write(first, at)]);
                continue;
            }

            // Two modules of one name are two projects': the message says
            // which, and how the settings choose between them.
            var isOneName = distinct.Select(one => one.Identity.Module).Distinct(StringComparer.Ordinal).Count() == 1;
            var both = string.Join(" and ", distinct.Select(one => one.Describe(isOneName)));
            var choose = isOneName
                ? $" Say which project's module {distinct[0].Identity.Module} the source uses with \"imports\" in its settings."
                : string.Empty;
            if (isModule)
            {
                throw at.Error($"{first.Local} is {both}: a module that brings in one name from two modules is not handled yet.{choose}");
            }

            if (used.Contains(first.Local))
            {
                throw FindNamedAt(unit, first.Local, at).Error($"{first.Local} is ambiguous: the unit names it, and it is {both}.{choose}");
            }
        }
    }

    // Where a unit first names a name, for a message about it.
    private static SourceLocation FindNamedAt(ProgramUnit unit, string name, SourceLocation otherwise)
    {
        var construct = unit.Body.FirstOrDefault(construct => construct is not Construct.Simple { Statement.Statement: Statement.Use } && GetNamesUsedIn(construct).Contains(name, StringComparer.Ordinal));
        return construct switch
        {
            Construct.Simple simple => new SourceLocation(simple.Statement.Source.Line, null),
            Construct.If block => new SourceLocation(block.Branches[0].Header.Source.Line, null),
            Construct.Loop loop => new SourceLocation(loop.Header.Source.Line, null),
            _ => otherwise,
        };
    }

    // The names a unit uses: in what it does, and in what it declares,
    // a kind, a length, a bound or a value.
    private static HashSet<string> GetNamesUsed(ProgramUnit unit)
    {
        var names = unit.Body
            .Where(construct => construct is not Construct.Simple { Statement.Statement: Statement.Use })
            .SelectMany(GetNamesUsedIn)
            .ToHashSet(StringComparer.Ordinal);
        if (unit.Header?.Statement is Statement.Function { ReturnType: { } type })
        {
            names.UnionWith(GetNamesUsedIn(type));
        }

        return names;
    }

    private static IEnumerable<string> GetNamesUsedIn(Construct construct) => construct switch
    {
        Construct.Simple { Statement.Statement: Statement.TypeDeclaration declaration } =>
            GetNamesUsedIn(declaration.Type)
                .Concat(declaration.Entities.SelectMany(GetNamesUsedIn))
                .Concat(declaration.Constants.Concat(declaration.Initials).SelectMany(constant => NameWalker.NamesIn(constant.Value))),
        Construct.Simple { Statement.Statement: Statement.Dimension dimension } => dimension.Entities.SelectMany(GetNamesUsedIn),
        Construct.Simple { Statement.Statement: Statement.Parameter parameter } => parameter.Constants.SelectMany(constant => NameWalker.NamesIn(constant.Value)),
        _ => NameWalker.NamesIn(construct),
    };

    private static IEnumerable<string> GetNamesUsedIn(TypeSpecification type) =>
        NameWalker.NamesIn(type.Kind).Concat(NameWalker.NamesIn(type.Length?.Value));

    private static IEnumerable<string> GetNamesUsedIn(DeclaredEntity entity) =>
        entity.Dimensions
            .SelectMany(bound => NameWalker.NamesIn(bound.Lower).Concat(NameWalker.NamesIn(bound.Upper)))
            .Concat(NameWalker.NamesIn(entity.Length?.Value));

    // The names a unit gives a meaning itself: its own, its arguments,
    // what it declares, and what its USE statements bring in under a
    // name. A name of the module it stands in gives way to each.
    internal static HashSet<string> GetOwnNames(ProgramUnit unit)
    {
        var names = GetDeclaredNames(unit);
        foreach (var construct in unit.Body)
        {
            if (construct is Construct.Simple { Statement.Statement: Statement.Use use })
            {
                names.UnionWith(use.Names.Select(name => name.Local));
            }
        }

        return names;
    }

    // The names a unit declares: its own, its arguments, and what its
    // statements of type, DIMENSION, PARAMETER and EXTERNAL name.
    private static HashSet<string> GetDeclaredNames(ProgramUnit unit)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        switch (unit.Header?.Statement)
        {
            case Statement.Subroutine subroutine:
                names.Add(subroutine.Name);
                names.UnionWith(subroutine.Parameters);
                break;
            case Statement.Function function:
                names.Add(function.Name);
                names.UnionWith(function.Parameters);
                if (function.Result is { } result)
                {
                    names.Add(result);
                }

                break;
        }

        foreach (var construct in unit.Body)
        {
            switch (construct)
            {
                case Construct.Simple { Statement.Statement: Statement.TypeDeclaration declaration }:
                    names.UnionWith(declaration.Entities.Select(entity => entity.Name));
                    break;
                case Construct.Simple { Statement.Statement: Statement.Dimension dimension }:
                    names.UnionWith(dimension.Entities.Select(entity => entity.Name));
                    break;
                case Construct.Simple { Statement.Statement: Statement.Parameter parameter }:
                    names.UnionWith(parameter.Constants.Select(constant => constant.Name));
                    break;
                case Construct.Simple { Statement.Statement: Statement.External external }:
                    names.UnionWith(external.Names);
                    break;
            }
        }

        return names;
    }

    // What one USE brings in, each under the name the unit has it by:
    // with ONLY the names listed, in the order listed; without it every
    // name, those listed under the names they are given. Constants come
    // first, then procedures, then names that stand for several.
    private static IEnumerable<Brought> Gather(Statement.Use use, Func<string, ModuleExports?> resolveModule, SourceLocation at)
    {
        // A module of the program's stands before one of the language's
        // own of the same name, unless the statement says INTRINSIC.
        var module = (use.IsIntrinsic ? null : resolveModule(use.ModuleName)) ?? ModuleExports.FindIntrinsic(use.ModuleName)
            ?? throw at.Error(use.IsIntrinsic
                ? $"{use.ModuleName} is used as a module of the language's own, and none of that name is known here."
                : $"The module {use.ModuleName} is used, and no source of the translation has it.");

        foreach (var name in use.Names)
        {
            if (!module.Constants.Any(constant => constant.Name == name.Remote)
                && !module.Procedures.Any(procedure => procedure.Name == name.Remote)
                && !module.Generics.Any(generic => generic.Name == name.Remote))
            {
                throw at.Error($"{name.Remote} is asked of the module {module.Name}, which has no such constant and no such procedure.");
            }
        }

        // A name listed under two other names is brought in under each.
        IEnumerable<string> GetLocals(string remote)
        {
            var listed = use.Names.Where(name => name.Remote == remote).Select(name => name.Local).ToList();
            return listed.Count > 0 || use.HasOnly ? listed : [remote];
        }

        var ordered = use.HasOnly
            ? use.Names.Select(name => name.Remote).Distinct(StringComparer.Ordinal).ToList()
            : null;
        IEnumerable<T> InOrder<T>(IEnumerable<T> items, Func<T, string> getName) =>
            ordered is null ? items : items.Where(item => ordered.Contains(getName(item))).OrderBy(item => ordered.IndexOf(getName(item)));

        foreach (var constant in InOrder(module.Constants, constant => constant.Name))
        {
            foreach (var local in GetLocals(constant.Name))
            {
                yield return new Brought(local, module, Constant: constant);
            }
        }

        foreach (var procedure in InOrder(module.Procedures, procedure => procedure.Name))
        {
            foreach (var local in GetLocals(procedure.Name))
            {
                yield return new Brought(local, module, Procedure: procedure);
            }
        }

        foreach (var generic in InOrder(module.Generics, generic => generic.Name))
        {
            foreach (var local in GetLocals(generic.Name))
            {
                yield return new Brought(local, module, Generic: generic);
            }
        }
    }

    // The declarations of one name a USE brings in. A constant is a named
    // constant of the unit, with where it is declared; a procedure is
    // declared as a procedure of another unit is, with where it comes
    // from, and a function with the type it gives: a unit that uses a
    // module is told all of that.
    private static IEnumerable<Statement> Write(Brought brought, SourceLocation at)
    {
        if (brought.Constant is { } constant)
        {
            var length = constant.Length is { } characters
                ? new LengthSpecification(new Expression.Literal(DataType.Integer, characters.ToString(CultureInfo.InvariantCulture)))
                : null;
            yield return new Statement.TypeDeclaration(new TypeSpecification(constant.Type, length), [new DeclaredEntity(brought.Local, [], null)])
            {
                Constants = [new NamedConstant(brought.Local, ToExpression(constant.Value)) { Origin = brought.Identity }],
            };
            yield break;
        }

        foreach (var declaration in DeclareProcedure(brought.Local, brought.Procedure!, at))
        {
            yield return declaration;
        }
    }

    // A name that stands for several procedures brings each of them in
    // under a name no program can write, and is itself written as the
    // statement that lists those: which of them a reference means is found
    // when the types of its arguments are known.
    private static IEnumerable<Statement> WriteGeneric(string local, IReadOnlyList<ModuleProcedure> specifics, SourceLocation at)
    {
        var hidden = new List<string>();
        foreach (var specific in specifics)
        {
            hidden.Add($"{local}${specific.Origin.Module}${specific.Origin.Name}");
            foreach (var declaration in DeclareProcedure(hidden[^1], specific, at))
            {
                yield return declaration;
            }
        }

        yield return new Statement.Generic(local, hidden);
    }

    private static IEnumerable<Statement> DeclareProcedure(string local, ModuleProcedure procedure, SourceLocation at)
    {
        // A function that gives text is declared with the length of its
        // result, as a unit of FORTRAN 77 declares one it calls: the unit
        // makes room for the result.
        if (procedure.Interface.ResultType is { } result)
        {
            var length = result is DataType.Character
                ? FunctionResultLength.ToSpecification(procedure.ResultLength
                    ?? throw at.Error($"{procedure.Origin.Name} of the module {procedure.Origin.Module} gives text of a length the module does not say."))
                : null;
            yield return new Statement.TypeDeclaration(new TypeSpecification(result, length), [new DeclaredEntity(local, [], null)]);
        }

        yield return new Statement.External([local])
        {
            Origins = new Dictionary<string, ModuleOrigin>(StringComparer.Ordinal) { [local] = procedure.Origin },
        };
    }

    // A value as the language writes it, so that it is read back as the
    // same value: a number by the fewest digits that give it again.
    private static Expression ToExpression(Constant value)
    {
        static Expression Sign(bool isNegative, Expression magnitude) =>
            isNegative ? new Expression.Unary(UnaryOperator.Minus, magnitude) : magnitude;
        static Expression Real(float number) => Sign(
            float.IsNegative(number),
            new Expression.Literal(DataType.Real, WithExponent(MathF.Abs(number).ToString("R", CultureInfo.InvariantCulture), 'E')));
        static Expression Double(double number) => Sign(
            double.IsNegative(number),
            new Expression.Literal(DataType.DoublePrecision, WithExponent(Math.Abs(number).ToString("R", CultureInfo.InvariantCulture), 'D')));

        return value switch
        {
            Constant.Integer integer => Sign(integer.Value < 0, new Expression.Literal(DataType.Integer, Math.Abs((long)integer.Value).ToString(CultureInfo.InvariantCulture))),
            Constant.Integer8 integer => Sign(integer.Value < 0, new Expression.Literal(DataType.Integer8, integer.Value.ToString(CultureInfo.InvariantCulture).TrimStart('-'))),
            Constant.Real real => Real(real.Value),
            Constant.DoublePrecision wide => Double(wide.Value),
            Constant.Complex complex => new Expression.ComplexLiteral(Real(complex.RealPart), Real(complex.ImaginaryPart)),
            Constant.DoubleComplex complex => new Expression.ComplexLiteral(Double(complex.RealPart), Double(complex.ImaginaryPart)),
            Constant.Logical logical => new Expression.Literal(DataType.Logical, logical.Value ? ".TRUE." : ".FALSE."),
            Constant.Character text => new Expression.Literal(DataType.Character, "'" + text.Value.Replace("'", "''", StringComparison.Ordinal) + "'"),
            _ => throw new ArgumentOutOfRangeException(nameof(value)),
        };
    }

    // A number with the exponent letter of its precision, which is what
    // says how wide it is: "0.5" as 0.5E0 or 0.5D0, "1E-07" as 1.0E-07.
    private static string WithExponent(string digits, char letter)
    {
        var exponent = digits.IndexOf('E', StringComparison.Ordinal);
        var mantissa = exponent < 0 ? digits : digits[..exponent];
        if (!mantissa.Contains('.', StringComparison.Ordinal))
        {
            mantissa += ".0";
        }

        return mantissa + letter + (exponent < 0 ? "0" : digits[(exponent + 1)..]);
    }
}
