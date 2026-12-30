using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The blocks a file with a buffer holds in front of it: what is read and
/// written is what the file alone would give and take, and it reaches the
/// file in fewer calls.
/// </summary>
public class BlockBufferedFileTests
{
    private const int Block = 1024;

    [Fact]
    public void Write_WhenARecordIsWrittenAgainAndAgain_ShouldReachTheFileOnceAtTheFlush()
    {
        // Arrange
        var file = new CountingFile();
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var record = new byte[Block];

        // Act
        for (var time = 1; time <= 50; time++)
        {
            record.AsSpan().Fill((byte)time);
            sut.Write(3 * Block, record);
        }

        var before = file.Writes.Count;
        sut.Flush();

        // Assert
        before.ShouldBe(0);
        file.Writes.ShouldBe([(3L * Block, Block)]);
        file.ToArray().AsSpan(3 * Block).ToArray().ShouldAllBe(value => value == 50);
    }

    [Fact]
    public void Read_WhenWhatWasWrittenHasNotReachedTheFile_ShouldGiveWhatWasWritten()
    {
        // Arrange
        var file = new CountingFile();
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var read = new byte[10];

        // Act
        sut.Write(100, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
        var count = sut.Read(100, read);

        // Assert
        count.ShouldBe(10);
        read.ShouldBe([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
        file.Reads.ShouldBe(0);
        file.Writes.ShouldBeEmpty();
    }

    [Fact]
    public void Write_WhenASmallPartOfABlockIsWritten_ShouldNotReadTheBlockFirst()
    {
        // Arrange
        var file = new CountingFile();
        file.Write(0, new byte[8 * Block]);
        file.Writes.Clear();
        using var sut = new BlockBufferedFile(file, 16 * Block);

        // Act
        sut.Write((5 * Block) + 20, [7, 7, 7]);
        sut.Flush();

        // Assert
        file.Reads.ShouldBe(0);
        file.Writes.ShouldBe([((5L * Block) + 20, 3)]);
    }

    [Fact]
    public void Read_WhenABlockHoldsOnlyWhatWasWrittenToIt_ShouldGiveTheFilesOwnAroundIt()
    {
        // Arrange
        var file = new CountingFile();
        var there = Enumerable.Range(0, 2 * Block).Select(index => (byte)(index % 251)).ToArray();
        file.Write(0, there);
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var read = new byte[Block];

        // Act
        sut.Write(Block + 100, [200, 201, 202]);
        var count = sut.Read(Block, read);

        // Assert
        var expected = there.AsSpan(Block, Block).ToArray();
        new byte[] { 200, 201, 202 }.CopyTo(expected, 100);
        count.ShouldBe(Block);
        read.ShouldBe(expected);
    }

    [Fact]
    public void Write_WhenBlocksThatLieTogetherAreWritten_ShouldReachTheFileInOneCall()
    {
        // Arrange
        var file = new CountingFile();
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var record = new byte[Block];

        // Act
        for (var block = 0; block < 6; block++)
        {
            sut.Write(block * Block, record);
        }

        sut.Flush();

        // Assert
        file.Writes.ShouldBe([(0L, 6 * Block)]);
    }

    [Fact]
    public void Read_WhenRecordsAreReadOneAfterAnother_ShouldBringSeveralInOneCall()
    {
        // Arrange
        var file = new CountingFile();
        file.Write(0, new byte[16 * Block]);
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var read = new byte[Block];

        // Act
        for (var block = 0; block < 9; block++)
        {
            sut.Read(block * Block, read).ShouldBe(Block);
        }

        // Assert: the first by itself, and then four at a time.
        file.Reads.ShouldBe(3);
    }

    [Fact]
    public void Read_WhenTheFileEndsInsideWhatIsAsked_ShouldGiveWhatThereIs()
    {
        // Arrange
        var file = new CountingFile();
        file.Write(0, new byte[Block + 10]);
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var read = new byte[Block];

        // Act
        var count = sut.Read(Block - 5, read);

        // Assert
        count.ShouldBe(15);
    }

    [Fact]
    public void Truncate_WhenTheFileIsCutShort_ShouldLetGoWhatIsHeldPastTheNewEnd()
    {
        // Arrange
        var file = new CountingFile();
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var record = new byte[Block];
        record.AsSpan().Fill(9);
        var read = new byte[Block];

        // Act
        sut.Write(0, record);
        sut.Write(Block, record);
        sut.Truncate(Block + 100);
        var length = sut.Length;
        var count = sut.Read(Block, read);
        sut.Flush();

        // Assert
        length.ShouldBe(Block + 100);
        count.ShouldBe(100);
        file.Length.ShouldBe(Block + 100);
        file.ToArray().ShouldAllBe(value => value == 9);
    }

    [Fact]
    public void Truncate_WhenItSaysWhereTheFileEndsAlready_ShouldAskNothingOfTheFile()
    {
        // Arrange: a unit written in sequence says so after every record.
        var file = new CountingFile();
        using var sut = new BlockBufferedFile(file, 16 * Block);

        // Act
        for (var line = 0; line < 20; line++)
        {
            sut.Write(line * 41, new byte[41]);
            sut.Truncate((line + 1) * 41);
        }

        // Assert
        file.Writes.ShouldBeEmpty();
        sut.Length.ShouldBe(20 * 41);
    }

    [Fact]
    public void Write_WhenMoreIsWrittenAtOnceThanAFewBlocks_ShouldGoToTheFileOverWhatWasHeld()
    {
        // Arrange
        var file = new CountingFile();
        using var sut = new BlockBufferedFile(file, 16 * Block);
        var large = new byte[6 * Block];
        large.AsSpan().Fill(5);
        var read = new byte[4];

        // Act
        sut.Write(Block + 3, [1, 1, 1, 1]);
        sut.Write(0, large);
        var count = sut.Read(Block + 3, read);

        // Assert
        count.ShouldBe(4);
        read.ShouldBe([5, 5, 5, 5]);
        file.ToArray().ShouldAllBe(value => value == 5);
    }

    [Fact]
    public void Dispose_WhenBlocksHoldWhatTheFileHasNot_ShouldWriteThemAndDisposeTheFile()
    {
        // Arrange
        var file = new CountingFile();
        var sut = new BlockBufferedFile(file, 16 * Block);
        sut.Write(10, [1, 2, 3]);

        // Act
        sut.Dispose();

        // Assert
        file.ToArray().AsSpan(10).ToArray().ShouldBe([1, 2, 3]);
        file.IsDisposed.ShouldBeTrue();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 4 * Block)]
    [InlineData(3, 16 * Block)]
    [InlineData(4, 128 * Block)]
    [InlineData(5, 8 * Block)]
    public void ReadAndWrite_WhenDoneInAnyOrderAndPlace_ShouldBeAsTheFileAloneWouldHaveIt(int seed, int bufferSize)
    {
        // Arrange: the same reads, writes and cuts made of a file with
        // blocks in front of it and of one without.
        var random = new Random(seed);
        var file = new CountingFile();
        using var alone = new CountingFile();
        using var sut = new BlockBufferedFile(file, bufferSize);
        const int Reach = 200 * Block;
        var next = 0;

        for (var step = 0; step < 20_000; step++)
        {
            // Mostly near a few places, as a program is, and now and then anywhere.
            var place = random.Next(10) == 0 ? random.Next(Reach) : (random.Next(12) * 7 * Block) + random.Next(3 * Block);
            var length = random.Next(20) == 0 ? random.Next(1, 9 * Block) : random.Next(1, 2 * Block);

            // Often on from where the last read ended, a record at a time, as a
            // file read in sequence is.
            var isInSequence = random.Next(3) == 0;
            if (isInSequence)
            {
                (place, length) = (next, Block);
            }

            switch (random.Next(100))
            {
                case < 45:
                    var bytes = new byte[length];
                    random.NextBytes(bytes);

                    // Act
                    sut.Write(place, bytes);
                    alone.Write(place, bytes);
                    break;
                case < 96:
                    var read = new byte[length];
                    var expected = new byte[length];

                    // Act
                    var count = sut.Read(place, read);

                    // Assert
                    count.ShouldBe(alone.Read(place, expected));
                    read.AsSpan(0, count).SequenceEqual(expected.AsSpan(0, count)).ShouldBeTrue();
                    next = place + count;
                    break;
                case < 98:
                    sut.Truncate(place);
                    alone.Truncate(place);
                    break;
                default:
                    sut.Flush();
                    break;
            }

            sut.Length.ShouldBe(alone.Length);
        }

        // Act
        sut.Flush();

        // Assert
        file.ToArray().SequenceEqual(alone.ToArray()).ShouldBeTrue();
    }

    [Theory]
    [InlineData(1, 8)]
    [InlineData(2, 12)]
    [InlineData(3, 16)]
    [InlineData(4, 32)]
    public void ReadAndWrite_WhenRecordsAreReadInSequenceAmongOnesWritten_ShouldBeAsTheFileAloneWouldHaveIt(int seed, int blocks)
    {
        // Arrange: whole records written here and there among more of
        // them than are held, and runs of records read one after another,
        // which bring the next ones with them.
        var random = new Random(seed);
        var file = new CountingFile();
        using var alone = new CountingFile();
        using var sut = new BlockBufferedFile(file, blocks * Block);
        const int Records = 48;
        var record = new byte[Block];
        var read = new byte[Block];
        var expected = new byte[Block];

        for (var step = 0; step < 20_000; step++)
        {
            if (random.Next(3) == 0)
            {
                random.NextBytes(record);
                var written = random.Next(Records);

                // Act
                sut.Write(written * Block, record);
                alone.Write(written * Block, record);
                continue;
            }

            var first = random.Next(Records);
            for (var at = first; at < Math.Min(Records, first + random.Next(1, 8)); at++)
            {
                // Act
                var count = sut.Read(at * Block, read);

                // Assert
                count.ShouldBe(alone.Read(at * Block, expected));
                read.AsSpan(0, count).SequenceEqual(expected.AsSpan(0, count)).ShouldBeTrue();
            }
        }
    }
}
