using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Emit;

/// <content>
/// Writes calls of the procedures a FORTRAN program takes from its
/// compiler's library and no standard defines, and of the language's own
/// subroutines of the time and of random numbers. The first are the
/// program's context's, under names of its own, and a call of one is
/// written on the context; the language's are the runtime's, called with
/// the context they read. A procedure of the program that has one of these
/// names is the program's, and is found first.
/// </content>
internal sealed partial class UnitEmitter
{
    // Each by the name the FORTRAN calls it by: the context's method, and
    // what it takes, as far as a caller's arguments are to be fitted to it.
    internal static readonly Dictionary<string, (string Method, ProcedureInterface Interface)> SystemProcedures = new(StringComparer.Ordinal)
    {
        ["EXIT"] = ("Exit", Takes("EXIT", null, DataType.Integer)),
        ["FLUSH"] = ("Flush", Takes("FLUSH", null, DataType.Integer)),
        ["IARGC"] = ("ArgumentCount", Takes("IARGC", DataType.Integer)),
        ["GETARG"] = ("GetArgument", Takes("GETARG", null, DataType.Integer, DataType.Character)),
        ["GETENV"] = ("GetEnvironment", Takes("GETENV", null, DataType.Character, DataType.Character)),

        // Its argument is a real of either length, and so is not said:
        // the context has a method for each.
        ["CPU_TIME"] = ("CpuTime", Takes("CPU_TIME", null)),
        ["RANDOM_NUMBER"] = ("RandomNumber", Takes("RANDOM_NUMBER", null)),
        ["RANDOM_SEED"] = ("RandomSeed", WithArrays(Takes("RANDOM_SEED", null, DataType.Integer, DataType.Integer, DataType.Integer), 2, 3)),
        ["DATE_AND_TIME"] = ("DateAndTime", Takes("DATE_AND_TIME", null, DataType.Character, DataType.Character, DataType.Character, DataType.Integer)),
        ["SYSTEM_CLOCK"] = ("SystemClock", Takes("SYSTEM_CLOCK", null, DataType.Integer, DataType.Integer, DataType.Integer)),
        ["SYSTEM"] = ("RunCommand", Takes("SYSTEM", null, DataType.Character, DataType.Integer)),
        ["MVBITS"] = ("MoveBits", Takes("MVBITS", null, DataType.Integer, DataType.Integer, DataType.Integer, DataType.Integer, DataType.Integer)),
    };

    // The names the standard gives the arguments of those it defines, in
    // their order, by which a call may give them, and leave out the rest.
    // These are the language's own subroutines, which the runtime's
    // Fortran has, and the rest are the context's.
    private static readonly Dictionary<string, string[]> SystemArgumentNames = new(StringComparer.Ordinal)
    {
        ["CPU_TIME"] = ["TIME"],
        ["DATE_AND_TIME"] = ["DATE", "TIME", "ZONE", "VALUES"],
        ["MVBITS"] = ["FROM", "FROMPOS", "LEN", "TO", "TOPOS"],
        ["RANDOM_NUMBER"] = ["HARVEST"],
        ["RANDOM_SEED"] = ["SIZE", "PUT", "GET"],
        ["SYSTEM_CLOCK"] = ["COUNT", "COUNT_RATE", "COUNT_MAX"],
    };

    // The arguments of a call of one of the context's procedures, each in
    // its place where the call gives it by its name, and nothing where it
    // is left out.
    private List<Expression?> PlaceArguments(string name, IReadOnlyList<Expression> arguments)
    {
        if (!arguments.Any(argument => argument is Expression.NamedArgument))
        {
            return [.. arguments];
        }

        var names = SystemArgumentNames.GetValueOrDefault(name)
            ?? throw Unsupported($"{name} with its arguments given by name");
        var placed = new Expression?[names.Length];
        for (var index = 0; index < arguments.Count; index++)
        {
            var (place, value) = arguments[index] is Expression.NamedArgument named
                ? (Array.IndexOf(names, named.Keyword), named.Value)
                : (index, arguments[index]);
            if (place < 0)
            {
                throw Unsupported($"{name} has no argument {((Expression.NamedArgument)arguments[index]).Keyword}");
            }

            if (place >= names.Length || placed[place] is not null)
            {
                throw Unsupported($"{name} given an argument twice, or one past its last");
            }

            placed[place] = value;
        }

        // What is left out after the last given is left out of the call.
        var last = Array.FindLastIndex(placed, argument => argument is not null);
        return [.. placed.Take(last + 1)];
    }

