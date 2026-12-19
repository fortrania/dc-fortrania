using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The functions that give an array: MATMUL of two arrays of two dimensions,
/// of one and two, of sections, of expressions, of logicals, of complex
/// values and of integers; TRANSPOSE, of what MATMUL gives and of the
/// array stored to; RESHAPE of arrays, sections, expressions and arrays
/// written out, by a shape written out, asked of another array or held in
/// an array, of a longer array, and as the first value of a declared array;
/// and what each gives assigned, written, passed to a procedure, taken by
/// SUM and its like, and given to an allocatable array. The expected lines
/// are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorArrayFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine arrays ( log )
          implicit none
          character*(*) log
          integer, parameter :: m = 3, k = 4, n = 2
          real ( kind = 8 ), dimension ( m, 2 ) :: range = reshape ( (/ &
            0.0D+00, 10.0D+00, 5.0D+00, &
            1.0D+00, 11.0D+00, 15.0D+00 /), (/ m, 2 /) )
          integer, dimension ( 2, 3 ) :: t = reshape ( source = (/ 1, 2, 3, 4, 5, 6 /), shape = (/ 2, 3 /) )
          integer, parameter, dimension ( 2, 2 ) :: p = reshape ( shape = (/ 2, 2 /), source = (/ 7, 8, 9, 10 /) )
          real ( kind = 8 ) :: a(m,k), b(k,n), c(m,n), x(k), y(m), z(n), at(k,m), sq(3,3)
          integer :: ia(2,3), ib(3,2), ic(2,2), i, j, v(6), g(2,3), dims(2), n2, n3
          logical :: la(2,2), lb(2,2), lc(2,2)
          complex :: ca(2,2), cb(2,2), cc(2,2)
          real :: r(2,3), s(3,2), e(2,2), big(10)
          real, allocatable :: q(:,:)
          open ( 26, file=log, status='new' )
          do j = 1, k
            do i = 1, m
              a(i,j) = real ( i - 2 * j, kind = 8 ) / 4.0D0
            end do
          end do
          do j = 1, n
            do i = 1, k
              b(i,j) = real ( 3 * i + j, kind = 8 ) / 2.0D0
            end do
          end do
          x = (/ 1.0D0, -2.0D0, 0.5D0, 4.0D0 /)
          c = matmul ( a, b )
          write ( 26, '(a,6f9.3)' ) 'c       ', c
          y = matmul ( a, x )
          write ( 26, '(a,3f9.3)' ) 'a x     ', y
          z = matmul ( x, b )
          write ( 26, '(a,2f9.3)' ) 'x b     ', z
          write ( 26, '(a,6f9.3)' ) 'written ', matmul ( a, b )
          write ( 26, '(a,2f9.3)' ) 'sum     ', sum ( matmul ( a, b ), dim = 1 )
          write ( 26, '(a,f9.3)' ) 'max     ', maxval ( abs ( matmul ( a, b ) ) )
          c = 2.0D0 * matmul ( a(1:m,1:k), b(1:k,1:n) ) + 1.0D0
          write ( 26, '(a,6f9.3)' ) 'expr    ', c
          c = matmul ( a(:,2:3), b(1:3:2,:) )
          write ( 26, '(a,6f9.3)' ) 'section ', c
          y = matmul ( a, matmul ( b, z ) )
          write ( 26, '(a,3f9.3)' ) 'nested  ', y
          at = transpose ( a )
          write ( 26, '(a,12f7.2)' ) 'trans   ', at
          y = matmul ( x, transpose ( a ) )
          write ( 26, '(a,3f9.3)' ) 'x at    ', y
          sq = reshape ( (/ 1.0D0, 2.0D0, 3.0D0, 4.0D0, 5.0D0, 6.0D0, 7.0D0, 8.0D0, 9.0D0 /), (/ 3, 3 /) )
          sq = transpose ( sq )
          write ( 26, '(a,9f5.1)' ) 'self    ', sq
          sq(1:2,1:2) = transpose ( sq(2:3,2:3) )
          write ( 26, '(a,9f5.1)' ) 'overlap ', sq
          ia = reshape ( (/ 1, 2, 3, 4, 5, 6 /), (/ 2, 3 /) )
          ib = transpose ( ia )
          ic = matmul ( ia, ib )
          write ( 26, '(a,4i5)' ) 'int     ', ic
          do i = 1, 6
            v(i) = 10 * i
          end do
          g = reshape ( v, (/ 2, 3 /) )
          write ( 26, '(a,6i4)' ) 'reshape ', g
          g = reshape ( v + 1, shape ( g ) )
          write ( 26, '(a,6i4)' ) 'shape   ', g
          r = reshape ( (/ 0.5, 1.5, 2.5, 3.5, 4.5, 5.5 /), (/ 2, 3 /) )
          s = reshape ( r, (/ 3, 2 /) )
          write ( 26, '(a,6f5.1)' ) 'r again ', s
          write ( 26, '(a,6i4)' ) 'list    ', reshape ( v(1:4), (/ 2, 2 /) )
          la = reshape ( (/ .true., .false., .true., .true. /), (/ 2, 2 /) )
          lb = reshape ( (/ .false., .true., .false., .false. /), (/ 2, 2 /) )
          lc = matmul ( la, lb )
          write ( 26, '(a,4l2)' ) 'logical ', lc
          ca = reshape ( (/ (1.0,2.0), (0.0,1.0), (2.0,-1.0), (1.0,1.0) /), (/ 2, 2 /) )
          cb = transpose ( ca )
          cc = matmul ( ca, cb )
          write ( 26, '(a,8f6.1)' ) 'complex ', cc
          call show ( matmul ( a, b ), m, n )
          call show ( transpose ( matmul ( a, b ) ), n, m )
          if ( sum ( matmul ( a, b ) ) < 0.0D0 ) write ( 26, '(a)' ) 'negative'
          write ( 26, '(a,6f6.1)' ) 'range   ', range
          write ( 26, '(a,6i3)' ) 't       ', t
          write ( 26, '(a,4i3)' ) 'p       ', p
          e = reshape ( (/ 1.0, 2.0, 3.0, 4.0 /), (/ 2, 2 /) )
          q = matmul ( e, e )
          write ( 26, '(a,2i3,4f6.1)' ) 'alloc   ', size ( q, 1 ), size ( q, 2 ), q
          q = transpose ( reshape ( (/ 1.0, 2.0, 3.0, 4.0, 5.0, 6.0 /), (/ 3, 2 /) ) )
          write ( 26, '(a,2i3,6f6.1)' ) 'realloc ', size ( q, 1 ), size ( q, 2 ), q
          n2 = 2
          n3 = 3
          do i = 1, 10
            big(i) = real ( i )
          end do
          write ( 26, '(a,6f6.1)' ) 'longer  ', reshape ( big, (/ n2, n3 /) )
          dims = (/ 3, 2 /)
          write ( 26, '(a,6f6.1)' ) 'dims    ', reshape ( big(2:7), dims )
          write ( 26, * ) transpose ( t )
          j = 0
          do i = 1, 2
            if ( any ( matmul ( e, e ) > 10.0 ) ) j = j + 1
          end do
          write ( 26, '(a,i3)' ) 'loop    ', j
          close ( 26 )
        end subroutine arrays
        subroutine show ( q, rows, cols )
          integer rows, cols
          real ( kind = 8 ) q(rows,cols)
          write ( 26, '(a,2i3,f9.3)' ) 'passed  ', rows, cols, q(rows,cols)
        end subroutine

        """;

    private static readonly string[] Expected =
    [
        "c         -20.750  -16.500  -12.250  -22.750  -18.000  -13.250",
        "a x        -6.375   -5.500   -4.625",
        "x b        23.500   25.250",
        "written   -20.750  -16.500  -12.250  -22.750  -18.000  -13.250",
        "sum       -49.500  -54.000",
        "max        22.750",
        "expr      -40.500  -32.000  -23.500  -44.500  -35.000  -25.500",
        "section    -7.750   -6.000   -4.250   -8.750   -6.750   -4.750",
        "nested  -1062.062 -842.250 -622.438",
        "trans     -0.25  -0.75  -1.25  -1.75   0.00  -0.50  -1.00  -1.50   0.25  -0.25  -0.75  -1.25",
        "x at       -6.375   -5.500   -4.625",
        "self      1.0  4.0  7.0  2.0  5.0  8.0  3.0  6.0  9.0",
        "overlap   5.0  6.0  7.0  8.0  9.0  8.0  3.0  6.0  9.0",
        "int        35   44   44   56",
        "reshape   10  20  30  40  50  60",
        "shape     11  21  31  41  51  61",
        "r again   0.5  1.5  2.5  3.5  4.5  5.5",
        "list      10  20  30  40",
        "logical  T T F F",
        "complex    0.0   0.0   1.0   2.0   1.0   2.0  -1.0   2.0",
        "passed    3  2  -13.250",
        "passed    2  3  -13.250",
        "negative",
        "range      0.0  10.0   5.0   1.0  11.0  15.0",
        "t         1  2  3  4  5  6",
        "p         7  8  9 10",
        "alloc     2  2   7.0  10.0  15.0  22.0",
        "realloc   2  3   1.0   4.0   2.0   5.0   3.0   6.0",
        "longer     1.0   2.0   3.0   4.0   5.0   6.0",
        "dims       2.0   3.0   4.0   5.0   6.0   7.0",
        "           1           3           5           2           4           6",
        "loop      2",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFunctionsThatGiveAnArrayAreTaken_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("arrays.f90", Source, "ARRAYS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAMatrixProductIsOfArraysWhoseRowsLieTogether_ShouldHaveTheKernelWorkItOut()
    {
        // Act
        _translation.Translate("arrays.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the kernel is given where the two lie and how far apart
        // their columns are, and where the product goes: the array stored
        // to where the product is all the statement stores, and else a
        // temporary array, which the statement reads at the place each
        // element lies.
        var unit = ToUnindented(File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "ARRAYS.g.cs")));
        unit.ShouldContain("_context.MultiplyMatrices(&a[0], 3, &b[0], 4, &c[0], 3, 2, 4);");
        unit.ShouldContain("_context.MultiplyMatrices(&a[0], 3, &b[0], 4, &t_20[0], 3, 2, 4);");
        unit.ShouldContain("c[i_21 + i_22 * 3 - 4] = 2.0 * t_20[(i_22 - 1) * 3 + i_21 - 1] + 1.0;");
    }

    [Fact]
    public void Translate_WhenAMatrixProductIsOfASectionWithAStep_ShouldWorkItOutAsLoops()
    {
        // Act
        _translation.Translate("arrays.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: every element starts from nothing and has the products
        // along the dimension the two share added in order, the rows
        // innermost so that the arrays are read as their elements lie.
        var unit = ToUnindented(File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "ARRAYS.g.cs")));
        unit.ShouldContain(ToUnindented(
            """
            for (i_27 = 1; i_27 <= 6; i_27 += 1)
            {
            t_26[i_27 - 1] = 0;
            }
            for (i_25 = 1; i_25 <= n; i_25 += 1)
            {
            for (i_24 = 2; i_24 <= 3; i_24 += 1)
            {
            for (i_23 = 1; i_23 <= m; i_23 += 1)
            {
            t_26[(i_25 - 1) * 3 + i_23 - 1] = t_26[(i_25 - 1) * 3 + i_23 - 1] + (a[i_23 + i_24 * 3 - 4] * b[1 + (i_24 - 2) * 2 + i_25 * 4 - 5]);
            }
            }
            }
            """));
    }

    [Theory]
    [InlineData("real a(2,2)|integer i|a = 1.0|i = size ( matmul ( a, a ), 1 )", "SIZE is asked of what MATMUL gives, which is not handled yet.")]
    [InlineData("real a(2,3), b(2,2)|a = 1.0|b = matmul ( a, a )", "MATMUL is given a MATRIX_A whose last dimension has another number of elements than the first of MATRIX_B.")]
    [InlineData("real a(3), b(3)|a = 1.0|b = matmul ( a, a )", "MATMUL is taken of two arrays of one or two dimensions, at least one of them of two.")]
    [InlineData("real a(4), b(4)|a = 1.0|b = transpose ( a )", "TRANSPOSE is taken of an array of two dimensions.")]
    [InlineData("character*2 t(2,2), u(2,2)|t = 'a'|u = transpose ( t )", "An array of text worked out in a statement is not handled yet.")]
    [InlineData("real a(4), b(2,2)|a = 1.0|b = reshape ( a, (/ 2, 2 /), pad = (/ 0.0 /) )", "RESHAPE given PAD= is not handled yet.")]
    [InlineData("real a(4), b(2,2)|a = 1.0|b = reshape ( a, (/ 2, 2 /), order = (/ 2, 1 /) )", "RESHAPE given ORDER= is not handled yet.")]
    [InlineData("real a(3), b(2,2)|a = 1.0|b = reshape ( a, (/ 2, 2 /) )", "RESHAPE is given fewer elements than its shape holds, and no PAD to fill the rest from.")]
    [InlineData("real a(4), b(2,2)|integer e(2,1)|a = 1.0|e = 2|b = reshape ( a, e )", "RESHAPE is given its shape as an array written out, or as an array of one dimension whose size is known when translating")]
    [InlineData("real :: q(2,2) = reshape ( (/ 1.0, 2.0, 3.0, 4.0 /), (/ 4 /) )", "Q has 2 dimension(s), and RESHAPE gives its first value 1.")]
    [InlineData("real :: q(2,2) = reshape ( (/ 1.0, 2.0, 3.0, 4.0 /), (/ 2, 2 /), order = (/ 2, 1 /) )", "Q is given its first value by RESHAPE with ORDER=, which is not handled yet.")]
    [InlineData("real a(2,2), b(2,2)|integer i|a = 1.0|i = 1|if ( i > 1 ) then|i = 2|else if ( any ( matmul ( a, a ) > 1.0 ) ) then|i = 3|end if", "The condition of an ELSE IF calls a function over arrays")]
    public void Translate_WhenAFunctionThatGivesAnArrayStandsWhereItIsNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }

    private static string ToUnindented(string text) =>
        string.Join('\n', text.ReplaceLineEndings("\n").Split('\n').Select(line => line.Trim()));
}
