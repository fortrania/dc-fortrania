using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A procedure inside another that uses the variables of the one it
/// stands in: read and stored, a number, an array, text and a logical
/// value; through a procedure beside it that it calls; where it has a
/// variable of its own under the name; where the unit's variable is an
/// argument of the unit, in a <c>COMMON</c> block or kept between calls;
/// and in a unit that calls itself, where each call has its own. The
/// expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorHostVariableTests : IDisposable
{
    private const string Source =
        """
        subroutine hostv ( log )
          implicit none
          character*(*) log
          integer, parameter :: n = 4
          integer :: total, step, i, calls, shared, r, depth
          common /blk/ shared
          real(8) :: grid(n), scale
          character(len=6) :: tag
          logical :: seen
          open ( 26, file=log, status='new' )
          total = 0
          step = 5
          calls = 0
          scale = 0.5d0
          tag = 'start'
          seen = .false.
          do i = 1, n
            grid(i) = i
          end do
          call add ( 2 )
          call add ( 3 )
          write ( 26, '(i0,1x,i0)') total, calls
          call fill ( 10.0d0 )
          write ( 26, '(4f6.1)') grid
          write ( 26, '(f6.1,1x,a,1x,l1)') weighted ( 2 ), tag, seen
          if ( total > 0 ) call add ( 1 )
          write ( 26, '(i0,1x,i0)') total, calls
          write ( 26, '(i0)') twice ( 3 ) + twice ( 4 )
          call outer_only
          write ( 26, '(i0,1x,i0)') total, calls
          call shadow
          write ( 26, '(i0,1x,i0)' ) step, total
          shared = 100
          call work ( 3, r )
          write ( 26, '(i0,1x,i0)' ) r, shared
          call work ( 2, r )
          write ( 26, '(i0,1x,i0)' ) r, shared
          write ( 26, '(i0)' ) depth ( 4 )
          close ( 26 )
        contains
          subroutine add ( times )
            integer, intent(in) :: times
            total = total + times * step
            call note
          end subroutine
          subroutine note
            calls = calls + 1
            seen = .true.
          end subroutine
          subroutine fill ( base )
            real(8), intent(in) :: base
            integer :: k
            do k = 1, n
              grid(k) = base * scale + grid(k)
            end do
            tag = 'filled'
          end subroutine
          function weighted ( k ) result ( w )
            integer, intent(in) :: k
            real(8) :: w
            w = grid(k) * scale + step
          end function
          integer function twice ( v )
            integer, intent(in) :: v
            twice = 2 * v
          end function
          subroutine outer_only
            call add ( 10 )
          end subroutine
          subroutine shadow
            integer :: step
            step = 99
            call add ( 1 )
          end subroutine
        end subroutine hostv
        subroutine work ( n, out )
          implicit none
          integer, intent(in) :: n
          integer, intent(out) :: out
          integer :: shared, a(3), i
          integer, save :: kept = 0
          common /blk/ shared
          do i = 1, 3
            a(i) = i * n
          end do
          out = 0
          call gather
          kept = kept + 1
          call bump
        contains
          subroutine gather
            integer :: j
            do j = 1, 3
              out = out + a(j) + n
            end do
          end subroutine
          subroutine bump
            shared = shared + kept
            a(1) = -1
          end subroutine
        end subroutine
        recursive function depth ( n ) result ( d )
          implicit none
          integer, intent(in) :: n
          integer :: d, local
          local = n * 10
          if ( n <= 1 ) then
            d = own ( )
          else
            d = depth ( n - 1 ) + own ( )
          end if
        contains
          integer function own ( )
            own = local + n
          end function
        end function

        """;

    private static readonly string[] Expected =
    [
        "25 2",
        "   6.0   7.0   8.0   9.0",
        "   8.5 filled T",
        "30 3",
        "14",
        "80 4",
        "5 85",
        "27 101",
        "18 103",
        "110",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenProceduresUseTheVariablesOfTheUnitTheyStandIn_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("hostv.f90", Source, "HOSTV");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAProcedureUsesVariablesOfTheUnit_ShouldBeGivenThemAfterItsOwnArgumentsAtEveryCall()
    {
        // Act
        _translation.Translate("hostv.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the unit gives its own variables by their addresses, in
        // the order it declares them; a procedure that calls another hands
        // on what that one is given; and one that uses none is given none.
        var folder = Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core");
        var unit = File.ReadAllText(Path.Combine(folder, "HOSTV.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain("HOSTV_inner_ADD(Arg(&__i1, 2), &total, &step, &calls, &seen);");
        unit.ShouldContain("HOSTV_inner_TWICE(Arg(&__i1, 3))");
        File.ReadAllText(Path.Combine(folder, "HOSTV_inner_ADD.g.cs")).ShouldContain("HOSTV_inner_NOTE(calls, seen);");
        File.ReadAllText(Path.Combine(folder, "HOSTV_inner_SHADOW.g.cs")).ShouldContain("HOSTV_inner_ADD(Arg(&__i1, 1), total, step_of_hostv, calls, seen);");
    }

    [Theory]
    [InlineData(
        "subroutine h|integer t|t = 1|call run ( add )|contains|subroutine add|t = t + 1|end subroutine|subroutine run ( p )|external p|call p|end subroutine|end subroutine h",
        "ADD, a procedure inside H, uses variables of H and is passed as an argument, which is not handled yet.")]
    [InlineData(
        "subroutine h ( n )|integer n|real b(n)|call s|contains|subroutine s|b(1) = 1|end subroutine|end subroutine h",
        "S, a procedure inside H, names B of H; a procedure inside another that uses what that one has is not handled yet.")]
    [InlineData(
        "subroutine h|integer, allocatable :: c(:)|allocate ( c(3) )|call s|contains|subroutine s|c(1) = 1|end subroutine|end subroutine h",
        "S, a procedure inside H, names C of H")]
    [InlineData(
        "subroutine h|real f, x|f(x) = 2 * x|call s|contains|subroutine s|print *, f(1.0)|end subroutine|end subroutine h",
        "S, a procedure inside H, names F of H")]
    public void Translate_WhenAProcedureUsesOfTheUnitWhatIsNotGivenIt_ShouldSayWhy(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", body.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
