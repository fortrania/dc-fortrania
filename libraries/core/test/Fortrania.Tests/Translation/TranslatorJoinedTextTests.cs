using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Text joined of pieces whose lengths together are known only as the
/// program runs, anywhere but straight into the variable it is assigned
/// to: in a list that is written, compared, measured, searched, given to
/// a procedure and to a function, in what a loop counts by and in a test
/// that jumps; with a piece of the length the caller gives, trimmed and
/// not, and of no characters at all. The expected lines are what the
/// reference compiler's program wrote.
/// </summary>
public sealed class TranslatorJoinedTextTests : IDisposable
{
    private const string Source =
        """
        subroutine jtxt ( log )
          implicit none
          character*(*) log
          character(len=12) :: name
          integer :: i
          open ( 26, file=log, status='new' )
          name = 'data.txt'
          call show ( name, '  pre' )
          call show ( '   padded  ', 'x' )
          i = 4
          call show ( name(2:i), 'mid' )
          call show ( '', 'none' )
          close ( 26 )
        end subroutine jtxt

        subroutine show ( file_name, tag )
          implicit none
          character(len=*) :: file_name, tag
          character(len=30) :: kept
          integer :: n, k
          logical :: same
          write ( 26, '(a)' ) '# ' // trim ( file_name )
          write ( 26, '(a,i8)' ) '  Could not open the output file "' // &
            trim ( file_name ) // '" on unit ', 7
          write ( 26, '(a)' ) '"' // file_name // '"'
          write ( 26, * ) tag // ':' // file_name, len ( tag // file_name )
          write ( 26, '(2a)' ) tag // '-', trim ( adjustl ( file_name ) ) // '.'
          n = len_trim ( tag // file_name )
          k = index ( tag // file_name, 'a' )
          write ( 26, '(2i4)' ) n, k
          if ( tag // file_name == '  predata.txt' ) write ( 26, '(a)' ) 'match'
          if ( trim ( tag ) // file_name /= 'x' ) then
            write ( 26, '(a)' ) 'differs'
          else
            write ( 26, '(a)' ) 'equal'
          end if
          same = ( tag // 'q' ) .lt. ( file_name // 'q' )
          write ( 26, '(l2)' ) same
          kept = tag // '/' // file_name
          write ( 26, '(3a)' ) '[', kept, ']'
          kept(3:) = file_name // tag
          write ( 26, '(3a)' ) '[', kept, ']'
          call echo ( tag // '+' // file_name )
          call echo ( trim ( tag // file_name ) // '!' )
          call echo ( '<' // twice ( tag // '.' // file_name ) // '>' )
          if ( len ( tag ) > 2 ) call echo ( '(' // tag // ')' )
          if ( len ( tag ) > 2 ) kept = tag // tag // file_name
          write ( 26, '(3a)' ) '[', kept, ']'
          do k = 1, len ( tag // 'z' ) - 3
            write ( 26, '(a,i2)' ) 'turn', k
          end do
          if ( index ( tag // file_name, 'p' ) - 3 ) 10, 20, 30
        10 write ( 26, '(a)' ) 'below'
          go to 40
        20 write ( 26, '(a)' ) 'at'
          go to 40
        30 write ( 26, '(a)' ) 'above'
        40 continue
          if ( tag // file_name == 'x' ) go to 50
          write ( 26, '(a)' ) 'went on'
        50 continue
        contains
          function twice ( text )
            character(len=*) :: text
            character(len=8) :: twice
            twice = text(1:3) // '~' // text
          end function
        end subroutine show

        subroutine echo ( text )
          implicit none
          character(len=*) :: text
          write ( 26, '(a,i3,3a)' ) 'echo ', len ( text ), ' [', text, ']'
        end subroutine echo
        """;

