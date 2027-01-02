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
/// Each is rounded correctly in both precisions, so each is one result
/// at every level of accuracy, and none takes a context.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Gives the error function of a number, as <c>ERF</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest erf(x) that the type holds, between minus one and one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Erf(double x) => SpecialFunctions.Erf(x);

    /// <summary>Gives the error function of a number in single precision, as <c>ERF</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest erf(x) that the type holds, between minus one and one.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Erf(float x) => SpecialFunctionsF.Erf(x);

    /// <summary>Gives the complement of the error function of a number, as <c>ERFC</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest erfc(x) that the type holds, between nothing and two.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Erfc(double x) => SpecialFunctions.Erfc(x);

    /// <summary>Gives the complement of the error function of a number in single precision, as <c>ERFC</c> does, rounded correctly.</summary>
    /// <param name="x">The number.</param>
    /// <returns>The number nearest erfc(x) that the type holds, between nothing and two.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Erfc(float x) => SpecialFunctionsF.Erfc(x);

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
