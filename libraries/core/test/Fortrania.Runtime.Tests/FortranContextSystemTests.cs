using System.Text;
using Shouldly;

namespace Fortrania.Runtime.Tests;

public unsafe class FortranContextSystemTests
{
    [Fact]
    public void GetArgument_WhenTheCommandLineIsSet_ShouldGiveEachPartAndBlanksPastTheLast()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions { CommandLine = ["tool", "first", "the second one"] }, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act & Assert
        context.ArgumentCount().ShouldBe(2);
        Argument(context, 0, 6).ShouldBe("tool  ");
        Argument(context, 1, 6).ShouldBe("first ");
        Argument(context, 2, 6).ShouldBe("the se");
        Argument(context, 3, 6).ShouldBe("      ");
        Argument(context, -1, 6).ShouldBe("      ");
    }

    [Fact]
    public void ArgumentCount_WhenNoCommandLineIsSet_ShouldBeZero()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act & Assert
        context.ArgumentCount().ShouldBe(0);
        Argument(context, 0, 4).ShouldBe("    ");
    }

    [Fact]
    public void GetEnvironment_WhenAVariableIsSetOrNot_ShouldGiveItsValueOrBlanks()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        Environment.SetEnvironmentVariable("FORTRANIA_RUNTIME_TEST", "värde");

        // Act & Assert
        Variable(context, "FORTRANIA_RUNTIME_TEST   ", 8).ShouldBe("värde  ");
        Variable(context, "FORTRANIA_RUNTIME_UNSET", 4).ShouldBe("    ");
        Variable(context, "   ", 4).ShouldBe("    ");
    }

    [Fact]
    public void CpuTime_WhenCalledTwice_ShouldNotGoBack()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        float single;
        double first;
        double second;

        // Act
        Fortran.CpuTime(context, &single);
        Fortran.CpuTime(context, &first);
        Fortran.CpuTime(context, &second);

        // Assert
        single.ShouldBeGreaterThan(0f);
        second.ShouldBeGreaterThanOrEqualTo(first);
    }

    [Fact]
    public void DateAndTime_WhenTheClockIsGiven_ShouldLayTheMomentOutAsTheReferenceCompilerDoes()
    {
        // Arrange
        var moment = new DateTimeOffset(2026, 11, 19, 13, 16, 31, 882, TimeSpan.FromHours(13));
        using var context = new FortranContext(new FortranContextOptions(), new FortranClock(new FixedClock(moment)), FortranHeap.Native, TestFortran.CreateIO());
        byte* date = stackalloc byte[8];
        byte* time = stackalloc byte[10];
        byte* zone = stackalloc byte[5];
        int* values = stackalloc int[8];

        // Act
        Fortran.DateAndTime(context, date, 8, time, 10, zone, 5, values);

        // Assert
        Encoding.ASCII.GetString(date, 8).ShouldBe("20261119");
        Encoding.ASCII.GetString(time, 10).ShouldBe("131631.882");
        Encoding.ASCII.GetString(zone, 5).ShouldBe("+1300");
        new ReadOnlySpan<int>(values, 8).ToArray().ShouldBe([2026, 11, 19, 780, 13, 16, 31, 882]);
    }

    [Fact]
    public void DateAndTime_WhenTheZoneIsBehindUniversalTimeAndFewerAnswersAreAskedFor_ShouldGiveThoseAsked()
    {
        // Arrange
        var moment = new DateTimeOffset(2001, 2, 3, 4, 5, 6, 7, new TimeSpan(-9, -30, 0));
        using var context = new FortranContext(new FortranContextOptions(), new FortranClock(new FixedClock(moment)), FortranHeap.Native, TestFortran.CreateIO());
        byte* date = stackalloc byte[8];
        byte* time = stackalloc byte[10];
        byte* zone = stackalloc byte[5];

        // Act
        Fortran.DateAndTime(context, date, 8);
        Fortran.DateAndTime(context, date, 8, time, 10);
        Fortran.DateAndTime(context, date, 8, time, 10, zone, 5);

        // Assert
        Encoding.ASCII.GetString(date, 8).ShouldBe("20010203");
        Encoding.ASCII.GetString(time, 10).ShouldBe("040506.007");
        Encoding.ASCII.GetString(zone, 5).ShouldBe("-0930");
    }

    [Fact]
    public void RunCommand_WhenCommandsAreNotAllowed_ShouldRunNothingAndSaySo()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act & Assert
        context.AllowsCommands.ShouldBeFalse();
        Run(context, "exit 3").ShouldBe(-1);
    }

    [Fact]
    public void RunCommand_WhenCommandsAreAllowed_ShouldRunTheCommandAndGiveItsStatus()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions { AllowsCommands = true }, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act & Assert
        Run(context, "exit 3   ").ShouldBe(3);
        Run(context, "exit 0").ShouldBe(0);
    }

    private static string Argument(FortranContext context, int position, int length)
    {
        byte* value = stackalloc byte[length];
        context.GetArgument(&position, value, length);
        return Encoding.UTF8.GetString(value, length);
    }

    private static string Variable(FortranContext context, string name, int length)
    {
        var bytes = Encoding.UTF8.GetBytes(name);
        byte* value = stackalloc byte[length];
        fixed (byte* first = bytes)
        {
            context.GetEnvironment(first, bytes.Length, value, length);
        }

        return Encoding.UTF8.GetString(value, length);
    }

    private static int Run(FortranContext context, string command)
    {
        var bytes = Encoding.UTF8.GetBytes(command);
        int status = 99;
        fixed (byte* first = bytes)
        {
            context.RunCommand(first, bytes.Length, &status);
        }

        return status;
    }

    [Fact]
    public void SystemClock_WhenTheCounterRunsAtAnOddFrequencyAndLong_ShouldCountWholeMillisecondsExactly()
    {
        // Arrange: a counter of 3,579,545 to the second, the timer of old
        // machines, that has run so long that its ticks times a thousand
        // would not fit 64 bits.
        var clock = new CountingClock(timestamp: (3_579_545L * 2_000_000_000_000L) + (3_579_545L / 2), frequency: 3_579_545L);
        using var context = new FortranContext(new FortranContextOptions(), new FortranClock(clock), FortranHeap.Native, TestFortran.CreateIO());
        int count;
        int rate;
        int most;

        // Act
        Fortran.SystemClock(context, &count, &rate, &most);

        // Assert: 2e12 seconds and a half, in whole milliseconds, past the
        // largest default integer as many times as it goes.
        count.ShouldBe((int)((2_000_000_000_000_000L + 499) % ((long)int.MaxValue + 1)));
        rate.ShouldBe(1000);
        most.ShouldBe(int.MaxValue);
    }

    [Fact]
    public void SystemClock_WhenItsVariablesAreOf64Bits_ShouldCountNanoseconds()
    {
        // Arrange: a counter of 3,579,545 to the second, two seconds and
        // a half on.
        var clock = new CountingClock(timestamp: (3_579_545L * 2) + (3_579_545L / 2), frequency: 3_579_545L);
        using var context = new FortranContext(new FortranContextOptions(), new FortranClock(clock), FortranHeap.Native, TestFortran.CreateIO());
        long count;
        long rate;
        long most;

        // Act
        Fortran.SystemClock(context, &count, &rate, &most);

        // Assert: in whole nanoseconds, a count of the counter short of
        // the half, the frequency being odd.
        count.ShouldBe((long)(((Int128)((3_579_545L * 2) + (3_579_545L / 2))) * 1_000_000_000 / 3_579_545L));
        rate.ShouldBe(1_000_000_000);
        most.ShouldBe(long.MaxValue);
    }

    [Fact]
    public void SystemClockAndCpuTime_WhenTheClockIsAHostsOwn_ShouldGiveWhatItGives()
    {
        // Arrange: a host's clock over a counter of its own, which says how
        // long the processor has worked as well.
        using var context = new FortranContext(new FortranContextOptions(), new HostClock(new CountingClock(1_234_567, 1_000_000)), FortranHeap.Native, TestFortran.CreateIO());
        int count;
        double seconds;

        // Act
        Fortran.SystemClock(context, &count);
        Fortran.CpuTime(context, &seconds);

        // Assert
        count.ShouldBe(1234);
        seconds.ShouldBe(2.5);
    }

    // A clock a host might give: over a provider of its own, with the
    // processor's time it keeps itself.
    private sealed class HostClock(TimeProvider time) : FortranClock(time)
    {
        public override TimeSpan GetCpuTime() => TimeSpan.FromSeconds(2.5);
    }

    private sealed class CountingClock(long timestamp, long frequency) : TimeProvider
    {
        public override long TimestampFrequency => frequency;

        public override long GetTimestamp() => timestamp;
    }

    private sealed class FixedClock(DateTimeOffset moment) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("fixed", moment.Offset, "fixed", "fixed");

        public override DateTimeOffset GetUtcNow() => moment.ToUniversalTime();
    }
}
