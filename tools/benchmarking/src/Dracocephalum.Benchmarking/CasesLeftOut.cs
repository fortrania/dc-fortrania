using System.Text.RegularExpressions;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// The cases a suite leaves a contender out of: patterns, of which a case
/// whose name any fits is not given to it.
/// </summary>
internal sealed class CasesLeftOut
{
    private readonly Regex[] _patterns;

    /// <summary>Initializes a new instance of the <see cref="CasesLeftOut"/> class.</summary>
    /// <param name="contender">The contender's name, for what is said of a pattern that is none.</param>
    /// <param name="patterns">The patterns, each a regular expression.</param>
    /// <exception cref="BenchmarkException">A pattern is no regular expression, or one this takes no part of.</exception>
    public CasesLeftOut(string contender, IReadOnlyList<string> patterns)
    {
        _patterns = new Regex[patterns.Count];
        for (var index = 0; index < patterns.Count; index++)
        {
            try
            {
                // Without going back over what was read: a pattern is a
                // suite's, and none is to take long over a name.
                _patterns[index] = new Regex(patterns[index], RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
            {
                throw new BenchmarkException($"The contender '{contender}' leaves out '{patterns[index]}', which is no pattern that can be followed: {exception.Message}");
            }
        }
    }

    /// <summary>Says whether a case is left out.</summary>
    /// <param name="caseName">The case's name.</param>
    /// <returns>Whether any pattern fits it.</returns>
    public bool Holds(string caseName)
    {
        foreach (var pattern in _patterns)
        {
            if (pattern.IsMatch(caseName))
            {
                return true;
            }
        }

        return false;
    }
}
