using Shouldly;
using static Fortrania.Runtime.Tests.FileRequests;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// What a file name stands for to a context, as a <see cref="FortranIO"/>
/// gives it: asked whether the file is there, opened, disposed and
/// deleted through, and counted only while it has the file.
/// </summary>
public class FortranIOConnectionTests
{
    [Fact]
    public void TryResolve_WhenNoProviderTakesTheFile_ShouldGiveNothing()
    {
        // Arrange: no default provider, and no rule.
        using var sut = new FortranIO(new FortranIOOptions(), FortranHeap.Native, [new MemoryFileProvider(FortranHeap.Native)]);
        using var io = new FortranIOContext(sut);

        // Act
        var isTaken = sut.TryResolve(Request(io, "table.bin"), out var connection);

        // Assert
        (isTaken, connection).ShouldBe((false, null));
    }

    [Fact]
    public void Open_WhenAConnectionIsOpenedAndDisposed_ShouldCountTheUnitOnlyWhileItHasTheFileAndDisposeTheFile()
    {
        // Arrange: a FortranIO that counts the units on each file.
        var files = new MemoryFileProvider(FortranHeap.Native);
        MakeFile(files, "table.bin", [1, 2, 3]);
        using var sut = new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider), IsSynchronized = true }, FortranHeap.Native, [files]);
        using var io = new FortranIOContext(sut);
        sut.TryResolve(Request(io, "table.bin"), out var connection).ShouldBeTrue();

        // Act
        var beforeOpen = (connection!.Exists(), CountUnits(sut));
        var file = connection.Open();
        var whileOpen = (file.Length, CountUnits(sut));
        connection.Dispose();
        connection.Dispose();

        // Assert: asking whether it is there counts nobody; disposing
        // twice takes one unit off and no more; and one that is disposed
        // opens nothing.
        beforeOpen.ShouldBe((true, 0));
        whileOpen.ShouldBe((3, 1));
        CountUnits(sut).ShouldBe(0);
        Should.Throw<ObjectDisposedException>(() => connection.Open());
    }

    [Fact]
    public void IsEquivalentTo_WhenTwoConnectionsAreOfOneFileOrOfTwo_ShouldSayWhich()
    {
        // Arrange
        var files = new MemoryFileProvider(FortranHeap.Native);
        MakeFile(files, "first.bin", [1]);
        MakeFile(files, "second.bin", [1]);
        using var sut = new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, FortranHeap.Native, [files]);
        using var io = new FortranIOContext(sut);

        // Act
        sut.TryResolve(Request(io, "first.bin"), out var first).ShouldBeTrue();
        sut.TryResolve(Request(io, "first.bin"), out var same).ShouldBeTrue();
        sut.TryResolve(Request(io, "second.bin"), out var second).ShouldBeTrue();
        sut.TryResolve(Request(io, string.Empty) with { Status = FortranFileStatus.Scratch }, out var scratch).ShouldBeTrue();

        // Assert: each statement is given a connection of its own; two
        // of one file are equivalent and are two; a scratch file's is
        // like no other, itself among them.
        same.ShouldNotBeSameAs(first);
        (first!.IsEquivalentTo(same!), first.IsEquivalentTo(second!), scratch!.IsEquivalentTo(scratch)).ShouldBe((true, false, false));
        second!.Identity.Name.ShouldBe("second.bin");
    }

    [Fact]
    public void Delete_WhenTheFileIsDeletedThroughItsConnection_ShouldLetGoOfItAndTakeItAway()
    {
        // Arrange
        var files = new MemoryFileProvider(FortranHeap.Native);
        MakeFile(files, "table.bin", [1, 2, 3]);
        using var sut = new FortranIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider), IsSynchronized = true }, FortranHeap.Native, [files]);
        using var io = new FortranIOContext(sut);
        sut.TryResolve(Request(io, "table.bin"), out var connection).ShouldBeTrue();
        connection!.Open();

        // Act
        connection.Delete(Caller);

        // Assert
        (files.Count, CountUnits(sut)).ShouldBe((0, 0));
    }

    [Fact]
    public void Open_WhenAStatementAsksOfItsFileAndOpensItHeldInMemory_ShouldAskTheProviderWhatTheFileIsOnce()
    {
        // Arrange: a file held in memory for every unit, which is counted
        // and held by what the provider knows it by.
        var files = new MemoryFileProvider(FortranHeap.Native);
        MakeFile(files, "table.bin", [1, 2, 3]);
        var provider = new CountingProvider(files);
        var options = new FortranIOOptions { DefaultProvider = nameof(CountingProvider), MemoryMode = FortranFileMemoryMode.Snapshot, IsSynchronized = true };
        using var sut = new FortranIO(options, FortranHeap.Native, [provider]);
        using var io = new FortranIOContext(sut);
        sut.TryResolve(Request(io, "table.bin"), out var connection).ShouldBeTrue();
        sut.TryResolve(Request(io, "table.bin"), out var again).ShouldBeTrue();

        // Act
        using (connection)
        {
            var isThere = connection!.Exists();
            var isSame = connection.IsEquivalentTo(again!);
            var length = connection.Open().Length;

            // Assert: once for each statement, however much each asks.
            (isThere, isSame, length).ShouldBe((true, true, 3));
            provider.Identified.ShouldBe(2);
        }

        again!.Dispose();
    }

    private static FortranFileRequest Request(FortranIOContext io, string name) =>
        new() { IO = io, ProgramUnit = Caller, Name = name, Status = FortranFileStatus.Old };

    private static int CountUnits(FortranIO io) => io.FileEntries.Sum(entry => entry.UnitCount);

    // A provider that counts how many times it is asked what a file is.
    private sealed class CountingProvider(IFortranFileProvider inner) : DelegatingFortranFileProvider(inner)
    {
        public int Identified { get; private set; }

        public override FortranFileIdentity Identify(in FortranFileRequest request)
        {
            Identified++;
            return base.Identify(in request);
        }
    }
}
