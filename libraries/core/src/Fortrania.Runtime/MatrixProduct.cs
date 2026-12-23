// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fortrania.Runtime;

/// <summary>
/// The runtime's kernel: its routines that work over many elements at
/// once, behind <see cref="Fortran"/>, the core of the runtime that
/// generated code calls. Each routine here dispatches: it chooses the
/// arithmetic and the backend and calls that backend's routine; the
/// backends are the nested classes, <see cref="Simd"/> and
/// <see cref="Scalar"/>, with a file for each family of routines, and the
/// arithmetic is a type argument of theirs. Not a kernel of SPICE's, which
/// is a file of data.
/// </summary>
/// <remarks>
/// The arithmetic says which bits a routine gives, and is the program's to
/// choose; the backend says what works them out, and is the platform's, by
/// the vectors it has and uses. Every backend gives an arithmetic's bits,
/// which the tests hold <see cref="Simd"/> to, against <see cref="Scalar"/>.
/// Strict arithmetic gives the textbook's bits, every operation rounded
/// where the program writes it and every sum taken in the definition's
/// order: it is the level <see cref="ArithmeticAccuracy.Basic"/>. Fused
/// arithmetic, which every level above it takes, rounds a product and
/// its sum once, and takes a sum in the order its level names. The level
/// is the kernel's options', <see cref="KernelOptions"/>, with what else
/// a routine works by.
/// <c>docs/planned/optimization.md</c> has both kinds of arithmetic and
/// the rule between them. A routine takes addresses and lengths, holds
/// nothing, and knows no context.
/// </remarks>
internal static unsafe partial class MatrixProduct
{
    /// <summary>Plans a product of two matrices from its sizes: the arithmetic the process chose, the backend the platform has, the routine, and the workspace it wants.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="settings">What the context's kernel works by.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <returns>The plan, which <c>MultiplyMatrices</c> carries out given its workspace.</returns>
    public static MatrixProductPlan PlanMultiplyMatrices<T>(KernelOptions settings, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
    {
        // The settings are read here and nowhere after, so no loop sees
        // them. The first level is strict arithmetic, the plain loop's;
        // integers have nothing to fuse and no order to gain by, and keep
        // to it at every level.
        var hasVectors = KernelVectors.HasAny<T>(settings.MaxVectorBitWidth);
        if (settings.ArithmeticAccuracy != ArithmeticAccuracy.Basic && (typeof(T) == typeof(double) || typeof(T) == typeof(float)))
        {
            var order = SummationOrder.Choose(settings.ArithmeticAccuracy, rows, columns, (int)Math.Min(shared, int.MaxValue));

            // The highest level takes singles' sums in doubles, which
            // came nearer than every rounding error kept in singles and
            // sooner, on either backend alike.
            if (typeof(T) == typeof(float) && order.Kind == SummationKind.Compensated)
            {
                return PlanWidened(hasVectors, settings.MaxVectorBitWidth, rows, columns, shared, WidenedBlockElements);
            }

            return hasVectors ? Simd.PlanOrdered<T>(rows, columns, shared, order, settings.MaxVectorBitWidth) : new(MatrixProductRoutine.OrderedScalar, order, default, 0);
        }

        return hasVectors ? Simd.PlanStrict<T>(rows, columns, shared, settings.MaxVectorBitWidth) : new(MatrixProductRoutine.Scalar, default, default, 0);
    }

    /// <summary>Gives the product of two matrices, as <c>MATMUL</c> does, as planned: each element the sum of the products along the dimension the two share.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan <see cref="PlanMultiplyMatrices{T}"/> made for these sizes.</param>
    /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="workspace">Memory of the bytes the plan asks for, on a line of the cache, which holds nothing the routine needs and nothing to keep; nothing where the plan asks for none.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void MultiplyMatrices<T>(MatrixProductPlan plan, T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, byte* workspace)
        where T : unmanaged, INumber<T>
    {
        switch (plan.Routine)
        {
            case MatrixProductRoutine.Scalar or MatrixProductRoutine.Tiny:
                Scalar.MultiplyMatrices<T, StrictArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
                break;
            case MatrixProductRoutine.OrderedTiny:
                // One part from end to end is the sum nobody ordered. The
                // plan says which of the two it is: whatever is asked of
                // the order here costs such a product as much as its loops.
                Scalar.MultiplyMatrices<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
                break;
            case MatrixProductRoutine.OrderedTinyInParts:
                Simd.MultiplyTinyInParts<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Order.PartLength);
                break;
            case MatrixProductRoutine.OrderedRowInOrder:
                Simd.MultiplyRowInOrder<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, columns, shared, plan.Order.PartLength > 0 ? plan.Order.PartLength : Math.Max(shared, 1));
                break;
            case MatrixProductRoutine.Small:
                left = PlaceOnLines(in plan, left, ref leftColumnStride, rows, shared, workspace);

                // One sum from end to end, which is the order nobody set.
                Simd.MultiplyOrderedSmall<T, StrictArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, default, plan.Vectors);
                break;
            case MatrixProductRoutine.Tiled:
                left = PlaceOnLines(in plan, left, ref leftColumnStride, rows, shared, workspace);
                Simd.MultiplyTiled<T, StrictArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Vectors);
                break;
            case MatrixProductRoutine.Packed:
                Simd.MultiplyPacked<T, StrictArithmetic<T>>(left, 1, leftColumnStride, right, 1, rightColumnStride, product, rows, columns, shared, plan.Vectors, workspace);
                break;
            case MatrixProductRoutine.ColumnByRow:
                Simd.MultiplyColumnByRow<T, StrictArithmetic<T>>(left, right, rightColumnStride, product, rows, columns, plan.Vectors);
                break;
            case MatrixProductRoutine.RowInOrder:
                Simd.MultiplyRowInOrder<T, StrictArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, columns, shared, Math.Max(shared, 1));
                break;
            case MatrixProductRoutine.OrderedScalar:
                Scalar.MultiplyMatrices<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Order);
                break;
            case MatrixProductRoutine.Dot2:
                Simd.MultiplyDot2<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Vectors, workspace);
                break;
            case MatrixProductRoutine.OrderedCompensated:
                Simd.MultiplyOrderedCompensated<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Order, plan.Vectors, workspace);
                break;
            case MatrixProductRoutine.OrderedSmall:
                left = PlaceOnLines(in plan, left, ref leftColumnStride, rows, shared, workspace);
                Simd.MultiplyOrderedSmall<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Order, plan.Vectors);
                break;
            case MatrixProductRoutine.OrderedStriped:
                Simd.MultiplyStriped<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Order, plan.Vectors, KernelVectors.HasThirtyTwoRegisters);
                break;
            case MatrixProductRoutine.OrderedInPlace:
                left = PlaceOnLines(in plan, left, ref leftColumnStride, rows, shared, workspace);
                Simd.MultiplyOrderedInPlace<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.Order, plan.Vectors);
                break;
            case MatrixProductRoutine.OrderedColumnByRow:
                Simd.MultiplyColumnByRow<T, FusedArithmetic<T>>(left, right, rightColumnStride, product, rows, columns, plan.Vectors);
                break;
            case MatrixProductRoutine.OrderedPacked:
                Simd.MultiplyOrdered<T, FusedArithmetic<T>>(left, 1, leftColumnStride, right, 1, rightColumnStride, product, rows, columns, shared, plan.Order, plan.Vectors, workspace);
                break;
            case MatrixProductRoutine.Widened:
                MultiplyWidened(in plan, (float*)left, 1, leftColumnStride, (float*)right, 1, rightColumnStride, (float*)product, rows, columns, shared, WidenedBlockElements, workspace);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(plan), plan.Routine, null);
        }
    }

    /// <summary>
    /// The backend of the processor's vectors: micro-kernels, and the
    /// loops of a small product, in vectors of 512, 256 or 128 bits, the
    /// widest the plan allows of those the processor has; the strict
    /// tiles and a few loops beside in vectors of 512 bits or of the
    /// width the platform chooses; then single elements, each element of
    /// a result in the order <see cref="Scalar"/> gives it.
    /// </summary>
    /// <remarks>
    /// Taken where the platform has vectors. A routine here runs without
    /// them too, slowly, as the platform carries out its vectors' operations
    /// one element at a time, which is what lets the tests hold it to
    /// <see cref="Scalar"/> on any machine.
    /// </remarks>
    internal static partial class Simd;

    /// <summary>
    /// The scalar backend: each result one element at a time, as the textbook
    /// has it, and so the definition of what an arithmetic gives. A processor
    /// without vectors runs it, and the tests hold the other backends to it.
    /// </summary>
    internal static partial class Scalar;
}
