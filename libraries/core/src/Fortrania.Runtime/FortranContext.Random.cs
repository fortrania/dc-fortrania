// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Fortrania.Runtime;

/// <content>
/// <c>RANDOM_NUMBER</c> and <c>RANDOM_SEED</c>, which give the numbers the
/// reference compiler's library gives, bit for bit, for the same seed: the
/// same generator, xoshiro256**, the seed put into it the same way, and
/// each number made from the same bits. Each context draws from a
/// generator of its own, which starts from the system's entropy until a
/// program puts a seed, so that two runs that put none differ, as they do
/// with the reference compiler.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranContext
{
    /// <summary>How many default integers a seed is: what <c>RANDOM_SEED ( SIZE = n )</c> gives, as the reference compiler's.</summary>
    public const int RandomSeedSize = 8;

    // Each word of the seed a program puts is kept in the state exclusive
    // or one of these, and given back through them again, so that a seed
    // of few bits set, as a program's often is, starts the generator
    // somewhere far from the poor states of few bits. They are the
    // reference compiler's, which a seed is to give the same numbers as.
    private static readonly ulong[] SeedKeys = [0xBD0C5B6E50C2DF49, 0xD46061CD46E1DF38, 0xBB4F4D4ED6103544, 0x114A583D0756AD39];

    private Xoshiro256StarStar _random;
    private bool _isRandomSeeded;

    /// <summary><c>CALL RANDOM_NUMBER ( HARVEST )</c> of a default real: one value from the context's generator.</summary>
    /// <param name="harvest">Is set to the value, at least 0 and less than 1. An array is given one element at a time, in the order its elements lie.</param>
    public void RandomNumber(float* harvest)
    {
        // The upper 24 bits of the upper half, as many as the real holds:
        // a whole number under 2 to the 32nd, made exactly a real and
        // brought under 1 exactly.
        var bits = (uint)(DrawRandom() >> 32) & 0xFFFFFF00;
        *harvest = MathF.ScaleB(bits, -32);
    }

    /// <summary><c>CALL RANDOM_NUMBER ( HARVEST )</c> of a double precision real: one value from the context's generator.</summary>
    /// <param name="harvest">Is set to the value, at least 0 and less than 1. An array is given one element at a time, in the order its elements lie.</param>
    public void RandomNumber(double* harvest)
    {
        // The upper 53 bits, as the default real takes its 24.
        var bits = DrawRandom() & 0xFFFFFFFFFFFFF800;
        *harvest = Math.ScaleB(bits, -64);
    }

    /// <summary><c>CALL RANDOM_SEED</c>: the context's generator starts again from the system's entropy.</summary>
    public void RandomSeed() => SeedRandomFromSystem();

    /// <summary><c>CALL RANDOM_SEED ( SIZE )</c>.</summary>
    /// <param name="size">Is set to <see cref="RandomSeedSize"/>; nothing where it is left out.</param>
    public void RandomSeed(int* size) => RandomSeed(size, null, 0, null, 0);

    /// <summary><c>CALL RANDOM_SEED ( SIZE, PUT )</c>, of which a program gives one.</summary>
    /// <param name="size">Is set to <see cref="RandomSeedSize"/>; nothing where it is left out.</param>
    /// <param name="put">The seed to start the generator from; nothing where it is left out.</param>
    /// <param name="putLength">How many elements <paramref name="put"/> has, of which the first <see cref="RandomSeedSize"/> are read.</param>
    public void RandomSeed(int* size, int* put, int putLength) => RandomSeed(size, put, putLength, null, 0);

    /// <summary><c>CALL RANDOM_SEED ( SIZE, PUT, GET )</c>, of which a program gives one, or none.</summary>
    /// <param name="size">Is set to <see cref="RandomSeedSize"/>; nothing where it is left out.</param>
    /// <param name="put">The seed to start the generator from; nothing where it is left out.</param>
    /// <param name="putLength">How many elements <paramref name="put"/> has, of which the first <see cref="RandomSeedSize"/> are read.</param>
    /// <param name="get">Is set to the seed the generator would go on from, were it put; nothing where it is left out.</param>
    /// <param name="getLength">How many elements <paramref name="get"/> has, of which the first <see cref="RandomSeedSize"/> are set.</param>
    /// <exception cref="ArgumentException">More than one of <paramref name="size"/>, <paramref name="put"/> and <paramref name="get"/> is given, which a translation never calls.</exception>
    /// <exception cref="FortranArgumentException"><paramref name="put"/> or <paramref name="get"/> has fewer elements than a seed.</exception>
    public void RandomSeed(int* size, int* put, int putLength, int* get, int getLength)
    {
        var given = (size is not null ? 1 : 0) + (put is not null ? 1 : 0) + (get is not null ? 1 : 0);
        if (given > 1)
        {
            throw new ArgumentException("RANDOM_SEED takes one of SIZE, PUT and GET at most.");
        }

        if (given == 0)
        {
            SeedRandomFromSystem();
        }
        else if (size is not null)
        {
            *size = RandomSeedSize;
        }
        else if (put is not null)
        {
            RequireSeedLength("PUT", putLength);
            PutSeed(new ReadOnlySpan<int>(put, RandomSeedSize));
        }
        else
        {
            RequireSeedLength("GET", getLength);
            GetSeed(new Span<int>(get, RandomSeedSize));
        }
    }

    private static void RequireSeedLength(string name, int length)
    {
        if (length < RandomSeedSize)
        {
            throw new FortranArgumentException($"The array {name} of RANDOM_SEED has {length} elements, and a seed has {RandomSeedSize}.");
        }
    }

    private ulong DrawRandom()
    {
        if (!_isRandomSeeded)
        {
            SeedRandomFromSystem();
        }

        return _random.Next();
    }

    private void SeedRandomFromSystem()
    {
        Span<byte> entropy = stackalloc byte[sizeof(ulong)];
        RandomNumberGenerator.Fill(entropy);
        _random = Xoshiro256StarStar.FromSplitMix64(BinaryPrimitives.ReadUInt64LittleEndian(entropy));
        _isRandomSeeded = true;
    }

    // A seed's integers are taken as the reference compiler takes them,
    // last first, two to a word, the earlier of the two the upper half:
    // the order its library lays them in memory on a machine that keeps
    // the lower byte first, on which it was measured.
    private void PutSeed(ReadOnlySpan<int> seed)
    {
        for (var word = 0; word < 4; word++)
        {
            var lower = (uint)seed[RandomSeedSize - 1 - (2 * word)];
            var upper = (uint)seed[RandomSeedSize - 2 - (2 * word)];
            _random[word] = (lower | ((ulong)upper << 32)) ^ SeedKeys[word];
        }

        _isRandomSeeded = true;
    }

    private void GetSeed(Span<int> seed)
    {
        if (!_isRandomSeeded)
        {
            SeedRandomFromSystem();
        }

        for (var word = 0; word < 4; word++)
        {
            var bits = _random[word] ^ SeedKeys[word];
            seed[RandomSeedSize - 1 - (2 * word)] = (int)(uint)bits;
            seed[RandomSeedSize - 2 - (2 * word)] = (int)(uint)(bits >> 32);
        }
    }
}
