// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Fortrania.Runtime;

/// <summary>
/// The storage of one context that is shared by name: the common blocks
/// of its program. It says which block a name stands for to a library, and
/// holds the blocks. A context has one, and its libraries declare their
/// blocks to it when they are made.
/// </summary>
/// <remarks>
/// <para>
/// A block's name is known within a project, the one a library gives as
/// its <see cref="IFortranLibrary.Project"/>: libraries of one project
/// share the block of a name, and two projects that happen to use one
/// name each have their own.
/// </para>
/// <para>
/// <c>DeclareCommonBlock</c> is written into translated code by the
/// translator, where a library is made, and is public for that alone: it
/// is not meant to be called from a host's code.
/// </para>
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe class FortranSharedMemoryContext
{
    private readonly FortranHeapContext _heap;
    private readonly Dictionary<(IFortranProject Project, string Name), FortranCommonBlock> _commonBlocks = new(ProjectAndNameComparer.Instance);

    internal FortranSharedMemoryContext(FortranHeapContext heap) => _heap = heap;

    /// <summary>
    /// Gives the common block a name stands for to a library, made on the
    /// first asking, having noted the bytes the library takes of it and
    /// what stores its first values where the library has them.
    /// </summary>
    /// <param name="library">The library, whose project is what the name is known within.</param>
    /// <param name="name">The block's name, in upper case; empty for blank common.</param>
    /// <param name="size">The bytes the library's units take of the block, the most any of them does.</param>
    /// <param name="storeInitialValues">
    /// What stores the first values a block data subprogram of the library
    /// has for the block, given the block's address; nothing where it has
    /// none. It is run once, when the block's storage is taken, on storage
    /// that is zero.
    /// </param>
    /// <returns>The block, which every library of the project is given for the name.</returns>
    /// <exception cref="InvalidOperationException">
    /// The block has its storage already, and that is smaller than
    /// <paramref name="size"/> or would never be given the first values;
    /// or another block data subprogram gives the block its first values.
    /// </exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public FortranCommonBlock DeclareCommonBlock(IFortranLibrary library, string name, long size, delegate*<byte*, void> storeInitialValues = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        return DeclareCommonBlock(library.Project, library.GetType(), name, size, storeInitialValues);
    }

    // The one way a block is declared, by a project and the class of a
    // library of it, so that a test gives them without making a library.
    internal FortranCommonBlock DeclareCommonBlock(IFortranProject project, Type library, string name, long size, delegate*<byte*, void> storeInitialValues = null)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentOutOfRangeException.ThrowIfNegative(size);

        if (!_commonBlocks.TryGetValue((project, name), out var block))
        {
            block = new FortranCommonBlock(_heap, project, name);
            _commonBlocks.Add((project, name), block);
        }

        block.Declare(size, library);
        if (storeInitialValues != null)
        {
            block.SetInitialValues(storeInitialValues, library);
        }

        return block;
    }

    // A project is the object and nothing it may say of being equal to
    // another: a class that is somebody's own may say anything.
    private sealed class ProjectAndNameComparer : IEqualityComparer<(IFortranProject Project, string Name)>
    {
        public static ProjectAndNameComparer Instance { get; } = new();

        public bool Equals((IFortranProject Project, string Name) x, (IFortranProject Project, string Name) y) =>
            ReferenceEquals(x.Project, y.Project) && string.Equals(x.Name, y.Name, StringComparison.Ordinal);

        public int GetHashCode((IFortranProject Project, string Name) obj) =>
            HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.Project), obj.Name);
    }
}
