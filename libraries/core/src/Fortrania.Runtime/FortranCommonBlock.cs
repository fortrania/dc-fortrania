// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <summary>
/// A common block of a program: storage that every program unit naming
/// the block shares, each laying it out with its own variables. A library
/// declares the blocks its units name, with the bytes they take of each,
/// when it is made; the storage is taken the first time a procedure uses
/// the block, as large as the most any library had declared by then, and
/// it is zero. From then on it never moves and never grows.
/// </summary>
/// <remarks>
/// <para>
/// Like the rest of what a context holds for its program, a block serves
/// one caller at a time and takes no lock.
/// </para>
/// <para>
/// <see cref="GetOrAllocate"/> is written into translated code by the
/// translator, which lays the block out with the variables of the unit
/// that asks, and is public for that alone: it is not meant to be called
/// from a host's code. A host that looks at a block reads
/// <see cref="Address"/>, which takes nothing.
/// </para>
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe class FortranCommonBlock
{
    // What a block's address is a multiple of, which serves any numeric
    // type.
    private const int Alignment = 16;

    private readonly FortranHeapContext _heap;
    private byte* _address;
    private string _largestDeclarer = string.Empty;

    // What stores the block's first values, run once when its storage is
    // taken, and the class of the library that brought it, by which a
    // second library of the class is known: two addresses of one method
    // need not be equal.
    private delegate*<byte*, void> _storeInitialValues;
    private Type? _initialValuesFrom;

    internal FortranCommonBlock(FortranHeapContext heap, Assembly assembly, string name)
    {
        _heap = heap;
        Assembly = assembly;
        Name = name;
    }

    /// <summary>Gets what the block's name is known within: the assembly whose libraries share it, which is their project.</summary>
    public Assembly Assembly { get; }

    /// <summary>Gets the block's name, in upper case; empty for blank common.</summary>
    public string Name { get; }

    /// <summary>Gets the bytes of the block: the most any library has declared, which is what it has once its storage is taken.</summary>
    public long Size { get; private set; }

    /// <summary>Gets the address of the block's first byte, or null while no procedure has used the block.</summary>
    public byte* Address => _address;

    /// <summary>
    /// Gives the address of the block's first byte, taking the block's
    /// storage where it has none yet: its bytes are zero, but for the
    /// first values a block data subprogram has for it.
    /// </summary>
    /// <returns>The address, which never changes.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte* GetOrAllocate() => _address != null ? _address : Allocate();

    // A library says how many bytes its units take of the block. One that
    // takes no more than the block has joins it, before its storage is
    // taken or after; one that takes more makes the block larger while it
    // has no storage, and is refused once it has.
    internal void Declare(long size, Type library)
    {
        if (size <= Size)
        {
            return;
        }

        if (_address != null)
        {
            throw new InvalidOperationException(
                $"{Describe()} has its storage, {Size} bytes as {_largestDeclarer} declares it, and the library {library.Name} declares it with {size}. "
                + "Storage that is in use cannot grow: make the library before any procedure that uses the block runs.");
        }

        Size = size;
        _largestDeclarer = library.Name;
    }

    // A library brings what stores the block's first values, those a
    // block data subprogram of it has for the block. A second library of
    // a class brings what the first brought, and is given no say.
    internal void SetInitialValues(delegate*<byte*, void> store, Type library)
    {
        if (_initialValuesFrom == library)
        {
            return;
        }

        if (_initialValuesFrom is not null)
        {
            throw new InvalidOperationException(
                $"{Describe()} is given its first values by a block data subprogram of {_initialValuesFrom.Name}, and one of {library.Name} would give them too. "
                + "A block has them from one block data subprogram.");
        }

        if (_address != null)
        {
            throw new InvalidOperationException(
                $"{Describe()} has its storage, and {library.Name} comes with its first values, which it would never be given. "
                + "Make the library before any procedure that uses the block runs.");
        }

        _storeInitialValues = store;
        _initialValuesFrom = library;
    }

    // Kept out of what calls it: it runs once for a block, and a
    // procedure that names the block reads the address at every call.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private byte* Allocate()
    {
        _address = _heap.Allocate(FortranHeapUsage.CommonBlocks, Size, Alignment);
        if (_storeInitialValues != null)
        {
            _storeInitialValues(_address);
        }

        return _address;
    }

    private string Describe() =>
        $"{(Name.Length == 0 ? "Blank common" : $"The common block {Name}")} of {Assembly.GetName().Name}";
}