    private static readonly string[] Expected =
    [
        "# data.txt",
        "  Could not open the output file \"data.txt\" on unit        7",
        "\"data.txt    \"",
        "   pre:data.txt              17",
        "  pre-data.txt.",
        "  13   7",
        "match",
        "differs",
        " T",
        "[  pre/data.txt                ]",
        "[  data.txt      pre           ]",
        "echo  18 [  pre+data.txt    ]",
        "echo  14 [  predata.txt!]",
        "echo  10 [<  p~  pr>]",
        "echo   7 [(  pre)]",
        "[  pre  predata.txt            ]",
        "turn 1",
        "turn 2",
        "turn 3",
        "at",
        "went on",
        "#    padded",
        "  Could not open the output file \"   padded\" on unit        7",
        "\"   padded  \"",
        " x:   padded            12",
        "x-padded.",
        "  10   6",
        "differs",
        " F",
        "[x/   padded                   ]",
        "[x/   padded  x                ]",
        "echo  13 [x+   padded  ]",
        "echo  11 [x   padded!]",
        "echo  10 [<x. ~x.  >]",
        "[x/   padded  x                ]",
        "above",
        "went on",
        "# ata",
        "  Could not open the output file \"ata\" on unit        7",
        "\"ata\"",
        " mid:ata           6",
        "mid-ata.",
        "   6   4",
        "differs",
        " F",
        "[mid/ata                       ]",
        "[miatamid                      ]",
        "echo   7 [mid+ata]",
        "echo   7 [midata!]",
        "echo  10 [<mid~mid.>]",
        "echo   5 [(mid)]",
        "[midmidata                     ]",
        "turn 1",
        "below",
        "went on",
        "# ",
        "  Could not open the output file \"\" on unit        7",
        "\"\"",
        " none:           4",
        "none-.",
        "   4   0",
        "differs",
        " T",
        "[none/                         ]",
        "[nonone                        ]",
        "echo   5 [none+]",
        "echo   5 [none!]",
        "echo  10 [<non~none>]",
        "echo   6 [(none)]",
        "[nonenone                      ]",
        "turn 1",
        "turn 2",
        "below",
        "went on",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenTextIsJoinedOfPiecesOfTheLengthACallerGives_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("jtxt.f90", Source, "JTXT");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenTextIsJoinedOfPiecesOfTheLengthACallerGives_ShouldTakeMemoryAsLongAsThePiecesAreAndGiveItBack()
    {
        // Act
        _translation.Translate("jtxt.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the length is measured, the memory taken for it, the
        // pieces joined there, the statement run and the memory given back.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "SHOW.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldMatch(@"(l_\d+) = \(2 \+ \(LenTrim\(file_name, file_name_len\)\)\);\s+var (t_\d+)_mark = _context\.DynamicLayoutArena\.GetMark\(\);\s+\2 = \(byte\*\)_context\.DynamicLayoutArena\.Take\(\(long\)1 \* \1\);");
        unit.ShouldMatch(@"_io\.Write\((t_\d+), l_\d+\);[^;]*;?\s+_context\.DynamicLayoutArena\.Release\(\1_mark\);");
    }

    [Theory]
    [InlineData("write ( 6, '(a)', err=10 ) 'x' // c|10 continue", "Text joined of pieces whose length is known only as the program runs is in a statement that names a label to go on at, which is not handled yet; join it into a variable first.")]
    [InlineData("call t ( 'x' // c, *10 )|10 continue", "Text joined of pieces whose length is known only as the program runs is in a statement that names a label to go on at, which is not handled yet; join it into a variable first.")]
    [InlineData("integer i|write ( 6, '(a)' ) ( 'x' // c(i:), i = 1, 2 )", "Text joined in a list has I in it, which an implied DO there varies, and a length known only as the program runs; that is not handled yet.")]
    [InlineData("if ( c == 'a' ) then|continue|else if ( 'x' // c == 'xb' ) then|continue|end if", "The condition of an ELSE IF calls a function over arrays or one given an array worked out, or joins text of a length known only as the program runs, which is not handled yet; work it out before the IF.")]
    [InlineData("do while ( 'x' // c == 'xb' )|c = 'q'|end do", "The condition of a DO WHILE calls a function over arrays or one given an array worked out, or joins text of a length known only as the program runs, which is not handled yet; work it out in the loop.")]
    public void Translate_WhenSuchTextIsWhereItIsNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s ( c )\ncharacter*(*) c\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
