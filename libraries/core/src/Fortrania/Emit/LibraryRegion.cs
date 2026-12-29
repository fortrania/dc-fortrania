namespace Fortrania.Emit;

/// <summary>
/// What a library says of its project's local buffers when it is made
/// over a context: the region the context is to lay out for it, which
/// grows to the most any library of the project made so far asks for.
/// </summary>
/// <param name="OwnBytes">What the library needs of its project's region: the buffers of its procedures and of those of the project they call.</param>
/// <param name="ReachBytes">What a call into the library can need: what it needs of its region and the deepest chain of the projects it calls into.</param>
/// <param name="RefersTo">A class of each project it calls into, by its name with its namespace: a context knows a project by the assembly of a class of it.</param>
internal sealed record LibraryRegion(long OwnBytes, long ReachBytes, IReadOnlyList<string> RefersTo, bool HasLargeBuffers)
{
    /// <summary>
    /// Gets the bytes of the frame of each procedure of the library that
    /// takes one, having no place: what the library tells the context's
    /// arena of frames, which works out from it what to keep ready.
    /// </summary>
    public IReadOnlyList<long> Frames { get; init; } = [];
}
