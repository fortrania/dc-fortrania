using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A condition worked out again and again that has something worked out
/// before it: a function over arrays, or text joined of a piece of the
/// length a caller gives, in the condition of an ELSE IF, of several in
/// one block, and of a DO WHILE, with a CYCLE in the loop. The expected
/// lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorRepeatedConditionTests : IDisposable
{
    private const string Source =
        """
        subroutine cond ( log )
          implicit none
          character*(*) log
          real :: a(4), s
          integer :: i, n, k(3)
          character(len=8) :: w
          open ( 26, file=log, status='new' )
          a = (/ 1.0, 2.0, 3.0, 4.0 /)
          do n = 1, 4
            if ( n == 1 ) then
              write ( 26, '(a)' ) 'one'
            else if ( sum ( a(1:n) ) > 8.0 ) then
              write ( 26, '(a,f6.1)' ) 'large', sum ( a(1:n) )
            else if ( any ( a(1:n) > 2.5 ) ) then
              write ( 26, '(a)' ) 'some above'
            else if ( n == 2 ) then
              write ( 26, '(a)' ) 'two'
            else
              write ( 26, '(a)' ) 'none'
            end if
          end do
          i = 0
          do while ( sum ( a ) > 4.0 )
            i = i + 1
            a(i) = 0.0
            if ( i == 2 ) cycle
            write ( 26, '(a,i2,f6.1)' ) 'turn', i, sum ( a )
          end do
          write ( 26, '(a,i2)' ) 'left at', i
          k = (/ 3, 1, 2 /)
          n = 0
          do while ( maxval ( k ) > 0 .and. n < 10 )
            k = k - 1
            n = n + 1
          end do
          write ( 26, '(a,i3,3i3)' ) 'counted', n, k
          call name ( 'ab', w )
          write ( 26, '(3a)' ) '[', w, ']'
          call name ( 'xyz', w )
          write ( 26, '(3a)' ) '[', w, ']'
          call name ( 'q', w )
          write ( 26, '(3a)' ) '[', w, ']'
          close ( 26 )
        end subroutine cond

        subroutine name ( text, which )
          implicit none
          character(len=*) :: text, which
          integer :: n
          if ( len ( text ) == 1 ) then
            which = 'single'
          else if ( text // '!' == 'ab!' ) then
            which = 'pair'
          else if ( '<' // text // '>' == '<xyz>' ) then
            which = 'triple'
          else
            which = 'other'
          end if
          n = 0
          do while ( text // 'q' /= 'qq' .and. n < 3 )
            n = n + 1
          end do
          write ( 26, '(a,i2)' ) 'tried', n
        end subroutine name
        """;

    private static readonly string[] Expected =
    [
        "one",
        "two",
        "some above",
        "large  10.0",
        "turn 1   9.0",
        "turn 3   4.0",
        "left at 3",
        "counted  3  0 -2 -1",
        "tried 3",
        "[pair    ]",
        "tried 3",
        "[triple  ]",
        "tried 0",
        "[single  ]",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAConditionOfAnElseIfOrADoWhileHasWhatIsWorkedOutBefore_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("cond.f90", Source, "COND");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenADoWhileHasSuchACondition_ShouldWorkItOutAtEachTurnAndLeaveWhereItDoesNotHold()
    {
        // Act
        _translation.Translate("cond.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the loop has no condition of its own, and the first
        // thing a turn does is leave where the condition does not hold.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "COND.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldMatch(@"while \(true\)\s*\{\s*(t_\d+) = 0;\s*for \([^)]*\)\s*\{[^{}]*\}\s*if \(!\(\1 > 4F\)\)\s*\{\s*goto __exit\d+;");
    }
}
