using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// MATMUL of expressions and of numbers of two types: an array scaled,
/// added to or given to a function, as either matrix or both; integers
/// by reals, reals of single precision by double, and integers by
/// integers; a vector worked out; and a product stored to an array the
/// expression reads. Each is worked out into a temporary array of the
/// product's type, which the kernel then takes. The expected lines are
/// what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorMatrixProductExpressionTests : IDisposable
{
    private const string Source =
        """
        subroutine products ( log )
          implicit none
          character*(*) log
          real ( kind = 8 ) :: a(3,4), b(4,2), c(3,2), x(4), y(3), z(2), sq(2,2), d(2,2)
          real :: r(3,4), s(3,2)
          integer :: ia(3,4), ib(4,2), ic(3,2), iv(4), i, j
          open ( 26, file=log, status='new' )
          do j = 1, 4
            do i = 1, 3
              a(i,j) = real ( 3 * i - 2 * j, kind = 8 ) / 4.0D0
              r(i,j) = real ( i + j ) / 8.0
              ia(i,j) = i - 2 * j
            end do
          end do
          do j = 1, 2
            do i = 1, 4
              b(i,j) = real ( i * i - j, kind = 8 ) / 2.0D0
              ib(i,j) = 2 * i - 3 * j
            end do
          end do
          x = (/ 1.0D0, -2.0D0, 0.5D0, 4.0D0 /)
          iv = (/ 3, -1, 2, 5 /)
          c = matmul ( 2.0D0 * a, b )
          write ( 26, '(a,6f10.4)' ) 'scaled      ', c
          c = matmul ( a, b + 1.0D0 )
          write ( 26, '(a,6f10.4)' ) 'second      ', c
          c = matmul ( a - 0.5D0, b * b )
          write ( 26, '(a,6f10.4)' ) 'both        ', c
          c = matmul ( a(3:1:-1,:) + a, b )
          write ( 26, '(a,6f10.4)' ) 'of sections ', c
          c = matmul ( sqrt ( abs ( a ) ), b )
          write ( 26, '(a,6f10.4)' ) 'a function  ', c
          c = matmul ( ia, b )
          write ( 26, '(a,6f10.4)' ) 'integers by ', c
          c = matmul ( a, ib )
          write ( 26, '(a,6f10.4)' ) 'by integers ', c
          c = matmul ( r, b )
          write ( 26, '(a,6f10.4)' ) 'single by   ', c
          s = matmul ( r, ib )
          write ( 26, '(a,6f10.4)' ) 'single ints ', s
          y = matmul ( a, 2 * iv )
          write ( 26, '(a,3f10.4)' ) 'by a vector ', y
          z = matmul ( x + 1.0D0, b )
          write ( 26, '(a,2f10.4)' ) 'a vector by ', z
          ic = matmul ( ia + 1, ib )
          write ( 26, '(a,6i6)' ) 'whole       ', ic
          sq = reshape ( (/ 1.0D0, 2.0D0, 3.0D0, 4.0D0 /), (/ 2, 2 /) )
          sq = matmul ( sq + 1.0D0, sq )
          write ( 26, '(a,4f10.4)' ) 'itself      ', sq
          d = matmul ( 0.5D0 * sq, sq(2:1:-1,:) )
          write ( 26, '(a,4f10.4)' ) 'stored      ', d
          write ( 26, '(a,6f10.4)' ) 'written     ', matmul ( a + a, 3 * ib )
          close ( 26 )
        end subroutine products

        """;

    private static readonly string[] Expected =
    [
        "scaled        -25.5000   -6.0000   13.5000  -23.5000   -7.0000    9.5000",
        "second        -14.7500   -2.0000   10.7500  -13.7500   -2.5000    8.7500",
        "both         -120.1250  -64.2500   -8.3750 -101.8750  -55.0000   -8.1250",
        "of sections    -6.0000   -6.0000   -6.0000   -7.0000   -7.0000   -7.0000",
        "a function     12.5994    6.3640    8.8912   11.1073    5.1569    6.9877",
        "integers by   -77.0000  -64.0000  -51.0000  -69.0000  -58.0000  -47.0000",
        "by integers    -9.0000   -3.0000    3.0000   -3.0000   -6.0000   -9.0000",
        "single by       7.2500    8.8750   10.5000    6.3750    7.7500    9.1250",
        "single ints     4.7500    5.7500    6.7500   -0.5000   -1.0000   -1.5000",
        "by a vector   -13.5000    0.0000   13.5000",
        "a vector by    42.0000   38.2500",
        "whole          -44   -36   -28    -8   -12   -16",
        "itself         10.0000   13.0000   22.0000   29.0000",
        "stored        175.0000  229.5000  387.0000  507.5000",
        "written       -54.0000  -18.0000   18.0000  -18.0000  -36.0000  -54.0000",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenMatrixProductsAreOfExpressionsAndOfTwoTypes_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("products.f90", Source, "PRODUCTS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenMatrixProductsAreOfExpressionsAndOfTwoTypes_ShouldHaveTheKernelWorkEachOut()
    {
        // Act
        _translation.Translate("products.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: one call for each product of the source, and no loop
        // that adds products.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "PRODUCTS.g.cs"));
        var calls = unit.ReplaceLineEndings("\n").Split('\n').Count(line => line.Trim().StartsWith("_context.MultiplyMatrices(", StringComparison.Ordinal));
        calls.ShouldBe(15);
    }
}
