using Shouldly;

namespace Fortrania.Trials.Tests;

public class CharacterAssignTrialsTests
{
    [Fact]
    public void Assign_WhateverTheTwoLengths_ShouldLeaveTheBytesTheFrameworksCopyAndFillLeave()
    {
        // Arrange
        var benchmarks = new CharacterAssignTrials();
        benchmarks.Allocate();
        try
        {
            // Act
            var byTheRuntime = benchmarks.Assign(useRuntime: true);
            var byCopyAndFill = benchmarks.Assign(useRuntime: false);

            // Assert: the target's bytes, and nothing before or after them.
            byTheRuntime.ShouldBe(byCopyAndFill);
        }
        finally
        {
            benchmarks.Free();
        }
    }
}
