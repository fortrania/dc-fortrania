using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A section of an array given to a procedure: one whose elements lie
/// together, passed where it lies, and one whose elements lie apart, by
/// a step, backwards, along a row or as a block, copied before the call
/// and back after it; of a named constant, which is never stored to; with
/// subscripts the procedure changes meanwhile; in a logical IF, a
/// condition, the bound of a DO, a statement over arrays and a list; with
/// labels to return to; of no elements; and given to the procedures the
/// language supplies. The expected lines are what the reference
/// compiler's program wrote.
/// </summary>
public sealed class TranslatorSectionArgumentTests : IDisposable
{
    private const string Source =
        """
        subroutine pass ( log )
          implicit none
          character*(*) log
          integer, parameter :: k(6) = (/ 1, 2, 3, 4, 5, 6 /)
          integer :: a(10), m(4,5), c(3,4,2), s(12), v(10), i, j, l, n, lo, st
          integer :: isum
          real ( kind = 8 ) :: x(6), r(2), total
          character ( len = 3 ) :: names(5)
          common / steps / n
          external isum, total
          open ( 26, file=log, status='new' )
          do i = 1, 10
            a(i) = i
          end do
          do j = 1, 5
            do i = 1, 4
              m(i,j) = 10 * i + j
            end do
          end do
          n = 0
          do l = 1, 2
            do j = 1, 4
              do i = 1, 3
                n = n + 1
                c(i,j,l) = n
              end do
            end do
          end do
          x = (/ 1.0D0, 2.0D0, 3.0D0, 4.0D0, 5.0D0, 6.0D0 /)
          names(1) = 'one'
          names(2) = 'two'
          names(3) = 'thr'
          names(4) = 'fou'
          names(5) = 'fiv'
          call show ( 'together ', a(3:7), 5 )
          call show ( 'by twos  ', a(2:10:2), 5 )
          call show ( 'backwards', a(9:1:-2), 5 )
          call show ( 'a row    ', m(2,:), 5 )
          call show ( 'a column ', m(:,3), 4 )
          call show ( 'a block  ', m(2:3,2:4), 6 )
          call show ( 'columns  ', m(:,2:3), 8 )
          call show ( 'a layer  ', c(:,:,2), 12 )
          call show ( 'constant ', k(1:5:2), 3 )
          call show ( 'constant ', k(2:4), 3 )
          call bump ( a(2:10:2), 5 )
          call show ( 'stored   ', a, 10 )
          call bump ( m(3,:), 5 )
          call show ( 'a row in ', m, 20 )
          call bump ( c(1:3,1:4,1:1), 12 )
          call show ( 'in place ', c, 24 )
          n = 2
          call shift ( a(n:10:n) )
          call show ( 'kept     ', a, 10 )
          write ( 26, '(a,i4)' ) 'step     ', n
          if ( a(1) == 1 ) call bump ( a(1:9:4), 3 )
          call show ( 'guarded  ', a, 10 )
          if ( isum ( a(1:9:2), 5 ) > 3 ) then
            write ( 26, '(a)' ) 'condition'
          end if
          do i = 1, isum ( m(1,1:2), 2 ) - 21
            write ( 26, '(a,i4)' ) 'do bound ', i
          end do
          x = x + total ( x(1:5:2), 3 )
          write ( 26, '(a,6f6.1)' ) 'in arrays', x
          write ( 26, '(a,2f8.1,i6)' ) 'in a list', total ( x(2:6:2), 3 ), total ( x(4:), 3 ), isum ( a(10:1:-3), 4 )
          call say ( names(2:4), 3 )
          lo = 1
          st = 3
          call pick ( a(lo:10:st), 4, *10, *20 )
          write ( 26, '(a)' ) 'returned plainly'
          go to 30
        10 write ( 26, '(a)' ) 'returned first'
          go to 30
        20 write ( 26, '(a)' ) 'returned second'
        30 call show ( 'after it ', a, 10 )
          call bump ( a(5:4), 0 )
          call bump ( a(5:1:2), 0 )
          call show ( 'none     ', a, 10 )
          s = 7
          do i = 1, 8
            s(i+2) = 1000 + i
          end do
          call random_seed ( put = s(3:10) )
          call random_number ( r )
          write ( 26, '(a,2f12.8)' ) 'seeded   ', r
          s = 0
          call random_seed ( get = s(2:9) )
          write ( 26, '(a,2i4,l2)' ) 'seed read', s(1), s(10), s(2) /= 0
          v = -1
          call date_and_time ( values = v(2:9) )
          write ( 26, '(a,2i4,l2)' ) 'date     ', v(1), v(10), v(2) > 2000
          close ( 26 )
        end subroutine pass
        subroutine show ( what, v, n )
          character*(*) what
          integer n, v(n)
          write ( 26, '(a,24i5)' ) what, v
        end subroutine
        subroutine bump ( v, n )
          integer n, v(n)
          v = v + 100
        end subroutine
        subroutine shift ( v )
          integer v(*), n
          common / steps / n
          v(1) = -v(1)
          v(2) = -v(2)
          n = 3
        end subroutine
        function isum ( v, n )
          integer n, v(n), isum
          isum = sum ( v )
        end function
        function total ( v, n )
          integer n
          real ( kind = 8 ) v(n), total
          total = sum ( v )
        end function
        subroutine say ( v, n )
          integer n
          character ( len = * ) v(n)
          write ( 26, '(a,3(1x,a))' ) 'text     ', v
        end subroutine
        subroutine pick ( v, n, *, * )
          integer n, v(n)
          v(n) = -v(n)
          if ( v(1) > 0 ) return 2
          return 1
        end subroutine

        """;

