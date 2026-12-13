namespace Dracocephalum.Fortrania.Tests.Features;

/// <summary>One row of <c>FEATURES.md</c>, as the heading of its probe says it.</summary>
/// <param name="Name">The name of the row, which is its file's.</param>
/// <param name="File">The probe, a small program that uses the feature, or nothing for a row that has none.</param>
/// <param name="Feature">The feature, as the row says it.</param>
/// <param name="Standard">The standard that has the feature.</param>
/// <param name="Area">The area of that standard the feature is of.</param>
/// <param name="Status">Whether it is translated: done, in part or not yet.</param>
/// <param name="Order">Where the row stands among all rows, the least first.</param>
/// <param name="Note">What is said beside the status, or nothing.</param>
/// <param name="Variances">The variances of the feature, each by the name <c>VARIANCES.md</c> gives it.</param>
internal sealed record FeatureRow(
    string Name,
    string? File,
    string Feature,
    string Standard,
    string Area,
    string Status,
    int Order,
    string Note,
    IReadOnlyList<string> Variances);
