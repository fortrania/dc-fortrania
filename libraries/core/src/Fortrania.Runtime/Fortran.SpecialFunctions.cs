// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.CompilerServices;
using Dracocephalum.Numerics;

namespace Fortrania.Runtime;

/// <content>
/// The special functions of Fortran 2008, <c>ERF</c>, <c>ERFC</c>,
/// <c>GAMMA</c> and <c>LOG_GAMMA</c>, which the platform's own
/// <c>Math</c> does not have: the
/// routines of <see cref="SpecialFunctions"/> and, of a number in single
/// precision, of <see cref="SpecialFunctionsF"/>, which have the same
/// result on every machine.
/// </content>
/// <remarks>
/// <para>
/// The gamma function and its logarithm are rounded correctly in both
/// precisions, so each is
/// one result at every level of accuracy.
/// </para>
/// <para>
/// Of the error function and its complement
/// in double precision there is one routine. In single precision there
/// are two results to choose between, and the context's level of accuracy
/// chooses: at the first level, <see cref="ArithmeticAccuracy.Basic"/>,
/// the routine for single precision, every step taken in it, which is
/// what a program built with the C library it is ported from gets; at
/// every level above, the function in double precision converted, which
/// is the nearest single-precision value.
/// </para>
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
        context.ArithmeticAccuracy == ArithmeticAccuracy.Basic ? SpecialFunctionsF.Erf(x) : (float)SpecialFunctions.Erf((double)x);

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
        context.ArithmeticAccuracy == ArithmeticAccuracy.Basic ? SpecialFunctionsF.Erfc(x) : (float)SpecialFunctions.Erfc((double)x);

    /// <summary>Gives the gamma function of a number, as <c>GAMMA</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest gamma(x) that the type holds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Gamma(double x) => SpecialFunctions.Gamma(x);

    /// <summary>Gives the gamma function of a number in single precision, as <c>GAMMA</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest gamma(x) that the type holds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Gamma(float x) => SpecialFunctionsF.Gamma(x);

    /// <summary>Gives the logarithm of the size of the gamma function of a number, as <c>LOG_GAMMA</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest the logarithm of the size of gamma(x) that the type holds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double LogGamma(double x) => SpecialFunctions.LogGamma(x);

    /// <summary>Gives the logarithm of the size of the gamma function of a number in single precision, as <c>LOG_GAMMA</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest the logarithm of the size of gamma(x) that the type holds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float LogGamma(float x) => SpecialFunctionsF.LogGamma(x);
}
