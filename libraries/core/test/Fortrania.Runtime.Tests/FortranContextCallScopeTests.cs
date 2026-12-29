using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The call scope of a call from outside translated code: which features
/// a procedure is said to lack, that only those are opened and the same
/// closed, that none is left open where one cannot be opened, and that a
/// procedure entered while the scope is suspended is given its own.
/// </summary>
public unsafe class FortranContextCallScopeTests
{
    private const CallScopeFeatures Both = CallScopeFeatures.Arena | CallScopeFeatures.UnitDataTransfer;

    [Fact]
    public void EnterCallScope_WhenNoFeatureIsOpen_ShouldOpenBothAndLeaveCallScopeShouldCloseThem()
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.NeedsCallScope(Both, region).ShouldBeTrue();

        // Act
        var opened = sut.EnterCallScope(Both, region);
        var isUp = (region.CurrentSource, sut.IO.IsInCallScope, sut.StaticLayoutArena.Depth, sut.NeedsCallScope(Both, region));
        sut.LeaveCallScope(opened);

        // Assert
        opened.Features.ShouldBe(Both);
        isUp.ShouldBe((BufferSource.Arena, true, 1, false));
        region.CurrentSource.ShouldBe(BufferSource.None);
        sut.IO.IsInCallScope.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Fact]
    public void EnterCallScope_WhenOneFeatureIsOpenAlready_ShouldOpenTheOtherAloneAndLeaveTheFirstOpen()
    {
        // Arrange: data transfer followed for a call further out.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.IO.EnterCallScope();

        // Act
        var needs = sut.NeedsCallScope(Both, region);
        var opened = sut.EnterCallScope(Both, region);
        var again = sut.EnterCallScope(Both, region);
        sut.LeaveCallScope(again);
        sut.LeaveCallScope(opened);

        // Assert: the call inside finds both open and opens nothing.
        needs.ShouldBeTrue();
        opened.Features.ShouldBe(CallScopeFeatures.Arena);
        again.Features.ShouldBe(CallScopeFeatures.None);
        sut.IO.IsInCallScope.ShouldBeTrue();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.LeaveCallScope();
    }

    [Theory]
    [InlineData(BufferPlacement.Stack)]
    [InlineData(BufferPlacement.Balanced)]
    public void EnterCallScope_WhenTheRegionKeepsTheStack_ShouldOpenNoCopyOfTheArena(BufferPlacement placement)
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], placement, hasLargeBuffers: false);

        // Act
        var needsArena = sut.NeedsCallScope(CallScopeFeatures.Arena, region);
        var opened = sut.EnterCallScope(Both, region);
        var depth = sut.StaticLayoutArena.Depth;
        sut.LeaveCallScope(opened);

        // Assert
        needsArena.ShouldBeFalse();
        opened.Features.ShouldBe(CallScopeFeatures.UnitDataTransfer);
        depth.ShouldBe(0);
        sut.IO.IsInCallScope.ShouldBeFalse();
    }

    [Fact]
    public void EnterCallScope_OfAProcedureThatNeedsNoCopyOfTheArena_ShouldFollowDataTransferAlone()
    {
        // Arrange: a region placed in the arena, of which the procedure
        // asks nothing.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);

        // Act
        var nothing = sut.EnterCallScope(CallScopeFeatures.None, region);
        var needs = sut.NeedsCallScope(CallScopeFeatures.UnitDataTransfer, region);
        var opened = sut.EnterCallScope(CallScopeFeatures.UnitDataTransfer, region);
        var inside = (sut.NeedsCallScope(CallScopeFeatures.UnitDataTransfer, region), sut.EnterCallScope(CallScopeFeatures.UnitDataTransfer, region).Features);
        sut.LeaveCallScope(opened);

        // Assert
        nothing.Features.ShouldBe(CallScopeFeatures.None);
        needs.ShouldBeTrue();
        opened.Features.ShouldBe(CallScopeFeatures.UnitDataTransfer);
        inside.ShouldBe((false, CallScopeFeatures.None));
        sut.IO.IsInCallScope.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Fact]
    public void EnterCallScope_WhenDataTransferCannotBeFollowed_ShouldLeaveNoCopyOfTheArenaOpen()
    {
        // Arrange: the input and output's context is gone, so the second
        // feature refuses after the first was opened.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.IO.Dispose();

        // Act & Assert
        Should.Throw<ObjectDisposedException>(() => sut.EnterCallScope(Both, region));
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        region.CurrentSource.ShouldBe(BufferSource.None);
    }

    [Fact]
    public void EnterCallScope_WhenTheScopeIsSuspended_ShouldEnterOneOfTheCallsOwn()
    {
        // Arrange: a call with both features open, which calls out through a
        // procedure argument.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var outer = sut.EnterCallScope(Both, region);
        var first = region.Start;
        var before = sut.NeedsCallScope(Both, region);
        var target = new object();

        // Act: the call that comes back in.
        var given = sut.SuspendCallScope(target);
        var needs = sut.NeedsCallScope(Both, region);
        var inner = sut.EnterCallScope(Both, region);
        var inside = (sut.StaticLayoutArena.Depth, region.Start != first, sut.NeedsCallScope(Both, region));
        sut.LeaveCallScope(inner);
        var stillOut = sut.NeedsCallScope(Both, region);
        sut.ResumeCallScope();
        var back = (sut.NeedsCallScope(Both, region), region.Start == first);
        sut.LeaveCallScope(outer);

        // Assert: a copy and a scope of its own while it runs, and the
        // outer call's again once control is back.
        given.ShouldBeSameAs(target);
        before.ShouldBeFalse();
        needs.ShouldBeTrue();
        inner.Features.ShouldBe(Both);
        inside.ShouldBe((2, true, false));
        stillOut.ShouldBeTrue();
        back.ShouldBe((false, true));
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.IsInCallScope.ShouldBeFalse();
    }

    [Fact]
    public void LeaveCallScope_WhenACallThatSuspendedItEndedByAThrow_ShouldSetTheCountBackToWhatItWasAsItWasEntered()
    {
        // Arrange: a call out, a call back in with a scope of its own, and
        // a call out of that one which never comes back to resume it.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var outer = sut.EnterCallScope(Both, region);
        sut.SuspendCallScope(sut);
        var inner = sut.EnterCallScope(Both, region);
        sut.SuspendCallScope(sut);

        // Act: the throw passes the inner scope, and a host's method
        // catches it and returns.
        sut.LeaveCallScope(inner);
        var afterTheThrow = sut.NeedsCallScope(Both, region);
        sut.ResumeCallScope();
        var back = sut.NeedsCallScope(Both, region);
        sut.LeaveCallScope(outer);

        // Assert: one call out is still running after the throw, and none
        // once it returns.
        afterTheThrow.ShouldBeTrue();
        back.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Theory]
    [InlineData(BufferPlacement.Stack, false, false)]
    [InlineData(BufferPlacement.Balanced, false, false)]
    [InlineData(BufferPlacement.Balanced, true, true)]
    public void NeedsCallScope_WhenControlHasLeftAndTheRegionKeepsTheStack_ShouldAskForACopyOnlyWhereTheRegionTakesFromOne(BufferPlacement placement, bool hasLargeBuffers, bool expected)
    {
        // Arrange: the large buffers of a region that keeps the rest on
        // the stack lie in the copies, and are another call's too.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], placement, hasLargeBuffers);
        var outer = sut.EnterCallScope(Both, region);

        // Act
        sut.SuspendCallScope(sut);
        var needs = (sut.NeedsCallScope(CallScopeFeatures.Arena, region), sut.NeedsCallScope(CallScopeFeatures.UnitDataTransfer, region));
        var inner = sut.EnterCallScope(Both, region);
        var depth = sut.StaticLayoutArena.Depth;
        sut.LeaveCallScope(inner);
        sut.ResumeCallScope();
        sut.LeaveCallScope(outer);

        // Assert: data transfer followed for it wherever the buffers are.
        needs.ShouldBe((expected, true));
        depth.ShouldBe(expected ? 1 : 0);
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.IsInCallScope.ShouldBeFalse();
    }

    [Fact]
    public void NeedsCallScope_OfALibraryMadeWhileTheScopeIsSuspended_ShouldAskForAScopeOfItsOwn()
    {
        // Arrange: a host's method, called through a procedure argument,
        // makes a library of a project the context has not seen, and one
        // that gives a project on the stack its first large buffer.
        using var sut = CreateContext();
        var first = sut.StaticLayoutArena.Register(TestProject.Get("First"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var grown = sut.StaticLayoutArena.Register(TestProject.Get("Grown"), typeof(TestProject), 100, 100, [], BufferPlacement.Balanced, hasLargeBuffers: false);
        var outer = sut.EnterCallScope(Both, first);
        sut.SuspendCallScope(sut);

        // Act
        var made = sut.StaticLayoutArena.Register(TestProject.Get("Made"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.StaticLayoutArena.Register(TestProject.Get("Grown"), typeof(TestProject), 100, 100, [], BufferPlacement.Balanced, hasLargeBuffers: true);
        var suspended = (sut.NeedsCallScope(CallScopeFeatures.Arena, made), sut.NeedsCallScope(CallScopeFeatures.Arena, grown));
        sut.ResumeCallScope();
        var resumed = (sut.NeedsCallScope(CallScopeFeatures.Arena, made), sut.NeedsCallScope(CallScopeFeatures.Arena, grown));
        sut.LeaveCallScope(outer);

        // Assert
        suspended.ShouldBe((true, true));
        resumed.ShouldBe((false, false));
    }

    [Fact]
    public void NeedsCallScope_AfterACallOutWithNoScopeAroundItEndedByAThrow_ShouldKeepAskingForAScopeAndEachCallShouldHaveItsOwn()
    {
        // Arrange: a procedure that needs no feature is called from
        // outside and calls out, and the throw passes no call scope that
        // would set the count back.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.SuspendCallScope(sut);

        // Act: two calls from outside afterwards.
        var needs = sut.NeedsCallScope(Both, region);
        var one = sut.EnterCallScope(Both, region);
        var inside = (region.CurrentSource, sut.IO.IsInCallScope, sut.NeedsCallScope(Both, region));
        sut.LeaveCallScope(one);
        var needsAgain = sut.NeedsCallScope(Both, region);
        var other = sut.EnterCallScope(Both, region);
        sut.LeaveCallScope(other);

        // Assert: the safe way round, a scope more than is needed and
        // never one fewer.
        needs.ShouldBeTrue();
        one.Features.ShouldBe(Both);
        inside.ShouldBe((BufferSource.Arena, true, false));
        needsAgain.ShouldBeTrue();
        other.Features.ShouldBe(Both);
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.IsInCallScope.ShouldBeFalse();
    }

    [Fact]
    public void ResumeCallScope_OfAFunction_ShouldGiveItsValueBack()
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var outer = sut.EnterCallScope(Both, region);
        byte text = 65;

        // Act
        sut.SuspendCallScope(sut);
        var number = sut.ResumeCallScope(2.5);
        sut.SuspendCallScope(sut);
        var read = *sut.ResumeCallScope(&text);

        // Assert
        number.ShouldBe(2.5);
        read.ShouldBe((byte)65);
        sut.NeedsCallScope(Both, region).ShouldBeFalse();
        sut.LeaveCallScope(outer);
    }

    private static FortranContext CreateContext() =>
        new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
}
