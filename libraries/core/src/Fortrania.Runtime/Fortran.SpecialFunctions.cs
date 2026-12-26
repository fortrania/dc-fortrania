// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.CompilerServices;
using Dracocephalum.Numerics;

namespace Fortrania.Runtime;

/// <content>
/// The special functions of Fortran 2008, <c>ERF</c> and <c>ERFC</c>, which
/// the platform's own <c>Math</c> does not have: the routines of
/// <see cref="SpecialFunctions"/>, which have the same result on every
/// machine.
/// </content>
/// <remarks>
/// In double precision there is one routine. In single precision there
/// are two results to choose between, and the context's level of accuracy
/// chooses: at the first level, <see cref="ArithmeticAccuracy.Basic"/>,
/// the routine for single precision, every step taken in it, which is
/// what a program built with the C library it is ported from gets; at
/// every level above, the function in double precision converted, which
/// is the nearest single-precision value.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Gives the error function of a number, as <c>ERF</c> does.</summary>
    /// <param name="x">The number.</param>
    /// <returns>erf(x), between minus one and one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Erf(double x) => SpecialFunctions.Erf(x);

    /// <summary>Gives the error function of a number in single precision, as <c>ERF</c> does, by the routine the context's level of accuracy chooses.</summary>
    /// <param name="context">The context of the program that calls, whose level of accuracy chooses the routine.</param>
    /// <param name="x">The number.</param>
    /// <returns>erf(x), between minus one and one.</returns>
    public static float Erf(FortranContext context, float x) =>
        context.ArithmeticAccuracy == ArithmeticAccuracy.Basic ? SpecialFunctions.Erf(x) : (float)SpecialFunctions.Erf((double)x);

    /// <summary>Gives the complement of the error function of a number, as <c>ERFC</c> does.</summary>
    /// <param name="x">The number.</param>
    /// <returns>erfc(x), between nothing and two.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Erfc(double x) => SpecialFunctions.Erfc(x);

    /// <summary>Gives the complement of the error function of a number in single precision, as <c>ERFC</c> does, by the routine the context's level of accuracy chooses.</summary>
    /// <param name="context">The context of the program that calls, whose level of accuracy chooses the routine.</param>
    /// <param name="x">The number.</param>
    /// <returns>erfc(x), between nothing and two.</returns>
    public static float Erfc(FortranContext context, float x) =>
        context.ArithmeticAccuracy == ArithmeticAccuracy.Basic ? SpecialFunctions.Erfc(x) : (float)SpecialFunctions.Erfc((double)x);
}
