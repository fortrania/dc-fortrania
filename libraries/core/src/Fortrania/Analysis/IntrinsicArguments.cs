using Fortrania.Syntax;

namespace Fortrania.Analysis;

/// <summary>
/// The arguments of a function of the language by the names the language
/// gives them: one given by its place takes the name of that place, and one
/// given by name its own. For the functions whose arguments are read apart
/// from where the function is translated, <c>RESHAPE</c> in the value of a
/// constant and in a statement say.
/// </summary>
internal static class IntrinsicArguments
{
    /// <summary>Gets the names of the arguments of <c>RESHAPE</c>, in the order they are given by place.</summary>
    public static IReadOnlyList<string> OfReshape { get; } = ["SOURCE", "SHAPE", "PAD", "ORDER"];

    /// <summary>Gives the arguments of a reference by their names, in upper case.</summary>
    /// <param name="reference">A reference to a function of the language.</param>
    /// <param name="keywords">The names of its arguments, in the order they are given by place.</param>
    /// <param name="at">Where the reference stands.</param>
    /// <exception cref="FortranAnalysisException">An argument has a name the function has none of, is given twice, or is one more than it takes.</exception>
    public static IReadOnlyDictionary<string, Expression> Match(Expression.Reference reference, IReadOnlyList<string> keywords, SourceLocation at)
    {
        var name = reference.Identifier;
        var given = new Dictionary<string, Expression>(StringComparer.Ordinal);
        foreach (var (place, argument) in reference.Arguments.Index())
        {
            var (keyword, value) = argument switch
            {
                Expression.NamedArgument named when keywords.Contains(named.Keyword) => (named.Keyword, named.Value),
                Expression.NamedArgument named => throw at.Error($"{name} is given {named.Keyword}=, which it does not take."),
                _ when place < keywords.Count => (keywords[place], argument),
                _ => throw at.Error($"{name} is given {reference.Arguments.Count} arguments, and takes no more than {keywords.Count}."),
            };

            if (!given.TryAdd(keyword, value))
            {
                throw at.Error($"{name} is given {keyword} twice.");
            }
        }

        return given;
    }
}
