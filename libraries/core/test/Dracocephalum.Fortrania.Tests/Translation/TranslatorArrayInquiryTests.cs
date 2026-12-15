using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Translation;

/// <summary>
/// What is asked of an array whole: whether an allocatable array is
/// allocated, and its size, its shape and its bounds, of arrays of bounds
/// known when translating, of one sized by an argument, of one whose size
/// is assumed, of an allocatable one, of a section and of an expression of
/// arrays, with the dimension given by its place, by its name, as a number
/// and as a variable. The expected lines are what the reference
/// compiler's program wrote.
/// </summary>
public sealed class TranslatorArrayInquiryTests : IDisposable
{
    private const string Source =
        """
        subroutine inq ( log )
           character*(*) log
           integer p
           real a ( 0:2, 4 ), e ( 3, -1:-2 )
           integer, allocatable :: k ( : ), m ( :, : )
           integer s ( 2 ), d, n
           p = 24
           open ( p, file=log, status='new' )
           write ( p, '(a,l2)' ) 'before', allocated ( k )
           allocate ( k ( -2:2 ), m ( 3, 0:5 ) )
           write ( p, '(a,l2)' ) 'after', allocated ( k )
           write ( p, '(6i3)' ) size ( a ), size ( a, 2 ), lbound ( a, 1 ), ubound ( a, 1 ), shape ( a )
           write ( p, '(6i3)' ) size ( e ), size ( e, 2 ), lbound ( e, 2 ), ubound ( e, 2 ), shape ( e )
           write ( p, '(6i4)' ) size ( k ), lbound ( k ), ubound ( k ), size ( m ), shape ( m )
           s = shape ( m )
           write ( p, '(2i3)' ) s
           s = lbound ( m )
           write ( p, '(2i3)' ) s
           write ( p, '(3i3)' ) size ( a ( 1:2, 2:4 ) ), size ( a ( :, 1:4:2 ), dim=2 ), ubound ( a ( 1, 2:3 ), 1 )
           do d = 1, 2
              write ( p, '(4i3)' ) size ( m, d ), lbound ( m, d ), ubound ( m, dim=d ), size ( e, d )
           end do
           n = 3
           call bounds ( p, a, n )
           deallocate ( k )
           if ( .not. allocated ( k ) ) write ( p, '(a)' ) 'gone'
           write ( p, '(i3)' ) size ( a + 1.0 )
           close ( p )
        end subroutine inq
        
        subroutine bounds ( p, b, n )
           integer p, n
           real b ( n, * ), c ( 2:n )
           write ( p, '(3i3)' ) size ( b, 1 ), lbound ( b, 2 ), ubound ( c, 1 )
           write ( p, '(3i3)' ) size ( c ), lbound ( c ), ubound ( c )
        end subroutine bounds
        """;

    private static readonly string[] Expected =
    [
        "before F",
        "after T",
        " 12  4  0  2  3  4",
        "  0  0  1  0  3  0",
        "   5  -2   2  18   3   6",
        "  3  6",
        "  1  0",
        "  6  2  2",
        "  3  1  3  3",
        "  6  0  5  0",
        "  3  1  3",
        "  2  2  3",
        "gone",
        " 12",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAnArrayIsAskedItsSizeAndBounds_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("inq.f90", Source, "INQ");
        var written = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "INQ.g.cs"));

        // Assert
        lines.ShouldBe(Expected);

        // Bounds known when translating are a number, an allocatable
        // array is allocated while it has an address, and a dimension
        // known only as the program runs chooses among the bounds.
        written.ShouldContain("_io.Write(12);");
        written.ShouldContain("_io.Write(k != null);");
        written.ShouldContain("_io.Write((d == 1 ? 1 : m_lb2));");
    }

    [Theory]
    [InlineData("real a ( 3 )|print *, allocated ( a )", "ALLOCATED is asked of A, which is not an allocatable array.")]
    [InlineData("real a ( 3 )|print *, size ( a, 2 )", "SIZE is asked of dimension 2 of A, which has 1.")]
    [InlineData("real a ( 3 )|integer k|k = size ( a, kind = 4 )", "SIZE with KIND= is of a later Fortran and is not handled yet")]
    [InlineData("real a ( 3, 3 )|integer k|k = size ( a ( 1:2, : ), k )", "SIZE of a section or of an expression of arrays is asked of a dimension known only as the program runs, which is not handled yet")]
    public void Translate_WhenAnArrayIsAskedWhatCannotBeAnswered_ShouldSayWhy(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", $"subroutine try|{body}|end subroutine try|".Replace('|', '\n'));

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("real b ( 2, * )|print *, size ( b )", "the language gives no size to an array whose last dimension is *.")]
    [InlineData("real b ( 2, * )|print *, ubound ( b, 2 )", "UBOUND is asked of the last dimension of B, which is *, and the language gives it no upper bound.")]
    public void Translate_WhenAnArrayWhoseSizeIsAssumedIsAskedItsSize_ShouldSayTheLanguageGivesNone(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", $"subroutine try ( b )|{body}|end subroutine try|".Replace('|', '\n'));

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
