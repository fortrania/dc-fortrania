using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Names given their first value where they are declared: of each type,
/// with a kind, worked out from a constant, an array written out, an array
/// given one value for every element, text shorter than its length; and
/// kept from one call to the next, as the language has every such name.
/// The expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorFirstValueTests : IDisposable
{
    private const string Source =
        """
        subroutine counted ( p )
           integer p
           integer :: calls = 0
           integer, save :: twice = 10
           calls = calls + 1
           twice = twice + 2
           write ( p, '(a,2i4)' ) 'calls', calls, twice
        end subroutine counted

        subroutine firsts ( log )
           character*(*) log
           integer, parameter :: dp = kind ( 1.0d0 ), n = 3
           real ( kind = 8 ) :: pi = 3.141592653589793D+00
           real ( dp ) :: half = 0.5_dp, minus = -1.25_dp
           integer :: m = n * 2
           logical :: done = .false.
           character ( len = 4 ) :: tag = 'ab'
           real ( kind = 8 ), dimension ( n ) :: v = (/ 1.0D+00, 2.0D+00, 3.0D+00 /)
           integer :: z(2,3) = 7, w(0:2) = -1
           integer p
           p = 28
           open ( p, file=log, status='new' )
           write ( p, '(a,3f10.6)' ) 'reals', pi, half, minus
           write ( p, '(a,i4,l3,3a)' ) 'other', m, done, ' [', tag, ']'
           write ( p, '(a,3f5.1)' ) 'array', v
           write ( p, '(a,6i3,3i3)' ) 'fill ', z, w
           call counted ( p )
           call counted ( p )
           call counted ( p )
           close ( p )
        end subroutine firsts

        """;

    private static readonly string[] Expected =
    [
        "reals  3.141593  0.500000 -1.250000",
        "other   6  F [ab  ]",
        "array  1.0  2.0  3.0",
        "fill   7  7  7  7  7  7 -1 -1 -1",
        "calls   1  12",
        "calls   2  14",
        "calls   3  16",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenNamesAreGivenTheirFirstValueWhereTheyAreDeclared_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("first.f90", Source, "FIRSTS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAnAllocatableIsGivenAValueWhereItIsDeclared_ShouldSayTheLanguageDoesNotAllowIt()
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\ninteger, allocatable :: a(:) = 0\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(
            "A is allocatable and is given a value where it is declared, which the language does not allow.", StringComparison.Ordinal));
    }
}
