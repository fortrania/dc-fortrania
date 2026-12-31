// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// What a provider knows a file by, so that two names for one file are
/// found to be one: the name the provider compares files by, and, where the
/// operating system says which file that is, what the system knows it by.
/// A <see cref="FortranIO"/> holds, shares and counts a provider's files by
/// it, and a provider gives one from
/// <see cref="IFortranFileProvider.Identify"/>.
/// </summary>
/// <remarks>
/// <para>
/// Two that the system knows are equal where the system knows them as one
/// file, whatever their names; two it does not know are equal where their
/// names are; and one of each kind are never equal. A provider therefore
/// gives the files of one place all of one kind.
/// </para>
/// <para>
/// One that was never given a value has the empty name, and is equal to
/// another such.
/// </para>
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
readonly struct FortranFileIdentity : IEquatable<FortranFileIdentity>
{
    private readonly string? _name;
    private readonly UInt128 _fileId;
    private readonly ulong _volume;
    private readonly Kind _kind;
    private readonly FilePresence _presence;

    /// <summary>Initializes a new instance of the <see cref="FortranFileIdentity"/> struct for a file known by its name alone.</summary>
    /// <param name="name">The name, as the provider compares it: a disk's is the full path.</param>
    /// <param name="comparison">
    /// How two such names are compared: <see cref="StringComparison.Ordinal"/>, which it is unless given, or
    /// <see cref="StringComparison.OrdinalIgnoreCase"/> where the provider does not tell two spellings apart by case.
    /// </param>
    public FortranFileIdentity(string name, StringComparison comparison = StringComparison.Ordinal)
    {
        ArgumentNullException.ThrowIfNull(name);
        _name = name;
        _kind = comparison switch
        {
            StringComparison.Ordinal => Kind.Name,
            StringComparison.OrdinalIgnoreCase => Kind.NameIgnoringCase,
            _ => throw new ArgumentOutOfRangeException(nameof(comparison), comparison, "A file's name is compared as it is spelled, with or without its case."),
        };
    }

    // For a name the operating system was asked of and did not say
    // which file it is, with what it said of whether anything has the
    // name: known by the name, as any file the system says nothing of.
    internal FortranFileIdentity(string name, StringComparison comparison, FilePresence presence)
        : this(name, comparison)
    {
        _presence = presence;
    }

    // For a file the operating system says which it is: the volume it is
    // on and its number there, which every name of the file leads to. The
    // name is kept to be shown, and is no part of what is compared.
    internal FortranFileIdentity(string name, ulong volume, UInt128 fileId)
    {
        _name = name;
        _volume = volume;
        _fileId = fileId;
        _kind = Kind.System;
    }

    // What two identities are compared by. Zero is the name as it is
    // spelled, so that one never given a value compares as the empty name.
    private enum Kind : byte
    {
        Name,
        NameIgnoringCase,
        System,
    }

    /// <summary>Gets the name the file was asked for by, as the provider compares names: what is shown of the file, and what it is known by where the system says nothing of it.</summary>
    public string Name => _name ?? string.Empty;

    // Whether the operating system said which file this is.
    internal bool HasSystemId => _kind == Kind.System;

    // Whether the file is there, as the operating system said when it
    // was asked which file this is, which it says only of one that is
    // there: no part of what is compared, and true only of the moment it
    // was asked.
    internal FilePresence Presence => _kind == Kind.System ? FilePresence.Present : _presence;

    /// <summary>Tells whether two identities are of one file.</summary>
    /// <param name="left">One identity.</param>
    /// <param name="right">Another.</param>
    /// <returns>Whether they are of one file.</returns>
    public static bool operator ==(FortranFileIdentity left, FortranFileIdentity right) => left.Equals(right);

    /// <summary>Tells whether two identities are of two files.</summary>
    /// <param name="left">One identity.</param>
    /// <param name="right">Another.</param>
    /// <returns>Whether they are of two files.</returns>
    public static bool operator !=(FortranFileIdentity left, FortranFileIdentity right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(FortranFileIdentity other) =>
        _kind == other._kind
        && _kind switch
        {
            Kind.System => _volume == other._volume && _fileId == other._fileId,
            Kind.NameIgnoringCase => string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase),
            _ => string.Equals(Name, other.Name, StringComparison.Ordinal),
        };

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is FortranFileIdentity other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => _kind switch
    {
        Kind.System => HashCode.Combine(_volume, _fileId),
        Kind.NameIgnoringCase => Name.GetHashCode(StringComparison.OrdinalIgnoreCase),
        _ => Name.GetHashCode(StringComparison.Ordinal),
    };

    /// <summary>Gives the name, which is what is shown of a file.</summary>
    /// <returns><see cref="Name"/>.</returns>
    public override string ToString() => Name;
}
