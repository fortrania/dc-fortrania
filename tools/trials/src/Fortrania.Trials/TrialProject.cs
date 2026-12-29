using System.Collections.Concurrent;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// A project for a trial to register regions by, and for a library a
/// trial writes to give as its own. A context tells projects apart by
/// the object, so a trial of several asks for each by a name.
/// </summary>
internal sealed class TrialProject : IFortranProject
{
    private static readonly ConcurrentDictionary<string, TrialProject> Named = new(StringComparer.Ordinal);

    public IReadOnlyList<IFortranProject> References => [];

    public BufferPlacement TranslatedLocalBufferPlacement => BufferPlacement.Balanced;

    public bool HasLargeBuffers => false;

    /// <summary>Gives the project a trial calls by a name, the same each time.</summary>
    public static TrialProject Get(string name) => Named.GetOrAdd(name, static _ => new TrialProject());
}
