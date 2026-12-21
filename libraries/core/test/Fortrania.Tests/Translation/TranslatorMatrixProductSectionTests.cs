using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// MATMUL of sections whose rows lie apart: every other row, rows taken
/// backwards, a step held in a variable, a step between columns too, a
/// vector given first or second with a step, a section of an array of
/// three dimensions, and integers. The kernel is given how far apart
/// the rows and the columns of each lie. The expected lines are what the
/// reference compiler's program wrote.
/// </summary>
public sealed class TranslatorMatrixProductSectionTests : IDisposable
{
    private const string Source =
        """
        subroutine sections ( log )
          implicit none
          character*(*) log
          real ( kind = 8 ) :: a(6,4), b(4,5), c(3,5), d(6,5), e(6,2), x(4), y(3), w(8), z(5), t(3,4,2), u(2,3), f(4,3)
          integer :: ia(3,2), ib(2,2), ic(3,2), i, j, l, s
          open ( 26, file=log, status='new' )
          do j = 1, 4
            do i = 1, 6
              a(i,j) = real ( 3 * i - 2 * j, kind = 8 ) / 4.0D0
            end do
          end do
          do j = 1, 5
            do i = 1, 4
              b(i,j) = real ( i * i - j, kind = 8 ) / 2.0D0
            end do
          end do
          do i = 1, 8
            w(i) = real ( 2 * i - 7, kind = 8 ) / 8.0D0
          end do
          x = (/ 1.0D0, -2.0D0, 0.5D0, 4.0D0 /)
          do l = 1, 2
            do j = 1, 4
              do i = 1, 3
                t(i,j,l) = real ( i + 2 * j - 3 * l, kind = 8 ) / 2.0D0
              end do
            end do
          end do
          do j = 1, 3
            do i = 1, 2
              u(i,j) = real ( i - j, kind = 8 )
            end do
          end do
          c = matmul ( a(1:5:2,:), b )
          write ( 26, '(a,15f9.3)' ) 'every other ', c
          c = matmul ( a(5:1:-2,:), b )
          write ( 26, '(a,15f9.3)' ) 'backwards   ', c
          d = matmul ( a, b(4:1:-1,:) )
          write ( 26, '(a,30f9.3)' ) 'second back ', d
          e = matmul ( a(:,1:3:2), b(1:3:2,2:3) )
          write ( 26, '(a,12f9.3)' ) 'columns     ', e
          y = matmul ( a(2:6:2,:), x(4:1:-1) )
          write ( 26, '(a,3f9.3)' ) 'by a vector ', y
          z = matmul ( w(1:7:2), b )
          write ( 26, '(a,5f9.3)' ) 'a vector by ', z
          f = matmul ( t(2,:,:), u )
          write ( 26, '(a,12f9.3)' ) 'of three    ', f
          s = 2
          c = matmul ( a(1:5:s,:), b )
          write ( 26, '(a,15f9.3)' ) 'a step held ', c
          write ( 26, '(a,15f9.3)' ) 'written     ', matmul ( a(6:2:-2,:), b )
          ia = reshape ( (/ 1, 2, 3, 4, 5, 6 /), (/ 3, 2 /) )
          ib = reshape ( (/ 1, -1, 2, 3 /), (/ 2, 2 /) )
          ic = matmul ( ia(3:1:-1,:), ib(2:1:-1,:) )
          write ( 26, '(a,6i5)' ) 'integers    ', ic
          close ( 26 )
        end subroutine sections

        """;

    private static readonly string[] Expected =
    [
        "every other   -12.750    6.750   26.250  -11.750    4.750   21.250  -10.750    2.750   16.250   -9.750    0.750   11.250   -8.750   -1.250    6.250",
        "backwards      26.250    6.750  -12.750   21.250    4.750  -11.750   16.250    2.750  -10.750   11.250    0.750   -9.750    6.250   -1.250   -8.750",
        "second back    -0.250    9.500   19.250   29.000   38.750   48.500    0.750    9.000   17.250   25.500   33.750   42.000    1.750    8.500   15.250   22.000   28.750   35.500    2.750    8.000   13.250   18.500   23.750   29.000    3.750    7.500   11.250   15.000   18.750   22.500",
        "columns        -2.750   -0.500    1.750    4.000    6.250    8.500   -2.500   -1.000    0.500    2.000    3.500    5.000",
        "by a vector     3.750    9.000   14.250",
        "a vector by     7.875    7.625    7.375    7.125    6.875",
        "of three       -1.000    0.000    1.000    2.000   -0.500   -1.500   -2.500   -3.500    0.000   -3.000   -6.000   -9.000",
        "a step held   -12.750    6.750   26.250  -11.750    4.750   21.250  -10.750    2.750   16.250   -9.750    0.750   11.250   -8.750   -1.250    6.250",
        "written        36.000   16.500   -3.000   29.500   13.000   -3.500   23.000    9.500   -4.000   16.500    6.000   -4.500   10.000    2.500   -5.000",
        "integers        3    3    3   21   16   11",
    ];

    // The first element of each, then how far apart its rows and its
    // columns lie; a vector given first is a row, and has no step between
    // rows to give.
    private static readonly string[] Calls =
    [
        "_context.MultiplyMatrices(&a[0], 2, 6, &b[0], 1, 4, &c[0], 3, 5, 4);",
        "_context.MultiplyMatrices(&a[4], -2, 6, &b[0], 1, 4, &c[0], 3, 5, 4);",
        "_context.MultiplyMatrices(&a[0], 1, 6, &b[3], -1, 4, &d[0], 6, 5, 4);",
        "_context.MultiplyMatrices(&a[0], 1, 12, &b[4], 2, 4, &e[0], 6, 2, 2);",
        "_context.MultiplyMatrices(&a[1], 2, 6, &x[3], -1, 1, &y[0], 3, 1, 4);",
        "_context.MultiplyMatrices(&w[0], 2, &b[0], 4, &z[0], 1, 5, 4);",
        "_context.MultiplyMatrices(&t[1], 3, 12, &u[0], 1, 2, &f[0], 4, 3, 2);",
        "_context.MultiplyMatrices(&a[0], s, 6, &b[0], 1, 4, &c[0], 3, 5, 4);",
        "_context.MultiplyMatrices(&a[5], -2, 6, &b[0], 1, 4, &t_3[0], 3, 5, 4);",
        "_context.MultiplyMatrices(&ia[2], -1, 3, &ib[1], -1, 2, &ic[0], 3, 2, 2);",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenMatrixProductsAreOfSectionsWhoseRowsLieApart_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("sections.f90", Source, "SECTIONS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAMatrixProductIsOfSectionsWhoseRowsLieApart_ShouldGiveTheKernelTheirSteps()
    {
        // Act
        _translation.Translate("sections.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "SECTIONS.g.cs"));
        var calls = unit.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith("_context.MultiplyMatrices(", StringComparison.Ordinal)).ToArray();
        calls.ShouldBe(Calls);
    }
}
