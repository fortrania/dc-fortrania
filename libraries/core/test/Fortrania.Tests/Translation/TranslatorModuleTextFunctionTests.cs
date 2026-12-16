using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Functions of a module that give text: of a length written, worked out
/// from a constant of the module, of one character, and named by RESULT;
/// one calling another of the module; two under one name, chosen by the
/// argument; and all of them shown on by a module that uses the first.
/// The expected lines are what the reference compiler's program wrote.
/// </summary>
/// <remarks>
/// Each function is called before the statements that write, since some
/// of them write to their result: input or output from within another,
/// which the language allows only from its standard of 2003, is not what
/// these tests are of.
/// </remarks>
public sealed class TranslatorModuleTextFunctionTests : IDisposable
{
    private const string Source =
        """
        module labels
           implicit none
           integer, parameter :: width = 6
           interface named
              module procedure named_i, named_r
           end interface
        contains
           character*8 function label ( n )
              integer n
              write ( label, '(a,i3)' ) 'item', n
           end function label
           function padded ( s ) result ( r )
              character*(*) s
              character(len=width) :: r
              r = s
           end function padded
           character function initial ( s )
              character*(*) s
              initial = s(1:1)
           end function initial
           function short ( ) result ( r )
              character*4 r
              r = label ( 7 )
           end function short
           character*5 function named_i ( i )
              integer i
              write ( named_i, '(i5)' ) i
           end function named_i
           character*5 function named_r ( x )
              real x
              write ( named_r, '(f5.1)' ) x
           end function named_r
        end module labels

        module relay
           use labels
        end module relay

        subroutine texts ( log )
           use relay
           character*(*) log
           character*8 c
           character*6 p
           character*5 joined, i, r
           c = label ( 42 )
           p = padded ( 'ab' )
           joined = initial ( 'xyz' ) // short ( )
           i = named ( 12 )
           r = named ( 2.5 )
           open ( 23, file=log, status='new' )
           write ( 23, '(3a)' ) '[', c, ']'
           write ( 23, '(3a)' ) '[', p, ']'
           write ( 23, '(3a)' ) '[', joined, ']'
           write ( 23, '(4a)' ) '[', i, r, ']'
           close ( 23 )
        end subroutine texts
        """;

    private static readonly string[] Expected =
    [
        "[item 42 ]",
        "[ab    ]",
        "[xitem]",
        "[   12  2.5]",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFunctionsOfAModuleGiveText_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("texts.f90", Source, "TEXTS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("module m|contains|character*(*) function f ( )|f = 'a'|end function f|end module m", "F, a function of the module M, gives text of the length its caller declares, *(*), which the language does not allow a function of a module.")]
    [InlineData("module m|contains|function f ( n )|integer n|character(len=n) :: f|f = 'a'|end function f|end module m", "F, a function of the module M, gives text whose length is worked out as the program runs, which is not handled yet.")]
    public void Translate_WhenAFunctionOfAModuleGivesTextOfALengthNotKnown_ShouldSayWhy(string source, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
