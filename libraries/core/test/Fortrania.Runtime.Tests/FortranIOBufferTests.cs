using System.Runtime.CompilerServices;
using System.Text;
using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The buffer a <see cref="FortranIO"/> has for a file of the disk's:
/// one for the file, which every unit on it reads and writes through, of
/// whichever context, and which is written to the file when a unit is
/// closed, at a flush and when the <see cref="FortranIO"/> is disposed.
/// </summary>
public sealed unsafe class FortranIOBufferTests : IDisposable
{
    private const int RecordLength = 64;

    private readonly string _path = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N") + ".bin");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Read_WhenAnotherUnitWroteTheRecord_ShouldGiveItBeforeItReachesTheFile()
    {
        // Arrange
        using var io = CreateIO();
        using var sut = new FortranIOContext(io);
        Open(sut, 11);
        Open(sut, 12);

        // Act
        Write(sut, 11, record: 3, value: 42);
        var read = Read(sut, 12, record: 3);
        var reached = new FileInfo(_path).Length;

        // Assert
        read.ShouldBe(42);
        reached.ShouldBe(0);
    }

    [Fact]
    public void Read_WhenAnotherContextWroteTheRecord_ShouldGiveItBeforeItReachesTheFile()
    {
        // Arrange
        using var io = CreateIO();
        using var writer = new FortranIOContext(io);
        using var sut = new FortranIOContext(io);
        Open(writer, 11);
        Open(sut, 11);

        // Act
        Write(writer, 11, record: 2, value: 7);
        var read = Read(sut, 11, record: 2);
        var reached = new FileInfo(_path).Length;

        // Assert
        read.ShouldBe(7);
        reached.ShouldBe(0);
    }

    [Fact]
    public void Close_WhenAnotherUnitStillHasTheFile_ShouldWriteWhatIsHeldOfIt()
    {
        // Arrange
        using var io = CreateIO();
        using var sut = new FortranIOContext(io);
        Open(sut, 11);
        Open(sut, 12);
        Write(sut, 11, record: 1, value: 5);

        // Act
        sut.Close(Caller, 11).ShouldBe(0);
        var reached = new FileInfo(_path).Length;
        Write(sut, 12, record: 2, value: 6);

        // Assert: and the unit left reads and writes on.
        reached.ShouldBe(RecordLength);
        Read(sut, 12, record: 1).ShouldBe(5);
        Read(sut, 12, record: 2).ShouldBe(6);
    }

    [Fact]
    public void Flush_WhenAFileHasWhatHasNotReachedIt_ShouldWriteIt()
    {
        // Arrange
        using var sut = CreateIO();
        using var context = new FortranIOContext(sut);
        Open(context, 11);
        Write(context, 11, record: 2, value: 9);

        // Act
        sut.Flush();

        // Assert
        new FileInfo(_path).Length.ShouldBe(2 * RecordLength);
    }

    [Fact]
    public void Dispose_WhenAContextWasNeverDisposed_ShouldWriteWhatItWrote()
    {
        // Arrange
        var sut = CreateIO();
        var context = new FortranIOContext(sut);
        Open(context, 11);
        Write(context, 11, record: 1, value: 11);

        // Act
        sut.Dispose();

        // Assert
        ReadFromDisk(record: 1).ShouldBe(11);
        GC.KeepAlive(context);
    }

    [Fact]
    public void Flush_WhenAContextWasDroppedAndCollected_ShouldWriteWhatItWroteAndLetItsFileGo()
    {
        // Arrange
        using var sut = CreateIO();
        WriteAndDrop(sut);
        GC.Collect();
        GC.WaitForPendingFinalizers();

        // Act
        sut.Flush();

        // Assert: written, and open to nobody, so that it is anyone's alone.
        ReadFromDisk(record: 1).ShouldBe(13);
        using var alone = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        alone.Length.ShouldBe(RecordLength);
    }

    [Fact]
    public void Open_WhenTheFileIsHeldAndIsToBeNew_ShouldFail()
    {
        // Arrange
        using var io = CreateIO();
        using var sut = new FortranIOContext(io);
        Open(sut, 11);

        // Act
        var status = sut.Open(Caller, 12, file: Encoding.UTF8.GetBytes(_path), status: "NEW"u8, access: "DIRECT"u8, recl: RecordLength);

        // Assert
        status.ShouldNotBe(0);
    }

