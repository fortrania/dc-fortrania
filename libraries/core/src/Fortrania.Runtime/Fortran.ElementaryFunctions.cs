// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.CompilerServices;
using Dracocephalum.Numerics;

namespace Fortrania.Runtime;

/// <content>
/// The elementary functions that are the runtime's own and not the
/// platform's: <c>SIN</c> and <c>COS</c> in double precision, the
/// routines of <see cref="ElementaryFunctions"/>, which are rounded
/// correctly and so have the same result on every machine.
/// </content>
/// <remarks>
/// The platform's own take each system's mathematical library, whose
/// results differ from one system to another in the last place. The
/// functions not here yet are still the platform's.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Gives the sine of a number, as <c>SIN</c> does of one in double precision.</summary>
    /// <param name="x">The number, an angle in radians.</param>
    /// <returns>sin(x), rounded correctly.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Sin(double x) => ElementaryFunctions.Sin(x);

    /// <summary>Gives the cosine of a number, as <c>COS</c> does of one in double precision.</summary>
    /// <param name="x">The number, an angle in radians.</param>
    /// <returns>cos(x), rounded correctly.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Cos(double x) => ElementaryFunctions.Cos(x);
}
