using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// What a host catches to catch everything a running program may hand
/// it.
/// </summary>
public class FortranRuntimeExceptionTests
{
    [Fact]
    public void Catch_WhenAStatementFailsOrAProgramStops_ShouldTakeEachAsOneKind()
    {
        // Arrange
        Exception[] thrown = [new FortranIOException(17, "The file exists."), new FortranStopException(3)];

        // Act & Assert
        thrown.ShouldAllBe(exception => exception is FortranRuntimeException);
    }
}
