// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.
//
// The generator is xoshiro256** by David Blackman and Sebastiano Vigna,
// "Scrambled Linear Pseudorandom Number Generators", ACM Transactions on
// Mathematical Software 47 (2021), written here from the algorithm their
// public-domain reference describes: https://prng.di.unimi.it/.

#nullable enable

using System;
using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;

namespace Fortrania.Runtime;

/// <summary>
/// The random numbers of a context: a generator, xoshiro256**, with the
/// seeds of the reference compiler's library, so that a seed a program puts
/// gives the numbers that library gives for it, bit for bit. Until a seed is
/// put, the state is taken whole from the system's entropy, so that two runs
/// that put none differ, as they do with the reference compiler.
/// <see cref="Fortran"/>'s <c>RANDOM_NUMBER</c> and <c>RANDOM_SEED</c> draw
/// from and seed the one their context holds.
/// </summary>
/// <remarks>
/// It serves one caller at a time, as its context does.
/// </remarks>
internal sealed class FortranRandom
{
    /// <summary>How many default integers a seed is, as the reference compiler's.</summary>
    public const int SeedSize = 8;

    // Each word of a seed a program puts is kept in the state exclusive or
    // one of these, and given back through them again, so that a seed of
    // few bits set, as a program's often is, starts the generator far from
    // the poor states of few bits. They are the reference compiler's, which
    // a seed is to give the same numbers as.
    private static readonly ulong[] SeedKeys = [0xBD0C5B6E50C2DF49, 0xD46061CD46E1DF38, 0xBB4F4D4ED6103544, 0x114A583D0756AD39];

    private Xoshiro256StarStar _state;
    private bool _isSeeded;

    /// <summary>Gives the next 64 bits, from a state taken from the system's entropy where no seed was put.</summary>
    /// <returns>The bits.</returns>
    public ulong Next()
    {
        if (!_isSeeded)
        {
            Seed();
        }

        return _state.Next();
    }

    /// <summary>Takes the whole state from the system's entropy.</summary>
    public void Seed()
    {
        // The one state the generator cannot leave, all zeros, is a chance
        // of one in 2 to the 256th, and is not looked for.
        Span<byte> entropy = stackalloc byte[4 * sizeof(ulong)];
        RandomNumberGenerator.Fill(entropy);
        for (var word = 0; word < 4; word++)
        {
            _state[word] = BinaryPrimitives.ReadUInt64LittleEndian(entropy[(word * sizeof(ulong))..]);
        }

        _isSeeded = true;
    }

    /// <summary>Starts the generator from a seed a program puts.</summary>
    /// <param name="seed">The seed, <see cref="SeedSize"/> integers.</param>
    public void Put(ReadOnlySpan<int> seed)
    {
        // Taken as the reference compiler takes them, last first, two to a
        // word, the earlier of the two the upper half: the order its library
        // lays them in memory on a machine that keeps the lower byte first,
        // on which it was measured.
        for (var word = 0; word < 4; word++)
        {
            var lower = (uint)seed[SeedSize - 1 - (2 * word)];
            var upper = (uint)seed[SeedSize - 2 - (2 * word)];
            _state[word] = (lower | ((ulong)upper << 32)) ^ SeedKeys[word];
        }

        _isSeeded = true;
    }

    /// <summary>Gives the seed the generator would go on from, were it put.</summary>
    /// <param name="seed">Is set to the seed, <see cref="SeedSize"/> integers.</param>
    public void Get(Span<int> seed)
    {
        if (!_isSeeded)
        {
            Seed();
        }

        for (var word = 0; word < 4; word++)
        {
            var bits = _state[word] ^ SeedKeys[word];
            seed[SeedSize - 1 - (2 * word)] = (int)(uint)bits;
            seed[SeedSize - 2 - (2 * word)] = (int)(uint)(bits >> 32);
        }
    }

    // The xoshiro256** generator: four words of state, a period of 2 to the
    // 256th less one, and 64 bits from each step. A state of nothing but
    // zeros gives only zeros, and it does not look for one.
    private struct Xoshiro256StarStar
    {
        private ulong _s0;
        private ulong _s1;
        private ulong _s2;
        private ulong _s3;

        // The word of the state at a place, from 0 to 3.
        public ulong this[int index]
        {
            readonly get => index switch
            {
                0 => _s0,
                1 => _s1,
                2 => _s2,
                _ => _s3,
            };

            set
            {
                switch (index)
                {
                    case 0:
                        _s0 = value;
                        break;
                    case 1:
                        _s1 = value;
                        break;
                    case 2:
                        _s2 = value;
                        break;
                    default:
                        _s3 = value;
                        break;
                }
            }
        }

        // The next 64 bits, every one as good as another, and a step of the
        // state.
        public ulong Next()
        {
            var result = BitOperations.RotateLeft(_s1 * 5, 7) * 9;
            var shifted = _s1 << 17;
            _s2 ^= _s0;
            _s3 ^= _s1;
            _s1 ^= _s2;
            _s0 ^= _s3;
            _s2 ^= shifted;
            _s3 = BitOperations.RotateLeft(_s3, 45);
            return result;
        }
    }
}
