// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.
//
// The generator is xoshiro256** by David Blackman and Sebastiano Vigna,
// "Scrambled Linear Pseudorandom Number Generators", ACM Transactions on
// Mathematical Software 47 (2021), written here from the algorithm their
// public-domain reference describes: https://prng.di.unimi.it/. Seeding a
// state from one word through SplitMix64 is the way they recommend.

#nullable enable

using System.Numerics;

namespace Fortrania.Runtime;

/// <summary>
/// The xoshiro256** generator: four words of state, a period of
/// 2<sup>256</sup> − 1, and 64 bits from each step. The context draws
/// <c>RANDOM_NUMBER</c>'s values from one.
/// </summary>
/// <remarks>
/// A state of nothing but zeros gives only zeros; no seed the context
/// makes or is given leads to one, and the generator does not look.
/// </remarks>
internal struct Xoshiro256StarStar
{
    private ulong _s0;
    private ulong _s1;
    private ulong _s2;
    private ulong _s3;

    /// <summary>Gets or sets the word of the state at a place, from 0 to 3.</summary>
    /// <param name="index">The place.</param>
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

    /// <summary>Gives a state made from one word, each of the four the next value of SplitMix64 from it.</summary>
    /// <param name="seed">The word, of any value.</param>
    /// <returns>The state.</returns>
    public static Xoshiro256StarStar FromSplitMix64(ulong seed)
    {
        var state = default(Xoshiro256StarStar);
        for (var index = 0; index < 4; index++)
        {
            seed = MixSplit64(seed);
            state[index] = seed;
        }

        return state;
    }

    /// <summary>Gives the next 64 bits and steps the state.</summary>
    /// <returns>The bits, every one as good as another.</returns>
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

    // One step of SplitMix64 from a word, as a function of it: the next
    // word is this one fed back.
    private static ulong MixSplit64(ulong word)
    {
        var mixed = word + 0x9E3779B97F4A7C15;
        mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9;
        mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EB;
        return mixed ^ (mixed >> 31);
    }
}