    private static readonly string[] Expected =
    [
        "together     3    4    5    6    7",
        "by twos      2    4    6    8   10",
        "backwards    9    7    5    3    1",
        "a row       21   22   23   24   25",
        "a column    13   23   33   43",
        "a block     22   32   23   33   24   34",
        "columns     12   22   32   42   13   23   33   43",
        "a layer     13   14   15   16   17   18   19   20   21   22   23   24",
        "constant     1    3    5",
        "constant     2    3    4",
        "stored       1  102    3  104    5  106    7  108    9  110",
        "a row in    11   21  131   41   12   22  132   42   13   23  133   43   14   24  134   44   15   25  135   45",
        "in place   101  102  103  104  105  106  107  108  109  110  111  112   13   14   15   16   17   18   19   20   21   22   23   24",
        "kept         1 -102    3 -104    5  106    7  108    9  110",
        "step        3",
        "guarded    101 -102    3 -104  105  106    7  108  109  110",
        "condition",
        "do bound    1",
        "do bound    2",
        "in arrays  10.0  11.0  12.0  13.0  14.0  15.0",
        "in a list    39.0    42.0   114",
        "text      two thr fou",
        "returned second",
        "after it   101 -102    3 -104  105  106    7  108  109 -110",
        "none       101 -102    3 -104  105  106    7  108  109 -110",
        "seeded     0.47118892  0.11600369",
        "seed read   0   0 T",
        "date       -1  -1 T",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenSectionsAreGivenToProcedures_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("pass.f90", Source, "PASS");

        // Assert: but for the numbers drawn at random, which the seed
        // makes the reference compiler's too.
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenTheElementsOfASectionLieTogether_ShouldPassItsFirstElementAndCopyNothing()
    {
        // Act
        _translation.Translate("pass.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert
        var unit = ReadUnit();
        unit.ShouldContain("&a[2], Arg(&_i1, 5));");
        unit.ShouldContain("&m[4], Arg(&_i1, 8));");
        unit.ShouldContain("&c[12], Arg(&_i1, 12));");
        unit.ShouldContain("&c[0], Arg(&_i1, 12));");
    }

    [Fact]
    public void Translate_WhenTheElementsOfASectionLieApart_ShouldCopyThemBeforeTheCallAndBackAfterIt()
    {
        // Act
        _translation.Translate("pass.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the copy in, the call given the copy, and the copy back.
        var unit = ReadUnit();
        unit.ShouldContain(
            """
                    t_21 = (int*)_context.DynamicLayoutArena.Take((long)5 * 4);
                    i_22 = 0;
                    for (i_20 = 0; i_20 <= (10 - 2 + 2) / 2 - 1; i_20 += 1)
                    {
                        i_22 = i_22 + 1;
                        t_21[i_22 - 1] = a[2 + i_20 * 2 - 1];
                    }
                    BUMP(t_21, Arg(&_i1, 5));
                    i_22 = 0;
                    for (i_20 = 0; i_20 <= (10 - 2 + 2) / 2 - 1; i_20 += 1)
                    {
                        i_22 = i_22 + 1;
                        a[2 + i_20 * 2 - 1] = t_21[i_22 - 1];
                    }
                    _context.DynamicLayoutArena.Release(t_21_mark);
            """.ReplaceLineEndings("\n"));
    }

    [Theory]
    [InlineData("character*4 t(6)|t = 'ab'|call say ( t(1:5:2), 3 )", "An array of text worked out in a statement is not handled yet.")]
    [InlineData("integer v(*)|call show ( v(2:), 3 )", "V has no upper bound in its last dimension, so a section of it has to say where it ends.")]
    [InlineData("integer w(12)|call random_seed ( put = w(1:12:2) )", "a section given to RANDOM_SEED for PUT that is not of an array of one dimension, going by ones")]
    public void Translate_WhenASectionIsGivenWhereItIsNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s ( v )\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }

    private string ReadUnit() =>
        File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "PASS.g.cs")).ReplaceLineEndings("\n");
}
