using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Emit;

/// <content>
/// Writes calls of the procedures a FORTRAN program takes from its
/// compiler's library and no standard defines. The program's context
/// supplies them, under names of its own, and a call of one is written on
/// the context. A procedure of the program that has one of these names is
/// the program's, and is found first.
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
        ["DATE_AND_TIME"] = ("DateAndTime", Takes("DATE_AND_TIME", null, DataType.Character, DataType.Character, DataType.Character, DataType.Integer)),
        ["SYSTEM_CLOCK"] = ("SystemClock", Takes("SYSTEM_CLOCK", null, DataType.Integer, DataType.Integer, DataType.Integer)),
        ["SYSTEM"] = ("RunCommand", Takes("SYSTEM", null, DataType.Character, DataType.Integer)),
    };

    // The names the standard gives the arguments of those it defines, in
    // their order, by which a call may give them, and leave out the rest.
    private static readonly Dictionary<string, string[]> SystemArgumentNames = new(StringComparer.Ordinal)
    {
        ["CPU_TIME"] = ["TIME"],
        ["DATE_AND_TIME"] = ["DATE", "TIME", "ZONE", "VALUES"],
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
}
