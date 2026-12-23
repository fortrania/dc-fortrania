// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using Dracocephalum.Numerics.Kernels;

namespace Fortrania.Runtime;

/// <summary>
/// A plan a context keeps for the products of one type and sizes, so that
/// the next of them is not planned again.
/// </summary>
/// <param name="ElementType">The type of an element; nothing where no plan is kept.</param>
/// <param name="Rows">How many rows the first matrix and the product have.</param>
/// <param name="Columns">How many columns the second matrix and the product have.</param>
/// <param name="Shared">How many columns the first matrix has, and rows the second.</param>
/// <param name="Plan">The plan made for them.</param>
internal readonly record struct PlannedMatrixProduct(Type? ElementType, long Rows, long Columns, long Shared, MatrixProductPlan Plan)
{
    /// <summary>Says whether the plan kept is of a product of this type and these sizes.</summary>
    /// <param name="elementType">The type of an element.</param>
    /// <param name="rows">How many rows the product has.</param>
    /// <param name="columns">How many columns the product has.</param>
    /// <param name="shared">How many products each sum has.</param>
    /// <returns>Whether the plan serves such a product.</returns>
    internal bool IsOf(Type elementType, long rows, long columns, long shared) =>
        ReferenceEquals(ElementType, elementType) && Rows == rows && Columns == columns && Shared == shared;
}
