// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace Fortrania.Runtime;

/// <summary>
/// The storage of one context that is shared by name: the common blocks
/// of its program. It says which block a name stands for to a library, and
/// holds the blocks. A context has one, and its libraries declare their
/// blocks to it when they are made.
/// </summary>
/// <remarks>
/// <para>
/// A block's name is known within a project, which is an assembly, the
/// one a library's class is in: libraries of one assembly share the block
/// of a name, and two assemblies that happen to use one name each have
/// their own.
/// </para>
/// <para>
/// <see cref="DeclareCommonBlock{TLibrary}"/> is written into translated
/// code by the translator, where a library is made, and is public for
/// that alone: it is not meant to be called from a host's code.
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
    private readonly Dictionary<(Assembly Assembly, string Name), FortranCommonBlock> _commonBlocks = [];

    internal FortranSharedMemoryContext(FortranHeapContext heap) => _heap = heap;

    /// <summary>
    /// Gives the common block a name stands for to a library, made on the
    /// first asking, having noted the bytes the library takes of it and
    /// what stores its first values where the library has them.
    /// </summary>
    /// <typeparam name="TLibrary">The library's class, whose assembly is what the name is known within.</typeparam>
    /// <param name="name">The block's name, in upper case; empty for blank common.</param>
    /// <param name="size">The bytes the library's units take of the block, the most any of them does.</param>
    /// <param name="storeInitialValues">
    /// What stores the first values a block data subprogram of the library
    /// has for the block, given the block's address; nothing where it has
    /// none. It is run once, when the block's storage is taken, on storage
    /// that is zero.
    /// </param>
    /// <returns>The block, which every library of the assembly is given for the name.</returns>
    /// <exception cref="InvalidOperationException">
    /// The block has its storage already, and that is smaller than
    /// <paramref name="size"/> or would never be given the first values;
    /// or another block data subprogram gives the block its first values.
    /// </exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public FortranCommonBlock DeclareCommonBlock<TLibrary>(string name, long size, delegate*<byte*, void> storeInitialValues = null)
        where TLibrary : class, IFortranLibrary =>
        DeclareCommonBlock(typeof(TLibrary), name, size, storeInitialValues);

    // The one way a block is declared, by the class of the library,
    // which says its assembly too.
    internal FortranCommonBlock DeclareCommonBlock(Type library, string name, long size, delegate*<byte*, void> storeInitialValues = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        var assembly = library.Assembly;
        ArgumentNullException.ThrowIfNull(name);
        ArgumentOutOfRangeException.ThrowIfNegative(size);

        if (!_commonBlocks.TryGetValue((assembly, name), out var block))
        {
            block = new FortranCommonBlock(_heap, assembly, name);
            _commonBlocks.Add((assembly, name), block);
        }

        block.Declare(size, library);
        if (storeInitialValues != null)
        {
            block.SetInitialValues(storeInitialValues, library);
        }

        return block;
    }
}
