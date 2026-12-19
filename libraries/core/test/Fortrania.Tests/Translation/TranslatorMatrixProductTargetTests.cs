using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Where MATMUL is worked out: into the array the statement stores it to,
/// where that is the whole of an array the product does not read, and into
/// a temporary array first wherever storing as it goes could change what is
/// still to be read or the values want converting. The expected lines are
/// what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorMatrixProductTargetTests : IDisposable
{
    private const string Source =
        """
        subroutine direct ( log )
          implicit none
          character*(*) log
          real ( kind = 8 ) :: a(2,3), b(3,2), c(2,2), sq(2,2), x(3), y(2), z(2), d(2,2), lo(0:1,-1:0)
          real ( kind = 8 ) :: u(2,2), w(2,2)
          real :: r(2,2)
          real ( kind = 8 ), allocatable :: q(:,:)
          integer :: i
          equivalence ( u, w )
          open ( 26, file=log, status='new' )
          a = reshape ( (/ 1.0D0, 2.0D0, 3.0D0, 4.0D0, 5.0D0, 6.0D0 /), (/ 2, 3 /) )
          b = reshape ( (/ 0.5D0, -1.0D0, 2.0D0, 1.5D0, 0.0D0, -2.0D0 /), (/ 3, 2 /) )
          x = (/ 1.0D0, -1.0D0, 2.0D0 /)
          c = matmul ( a, b )
          write ( 26, '(a,4f8.2)' ) 'direct  ', c
          y = matmul ( a, x )
          write ( 26, '(a,2f8.2)' ) 'column  ', y
          z = matmul ( x, b )
          write ( 26, '(a,2f8.2)' ) 'row     ', z
          sq = c
          sq = matmul ( sq, sq )
          write ( 26, '(a,4f8.2)' ) 'itself  ', sq
          w = c
          u = matmul ( w, c )
          write ( 26, '(a,4f8.2)' ) 'shared  ', u
          r = 2.0
          d = matmul ( r, r )
          write ( 26, '(a,4f8.2)' ) 'widened ', d
          lo = matmul ( b(1:2,:), c )
          write ( 26, '(a,4f8.2)' ) 'bounds  ', lo
          q = matmul ( a, b )
          write ( 26, '(a,2i3,4f8.2)' ) 'alloc   ', size ( q, 1 ), size ( q, 2 ), q
          q = matmul ( b, a )
          write ( 26, '(a,2i3,9f8.2)' ) 'realloc ', size ( q, 1 ), size ( q, 2 ), q
          c = 0.0D0
          if ( x(1) > 0.0D0 ) c = matmul ( a, b )
          if ( x(1) < 0.0D0 ) c = matmul ( c, c )
          write ( 26, '(a,4f8.2)' ) 'guarded ', c
          do 10 i = 1, 2
            a(1,1) = real ( i, kind = 8 ) * 10.0D0
        10 c = matmul ( a, b )
          write ( 26, '(a,4f8.2)' ) 'looped  ', c
          close ( 26 )
        end subroutine direct

        """;

    private static readonly string[] Expected =
    [
        "direct      7.50    9.00   -8.50   -9.00",
        "column      8.00   10.00",
        "row         5.50   -2.50",
        "itself    -20.25  -13.50   12.75    4.50",
        "shared    -20.25  -13.50   12.75    4.50",
        "widened     8.00    8.00    8.00    8.00",
        "bounds     17.25   -7.50  -17.75    8.50",
        "alloc     2  2    7.50    9.00   -8.50   -9.00",
        "realloc   3  3    3.50   -1.00   -2.00    7.50   -3.00   -2.00   11.50   -5.00   -2.00",
        "guarded     7.50    9.00   -8.50   -9.00",
        "looped     17.00    9.00   20.00   -9.00",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenProductsAreStoredToArraysOfEveryKind_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("direct.f90", Source, "DIRECT");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("_context.MultiplyMatrices(&a[0], 2, &b[0], 3, &c[0], 2, 2, 3);")]
    [InlineData("_context.MultiplyMatrices(&a[0], 2, &x[0], 1, &y[0], 2, 1, 3);")]
    [InlineData("_context.MultiplyMatrices(&x[0], 1, &b[0], 3, &z[0], 1, 2, 3);")]
    [InlineData("_context.MultiplyMatrices(&b[0], 3, &c[0], 2, &lo[0], 2, 2, 2);")]
    public void Translate_WhenAProductIsStoredToAWholeArrayItDoesNotRead_ShouldWorkItOutThere(string expected)
    {
        // Act
        var unit = TranslateUnit();

        // Assert
        unit.ShouldContain(expected);
    }

    [Theory]
    [InlineData("&sq[0], 2, &sq[0], 2, &sq[0]", "the product reads the array it is stored to")]
    [InlineData("&w[0], 2, &c[0], 2, &u[0]", "the array stored to shares storage with one that is read")]
    [InlineData("&r[0], 2, &r[0], 2, &d[0]", "the values are widened as they are stored")]
    public void Translate_WhenStoringAsItGoesCouldChangeTheResult_ShouldWorkTheProductOutApart(string direct, string because)
    {
        // Act
        var unit = TranslateUnit();

        // Assert
        unit.ShouldNotContain(direct, customMessage: because);
    }

    [Fact]
    public void Translate_WhenAProductIsStoredToAnAllocatableArray_ShouldAllocateItBeforeTheKernelStoresThere()
    {
        // Act
        var unit = TranslateUnit();

        // Assert: the array is allocated with the product's shape first,
        // as an assignment does, and the kernel then stores into it.
        var allocated = unit.IndexOf("q = ", StringComparison.Ordinal);
        var stored = unit.IndexOf("&q[", StringComparison.Ordinal);
        allocated.ShouldBeGreaterThan(-1);
        stored.ShouldBeGreaterThan(allocated);
        unit[..stored].ShouldEndWith("_context.MultiplyMatrices(&a[0], 2, &b[0], 3, ");
    }

    [Theory]
    [InlineData("real a(2,3), b(3,2), c(3,2)|a = 1.0|b = 1.0|c = matmul ( a, b )", "C has 3 element(s) where MATMUL gives 2, in dimension 1 of the statement: the shapes do not agree.")]
    [InlineData("real a(2,3), x(3), y(4)|a = 1.0|x = 1.0|y = matmul ( a, x )", "Y has 4 element(s) where MATMUL gives 2, in dimension 1 of the statement: the shapes do not agree.")]
    public void Translate_WhenTheArrayStoredToHasAnotherShapeThanTheProduct_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }

    private string TranslateUnit()
    {
        _translation.Translate("direct.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();
        return File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "DIRECT.g.cs"));
    }
}
