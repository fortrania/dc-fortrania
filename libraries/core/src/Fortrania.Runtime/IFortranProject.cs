// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Collections.Generic;

namespace Fortrania.Runtime;

/// <summary>
/// A project as a context has it: what was translated as one, whose
/// libraries share the common block of a name and one region of local
/// buffers. Every library of a project gives the same object as its
/// <see cref="IFortranLibrary.Project"/>, and a context tells projects
/// apart by that object and by nothing else: it has no name, and two that
/// are compiled into one assembly are still two.
/// </summary>
/// <remarks>
/// The translator writes one class for a project, with what it knows of
/// the project when it translates it. What it says does not change while
/// a program runs.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
interface IFortranProject
{
    /// <summary>Gets the projects this one calls into, each once, and never itself: projects do not call each other in a circle.</summary>
    IReadOnlyList<IFortranProject> References { get; }

    /// <summary>
    /// Gets where the project's procedures were written to keep their local
    /// buffers: <see cref="BufferPlacement.Balanced"/> where they choose
    /// on entry as the context says, and otherwise the one place they
    /// know, which no setting of a context changes. A context that asks
    /// for the other place refuses the project's libraries.
    /// </summary>
    BufferPlacement TranslatedLocalBufferPlacement { get; }

    /// <summary>Gets a value indicating whether a procedure of the project has a buffer too large for the stack, which lies in the project's region whatever is chosen for the others.</summary>
    bool HasLargeBuffers { get; }
}
