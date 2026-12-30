using System.ComponentModel;
using System.Reflection;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The members of the runtime that are public only so that translated
/// code can call them: each is to stay out of what an editor offers a
/// host, and what the runtime alone calls is not to be public at all.
/// </summary>
public class TranslatedCodeOnlyMemberTests
{
    [Theory]
    [InlineData(typeof(StaticLayoutArena), nameof(StaticLayoutArena.Register))]
    [InlineData(typeof(DynamicLayoutArena), nameof(DynamicLayoutArena.Declare))]
    [InlineData(typeof(DynamicLayoutArena), nameof(DynamicLayoutArena.TryTakeFromStack))]
    [InlineData(typeof(DynamicLayoutArena), nameof(DynamicLayoutArena.GetMark))]
    [InlineData(typeof(DynamicLayoutArena), nameof(DynamicLayoutArena.Take))]
    [InlineData(typeof(DynamicLayoutArena), nameof(DynamicLayoutArena.Release))]
    [InlineData(typeof(DynamicLayoutArena), nameof(DynamicLayoutArena.Clear))]
    [InlineData(typeof(FortranHeapContext), nameof(FortranHeapContext.AllocateSavedState))]
    [InlineData(typeof(FortranSharedMemoryContext), nameof(FortranSharedMemoryContext.DeclareCommonBlock))]
    [InlineData(typeof(FortranCommonBlock), nameof(FortranCommonBlock.GetOrAllocate))]
    [InlineData(typeof(FortranContext), nameof(FortranContext.SuspendCallScope))]
    [InlineData(typeof(FortranContext), nameof(FortranContext.ResumeCallScope))]
    [InlineData(typeof(FortranContext), nameof(FortranContext.NeedsCallScope))]
    [InlineData(typeof(FortranContext), nameof(FortranContext.EnterCallScope))]
    [InlineData(typeof(FortranContext), nameof(FortranContext.LeaveCallScope))]
    [InlineData(typeof(Fortran), nameof(Fortran.SpecOf))]
    [InlineData(typeof(Fortran), nameof(Fortran.Stop))]
    [InlineData(typeof(Fortran), nameof(Fortran.Exit))]
    public void Member_WhenOnlyTranslatedCodeCallsIt_ShouldBeHiddenFromAnEditor(Type type, string name)
    {
        // Arrange
        var sut = type.GetMember(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);

        // Act
        var states = sut.Select(member => member.GetCustomAttribute<EditorBrowsableAttribute>()?.State).ToList();

        // Assert
        states.ShouldNotBeEmpty();
        states.ShouldAllBe(state => state == EditorBrowsableState.Never);
    }

    [Theory]
    [InlineData("Push")]
    [InlineData("Pop")]
    public void Member_WhenOnlyTheRuntimeCallsIt_ShouldNotBePublic(string name)
    {
        // Arrange
        var sut = typeof(StaticLayoutArena);

        // Act
        var members = sut.GetMember(name, BindingFlags.Public | BindingFlags.Instance);

        // Assert
        members.ShouldBeEmpty();
    }
}
