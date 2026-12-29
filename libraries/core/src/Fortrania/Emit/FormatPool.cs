namespace Fortrania.Emit;

/// <summary>
/// The formats written in the source of one library, each once: a field
/// of the library's class for each, which holds the format as the runtime
/// read it. A unit written with the pool gives a statement the field in
/// place of the format's text, and the class is written with the fields
/// once every unit has been.
/// </summary>
/// <remarks>
/// A format that occurs again, in any unit of the library, has the field
/// it was given first: what is read depends on the text alone. Two that
/// say the same and are written otherwise, by a blank, are two.
/// </remarks>
internal sealed class FormatPool
{
    private readonly Dictionary<string, string> _fields = new(StringComparer.Ordinal);

    /// <summary>Gets a value indicating whether no format has been given a field.</summary>
    public bool IsEmpty => _fields.Count == 0;

    /// <summary>Gets the fields, in the order they were given, each with its format.</summary>
    public IReadOnlyList<(string Field, string Text)> Fields =>
        [.. _fields.Select(pair => (pair.Value, pair.Key))];

    /// <summary>Gives a format its field.</summary>
    /// <param name="text">The format as the source has it, parentheses included.</param>
    /// <returns>The name of the field.</returns>
    public string Add(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!_fields.TryGetValue(text, out var field))
        {
            // A name of the translator's own, which no name of the source
            // can be: it begins with an underscore.
            field = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"_format{_fields.Count + 1}");
            _fields.Add(text, field);
        }

        return field;
    }
}
