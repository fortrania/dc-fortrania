using Shouldly;

namespace Fortrania.Trials.Tests;

public class CharacterEqualityTrialsTests
{
    [Fact]
    public void Test_WhateverTheTwoLengthsAndWhereverTheValuesDiffer_ShouldSayWhatTheFrameworksComparisonSays()
    {
        // Arrange
        var benchmarks = new CharacterEqualityTrials();

        // Act
        var byTheRuntime = benchmarks.Test(useRuntime: true);
        var byTheFramework = benchmarks.Test(useRuntime: false);

        // Assert
        byTheRuntime.ShouldBe(byTheFramework);
        byTheRuntime.ShouldContain(true);
        byTheRuntime.ShouldContain(false);
    }
}
