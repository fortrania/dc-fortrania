namespace Fortrania.Emit;

/// <summary>
/// The pass that has a formatted statement take its format read already:
/// a format written in the source, which the statement gave the runtime
/// as text, is given with a field of the library's class beside it,
/// which the runtime fills with the format read the first time a
/// statement reaches it.
/// </summary>
/// <remarks>
/// <para>
/// Given the text, the runtime looks at every statement for a format it
/// keeps that says the same, among the few it keeps, and reads the text
/// again where it has let go of it. Given the field, it has nothing to
/// look for, however many formats a library has.
/// </para>
/// <para>
/// A format the program puts together as it runs, a character variable or
/// expression, is left as it is: it has no one text to read ahead. So is
/// one chosen by a label that an <c>ASSIGN</c> gave a variable.
/// </para>
/// </remarks>
internal static class FormatPoolPass
{
    /// <summary>What the translation's settings say to have each statement give its format as text.</summary>
    public const string Setting = "\"formatPooling\": \"disabled\"";

    /// <summary>The runtime's type for a format read, as a file that names the runtime's namespace writes it.</summary>
    public const string SpecificationType = "FortranFormatSpecification";

    // The runtime's method that gives the format read, from the field
    // where it holds one and from the text where it does not yet.
    private const string SpecificationOf = "SpecOf";

    private static readonly string[] Statements = ["BeginFormattedWrite", "BeginFormattedRead"];

    /// <summary>Rewrites the formatted statements of a file whose format is a constant.</summary>
    /// <param name="file">The file as the emitter made it.</param>
    /// <param name="pool">The pool of the file's library, which is given the formats the file has.</param>
    public static TreeFile Apply(TreeFile file, FormatPool pool)
    {
        var runtime = file.RuntimeAlias is { } alias ? alias + "." : string.Empty;

        TreeExpression Place(TreeExpression node) => node switch
        {
            TreeExpression.Call call when IsFormatted(call.Method) => call with { Arguments = [.. call.Arguments.Select(Keep)] },
            TreeExpression.MemberCall call when IsFormatted(call.Method) => call with { Arguments = [.. call.Arguments.Select(Keep)] },
            _ => node,
        };

        // The format is the one argument of such a statement that is a
        // constant of text given as it is: a unit is a number, and a
        // character variable written to or read from is an address. The
        // text stays in the statement, where it says what the field is of.
        TreeExpression Keep(TreeExpression argument) => argument is TreeExpression.Utf8 format
            ? new TreeExpression.Call(runtime + SpecificationOf, [format, new TreeExpression.ByReference(pool.Add(format.Text))])
            : argument;

        return file with
        {
            Members =
            [
                .. file.Members.Select(member => member is TreeMethod method
                    ? method with { Declarations = TreeRewriter.Rewrite(method.Declarations, Place), Body = TreeRewriter.Rewrite(method.Body, Place) }
                    : member),
            ],
        };
    }

    private static bool IsFormatted(string method) =>
        Statements.Any(statement => method == statement || method.EndsWith("." + statement, StringComparison.Ordinal));
}
