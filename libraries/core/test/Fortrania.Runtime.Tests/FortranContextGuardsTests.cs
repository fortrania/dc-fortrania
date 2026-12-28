using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The guards of a call from outside translated code: which a procedure
/// is said to lack, that only those are put up and the same taken down,
/// that none is left up where one cannot be put up, and that a procedure
/// entered after control left translated code is given its own.
/// </summary>
public unsafe class FortranContextGuardsTests
{
    private const CallGuards Both = CallGuards.Arena | CallGuards.StatementScope;

    [Fact]
    public void EnterGuards_WhenNoneIsUp_ShouldPutUpBothAndLeaveGuardsShouldTakeThemDown()
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.NeedsGuards(Both, region).ShouldBeTrue();

        // Act
        var opened = sut.EnterGuards(Both, region);
        var isUp = (region.CurrentSource, sut.IO.IsInStatementScope, sut.StaticLayoutArena.Depth, sut.NeedsGuards(Both, region));
        sut.LeaveGuards(opened);

        // Assert
        opened.Opened.ShouldBe(Both);
        isUp.ShouldBe((BufferSource.Arena, true, 1, false));
        region.CurrentSource.ShouldBe(BufferSource.None);
        sut.IO.IsInStatementScope.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Fact]
    public void EnterGuards_WhenOneIsUpAlready_ShouldPutUpTheOtherAloneAndLeaveTheFirstUp()
    {
        // Arrange: a statement scope a call further out opened.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.IO.BeginStatementScope();

        // Act
        var needs = sut.NeedsGuards(Both, region);
        var opened = sut.EnterGuards(Both, region);
        var again = sut.EnterGuards(Both, region);
        sut.LeaveGuards(again);
        sut.LeaveGuards(opened);

        // Assert: the call inside finds both up and puts up nothing.
        needs.ShouldBeTrue();
        opened.Opened.ShouldBe(CallGuards.Arena);
        again.Opened.ShouldBe(CallGuards.None);
        sut.IO.IsInStatementScope.ShouldBeTrue();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.EndStatementScope();
    }

    [Theory]
    [InlineData(BufferPlacement.Stack)]
    [InlineData(BufferPlacement.Balanced)]
    public void EnterGuards_WhenTheRegionKeepsTheStack_ShouldOpenNoCopyOfTheArena(BufferPlacement placement)
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], placement, hasLargeBuffers: false);

        // Act
        var needsArena = sut.NeedsGuards(CallGuards.Arena, region);
        var opened = sut.EnterGuards(Both, region);
        var depth = sut.StaticLayoutArena.Depth;
        sut.LeaveGuards(opened);

        // Assert
        needsArena.ShouldBeFalse();
        opened.Opened.ShouldBe(CallGuards.StatementScope);
        depth.ShouldBe(0);
        sut.IO.IsInStatementScope.ShouldBeFalse();
    }

    [Fact]
    public void EnterGuards_OfAProcedureThatNeedsNoCopyOfTheArena_ShouldPutUpTheStatementScopeAlone()
    {
        // Arrange: a region placed in the arena, of which the procedure
        // asks nothing.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);

        // Act
        var nothing = sut.EnterGuards(CallGuards.None, region);
        var needs = sut.NeedsGuards(CallGuards.StatementScope, region);
        var opened = sut.EnterGuards(CallGuards.StatementScope, region);
        var inside = (sut.NeedsGuards(CallGuards.StatementScope, region), sut.EnterGuards(CallGuards.StatementScope, region).Opened);
        sut.LeaveGuards(opened);

        // Assert
        nothing.Opened.ShouldBe(CallGuards.None);
        needs.ShouldBeTrue();
        opened.Opened.ShouldBe(CallGuards.StatementScope);
        inside.ShouldBe((false, CallGuards.None));
        sut.IO.IsInStatementScope.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Fact]
    public void EnterGuards_WhenTheStatementScopeCannotBePutUp_ShouldLeaveNoCopyOfTheArenaOpen()
    {
        // Arrange: the input and output's context is gone, so the second
        // guard refuses after the first was put up.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.IO.Dispose();

        // Act & Assert
        Should.Throw<ObjectDisposedException>(() => sut.EnterGuards(Both, region));
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        region.CurrentSource.ShouldBe(BufferSource.None);
    }

    [Fact]
    public void EnterGuards_WhenControlHasLeftSinceTheGuardsWentUp_ShouldPutUpGuardsOfTheCallsOwn()
    {
        // Arrange: a call with both guards up, which calls out through a
        // procedure argument.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var outer = sut.EnterGuards(Both, region);
        var first = region.Start;
        var before = sut.NeedsGuards(Both, region);
        var target = new object();

        // Act: the call that comes back in.
        var given = sut.BeginCallOut(target);
        var needs = sut.NeedsGuards(Both, region);
        var inner = sut.EnterGuards(Both, region);
        var inside = (sut.StaticLayoutArena.Depth, region.Start != first, sut.NeedsGuards(Both, region));
        sut.LeaveGuards(inner);
        var stillOut = sut.NeedsGuards(Both, region);
        sut.EndCallOut();
        var back = (sut.NeedsGuards(Both, region), region.Start == first);
        sut.LeaveGuards(outer);

        // Assert: a copy and a scope of its own while it runs, and the
        // outer call's again once control is back.
        given.ShouldBeSameAs(target);
        before.ShouldBeFalse();
        needs.ShouldBeTrue();
        inner.Opened.ShouldBe(Both);
        inside.ShouldBe((2, true, false));
        stillOut.ShouldBeTrue();
        back.ShouldBe((false, true));
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.IsInStatementScope.ShouldBeFalse();
    }

    [Fact]
    public void LeaveGuards_WhenACallOutEndedByAThrow_ShouldSetTheCountBackToWhatItWasAsTheGuardsWentUp()
    {
        // Arrange: a call out, a call back in with guards of its own, and
        // a call out of that one which never comes back to be counted off.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var outer = sut.EnterGuards(Both, region);
        sut.BeginCallOut(sut);
        var inner = sut.EnterGuards(Both, region);
        sut.BeginCallOut(sut);

        // Act: the throw passes the inner guards, and a host's method
        // catches it and returns.
        sut.LeaveGuards(inner);
        var afterTheThrow = sut.NeedsGuards(Both, region);
        sut.EndCallOut();
        var back = sut.NeedsGuards(Both, region);
        sut.LeaveGuards(outer);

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
    public void NeedsGuards_WhenControlHasLeftAndTheRegionKeepsTheStack_ShouldAskForACopyOnlyWhereTheRegionTakesFromOne(BufferPlacement placement, bool hasLargeBuffers, bool expected)
    {
        // Arrange: the large buffers of a region that keeps the rest on
        // the stack lie in the copies, and are another call's too.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], placement, hasLargeBuffers);
        var outer = sut.EnterGuards(Both, region);

        // Act
        sut.BeginCallOut(sut);
        var needs = (sut.NeedsGuards(CallGuards.Arena, region), sut.NeedsGuards(CallGuards.StatementScope, region));
        var inner = sut.EnterGuards(Both, region);
        var depth = sut.StaticLayoutArena.Depth;
        sut.LeaveGuards(inner);
        sut.EndCallOut();
        sut.LeaveGuards(outer);

        // Assert: a statement scope of its own wherever the buffers are.
        needs.ShouldBe((expected, true));
        depth.ShouldBe(expected ? 1 : 0);
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.IsInStatementScope.ShouldBeFalse();
    }

    [Fact]
    public void EndCallOut_OfAFunction_ShouldGiveItsValueBack()
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        var outer = sut.EnterGuards(Both, region);
        byte text = 65;

        // Act
        sut.BeginCallOut(sut);
        var number = sut.EndCallOut(2.5);
        sut.BeginCallOut(sut);
        var read = *sut.EndCallOut(&text);

        // Assert
        number.ShouldBe(2.5);
        read.ShouldBe((byte)65);
        sut.NeedsGuards(Both, region).ShouldBeFalse();
        sut.LeaveGuards(outer);
    }

    private static FortranContext CreateContext() =>
        new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
}