    [Fact]
    public void Open_WhenTheFileIsHeldAndIsToBeReplaced_ShouldEmptyItForEveryUnit()
    {
        // Arrange
        using var io = CreateIO();
        using var sut = new FortranIOContext(io);
        Open(sut, 11);
        Write(sut, 11, record: 4, value: 1);

        // Act
        sut.Open(Caller, 12, file: Encoding.UTF8.GetBytes(_path), status: "REPLACE"u8, access: "DIRECT"u8, recl: RecordLength).ShouldBe(0);
        Write(sut, 12, record: 1, value: 2);
        sut.Flush();

        // Assert
        new FileInfo(_path).Length.ShouldBe(RecordLength);
        Read(sut, 11, record: 1).ShouldBe(2);
    }

    [Fact]
    public void Open_WhenAContextThatOnlyReadsHasTheFileAndAnotherWritesIt_ShouldLetTheReaderSeeWhatIsWritten()
    {
        // Arrange: a file that is there, a rule that lets the contexts of
        // one tag only read it, and one of them with the file first.
        File.WriteAllBytes(_path, new byte[RecordLength]);
        using var io = TestFortran.CreateIO(new FortranIOOptions
        {
            DefaultProvider = nameof(DiskFileProvider),
            BufferSize = 4096,
            Rules = [new FortranFileRule { Tags = ["reader"], Access = FortranFileAccess.Read }],
        });
        using var sut = new FortranIOContext(io) { Tag = "reader" };
        using var writer = new FortranIOContext(io);
        Open(sut, 11);
        Open(writer, 11);

        // Act
        Write(writer, 11, record: 1, value: 21);
        var read = Read(sut, 11, record: 1);
        long refused = 99;
        var writing = sut.BeginUnformattedWrite(Caller, 11, 1);
        writing.Write(&refused, 8, 8);
        var status = writing.End();

        // Assert
        read.ShouldBe(21);
        status.ShouldNotBe(0);
        Read(writer, 11, record: 1).ShouldBe(21);
    }

    [Fact]
    public void Write_WhenTwoContextsWriteOneFileOnTwoThreads_ShouldKeepEveryRecord()
    {
        // Arrange
        const int Records = 2000;
        using var io = CreateIO();

        // Act: one writes the odd records and one the even, each reading
        // back what it wrote as it goes.
        void Run(int first)
        {
            using var context = new FortranIOContext(io);
            Open(context, 11);
            for (var record = first; record <= Records; record += 2)
            {
                Write(context, 11, record, value: record * 3);
                Read(context, 11, record).ShouldBe(record * 3);
            }
        }

        Exception? failed = null;
        Thread Start(int first)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    Run(first);
                }
                catch (Exception exception)
                {
                    failed ??= exception;
                }
            });
            thread.Start();
            return thread;
        }

        var odd = Start(1);
        var even = Start(2);
        odd.Join();
        even.Join();
        failed.ShouldBeNull();
        io.Flush();

        // Assert
        for (var record = 1; record <= Records; record++)
        {
            ReadFromDisk(record).ShouldBe(record * 3);
        }
    }

    private static FortranIO CreateIO() =>
        TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), BufferSize = 4096 });

    private static void Write(FortranIOContext context, int unit, int record, long value)
    {
        var writer = context.BeginUnformattedWrite(Caller, unit, record);
        writer.Write(&value, 8, 8);
        writer.End().ShouldBe(0);
    }

    private static long Read(FortranIOContext context, int unit, int record)
    {
        long value = -1;
        var reader = context.BeginUnformattedRead(Caller, unit, record);
        reader.Read(&value, 8, 8);
        reader.End().ShouldBe(0);
        return value;
    }

    // A context that writes a record and is let go of with its unit open:
    // in a method of its own, so that nothing of it is left to be found.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void WriteAndDrop(FortranIO io)
    {
        var context = new FortranIOContext(io);
        Open(context, 11);
        Write(context, 11, record: 1, value: 13);
    }

    private void Open(FortranIOContext context, int unit) =>
        context.Open(Caller, unit, file: Encoding.UTF8.GetBytes(_path), access: "DIRECT"u8, recl: RecordLength).ShouldBe(0);

    private long ReadFromDisk(int record) =>
        BitConverter.ToInt64(File.ReadAllBytes(_path), (record - 1) * RecordLength);
}
