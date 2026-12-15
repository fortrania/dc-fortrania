using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Procedures inside another that give text, of a length written, worked
/// out from a constant of their own, of one character, and named by
/// RESULT, one calling another; and procedures inside a main program that
/// has no name. The expected lines are what the reference compiler's
/// program wrote.
/// </summary>
public sealed class TranslatorInternalProcedureTextTests : IDisposable
{
    private const string Source =
        """
        subroutine inners ( log )
           character*(*) log
           integer p
           character*12 t
           p = 24
           open ( p, file=log, status='new' )
           t = greet ( 'abc' )
           write ( p, '(3a)' ) '[', t, ']'
           write ( p, '(3a)' ) '[', twice ( 'xy' ), ']'
           write ( p, '(3a)' ) '[', upper ( 'q' ) // short ( ), ']'
           close ( p )
        contains
           character*8 function greet ( name )
              character*(*) name
              greet = 'hi ' // name
           end function greet
        
           function twice ( s ) result ( r )
              integer, parameter :: n = 6
              character*(*) s
              character(len=n) :: r
              r = s // s
           end function twice
        
           character function upper ( c )
              character c
              upper = char ( ichar ( c ) - 32 )
           end function upper
        
           function short ( ) result ( r )
              character*3 r
              r = greet ( 'z' )
           end function short
        end subroutine inners
        
        integer k
        call inners ( 'o.txt' )
        k = 3
        call show ( k )
        print '(a,i4)', 'square', square ( k )
        contains
           subroutine show ( n )
              integer n
              print '(a,i3)', 'show', n
           end subroutine show
           integer function square ( n )
              integer n
              square = n * n
           end function square
        end
        """;

    private static readonly string[] Expected =
    [
        "[hi abc      ]",
        "[xyxy  ]",
        "[Qhi ]",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFunctionsInsideAnotherGiveText_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("inners.f90", Source, "INNERS");
        var main = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "MAIN.g.cs"));

        // Assert
        lines.ShouldBe(Expected);

        // The main program that has no name holds its procedures under the
        // name it is written under.
        main.ShouldContain("MAIN_inner_SHOW(");
        main.ShouldContain("MAIN_inner_SQUARE(");
    }

    [Theory]
    [InlineData("subroutine s|contains|character*(*) function f ( )|f = 'a'|end function f|end subroutine s", "F, a function inside S, gives text of the length its caller declares, *(*), which the language does not allow a function inside another.")]
    [InlineData("subroutine s|contains|function f ( n )|integer n|character(len=n) :: f|f = 'a'|end function f|end subroutine s", "F, a function inside S, gives text whose length is worked out as the program runs, which is not handled yet.")]
    public void Translate_WhenAFunctionInsideAnotherGivesTextOfALengthNotKnown_ShouldSayWhy(string source, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