    // An array given to one of the context's procedures that takes one:
    // its address, and how many elements it has, which the context reads
    // or stores no more than. A whole array of a size known as the
    // program runs, or a section of an array of one dimension that goes
    // by ones, from its first element and of as many as it has.
    private (TreeExpression Address, TreeExpression Count) ToSystemArray(string name, int index, Expression argument)
    {
        var at = new SourceLocation(_line, null);
        var role = SystemArgumentNames.TryGetValue(name, out var names) && index < names.Length ? names[index] : $"its argument {index + 1}";
        if (FindSectionByOnes(argument) is { } section)
        {
            var extent = new Expression.Binary(BinaryOperator.Add, new Expression.Binary(BinaryOperator.Subtract, section.Last, section.First), new Expression.Literal(DataType.Integer, "1"));
            return (ArgumentNode(new Expression.Reference(section.Name, [section.First]), DataType.Integer).Address, Value(extent).Node);
        }

        if (argument is not Expression.Name { Identifier: var identifier } || _table.Find(identifier) is not { Kind: SymbolKind.Variable, IsArray: true } array)
        {
            throw argument is Expression.Reference or Expression.Substring
                ? Unsupported($"a section given to {name} for {role} that is not of an array of one dimension, going by ones")
                : at.Error($"{name} is given a single value for {role}, and takes an array.");
        }

        if (array.Dimensions[^1].Upper is null)
        {
            throw at.Error($"{name} is given {array.Name} for {role}, whose size is assumed, and the language gives no size to such an array.");
        }

        var count = Inquiry(new Expression.Reference("SIZE", [argument])).Node;

        // A seed is the context's eight integers, which an array known to
        // be smaller cannot hold, as the reference compiler refuses it.
        if (name == "RANDOM_SEED" && count is TreeExpression.Integer { Value: < 8 } known)
        {
            throw at.Error($"RANDOM_SEED is given {array.Name} for {role}, of {known.Value} elements, and a seed has 8.");
        }

        return (ArgumentNode(argument, DataType.Integer).Address, count);
    }

    // A section of an array of one dimension that goes by ones, with
    // the bounds of the array where it leaves an end out.
    private (string Name, Expression First, Expression Last)? FindSectionByOnes(Expression argument)
    {
        var (name, range) = argument switch
        {
            Expression.Substring { Target: Expression.Name of } written => (of.Identifier, new Expression.Range(written.First, written.Last, null)),
            Expression.Reference { Arguments: [Expression.Range only] } reference => (reference.Identifier, only),
            _ => (null, null),
        };
        if (name is null || range is not { Step: null } || _table.Find(name) is not { Kind: SymbolKind.Variable, Dimensions: [var bound] })
        {
            return null;
        }

        var first = range.First ?? bound.Lower ?? new Expression.Literal(DataType.Integer, "1");
        return (range.Last ?? bound.Upper) is { } last ? (name, first, last) : null;
    }

    private static bool IsLanguageSubroutine(string name) => SystemArgumentNames.ContainsKey(name);

    // The context's method for a name, where the name is one of these and
    // no library of the program defines a procedure of it.
    private string? SystemMethod(string name) =>
        _findProcedure(name) is null && FindOwner(name) is null && SystemProcedures.TryGetValue(name, out var procedure)
            ? procedure.Method
            : null;

    private static ProcedureInterface Takes(string name, DataType? result, params DataType[] arguments) => new(
        name,
        result,
        [.. arguments.Select((type, index) => new DummyArgument($"A{index + 1}", DummyArgumentKind.Variable, type, 0, ArgumentUses.Read | ArgumentUses.Written, []))],
        0);

    // The same, with the arguments at these places, from one, arrays of
    // one dimension, which the context takes each with how many elements
    // it has.
    private static ProcedureInterface WithArrays(ProcedureInterface procedure, params int[] places) => procedure with
    {
        Arguments = [.. procedure.Arguments.Select((argument, index) => places.Contains(index + 1) ? argument with { Kind = DummyArgumentKind.Array, Rank = 1 } : argument)],
    };
}
