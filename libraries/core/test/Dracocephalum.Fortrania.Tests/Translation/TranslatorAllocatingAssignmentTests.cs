using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Translation;

/// <summary>
/// An array assigned to an allocatable array whole, as Fortran 2003 has
/// it and the reference compiler follows: the array is allocated where it
/// is not, allocated again where its shape is another, and keeps its
/// bounds where the shapes agree; an array assigned whole gives its own
/// bounds, anything else bounds that begin at one. The expected lines are
/// what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorAllocatingAssignmentTests : IDisposable
{
    private const string Source =
        """
        subroutine allocs ( log )
           character*(*) log
           integer p, i
           real, allocatable :: ac ( :, : ), v ( : )
           real a ( 2, 3 ), w ( 0:4 )
           integer, allocatable :: lw ( : )
           p = 24
           open ( p, file=log, status='new' )
           do i = 1, 3
              a ( :, i ) = i
           end do
           ac = a
           write ( p, '(a,l2,2i3,6f5.1)' ) 'first', allocated ( ac ), shape ( ac ), ac
           ac = a ( :, 2:3 ) * 2.0
           write ( p, '(a,2i3,4f5.1)' ) 'again', shape ( ac ), ac
           ac = ac + 1.0
           write ( p, '(a,2i3,4f5.1)' ) 'same', shape ( ac ), ac
           allocate ( v ( 0:2 ) )
           v = (/ 1.0, 2.0, 3.0 /)
           write ( p, '(a,2i3,3f5.1)' ) 'kept', lbound ( v ), ubound ( v ), v
           v = (/ 4.0, 5.0 /)
           write ( p, '(a,2i3,2f5.1)' ) 'shorter', lbound ( v ), ubound ( v ), v
           w = 7.0
           allocate ( lw ( 0:0 ) )
           deallocate ( lw )
           v = w
           write ( p, '(a,3i3)' ) 'whole', lbound ( v ), ubound ( v ), size ( v )
           close ( p )
        end subroutine allocs
        """;

    private static readonly string[] Expected =
    [
        "first T  2  3  1.0  1.0  2.0  2.0  3.0  3.0",
        "again  2  2  4.0  4.0  6.0  6.0",
        "same  2  2  5.0  5.0  7.0  7.0",
        "kept  0  2  1.0  2.0  3.0",
        "shorter  1  2  4.0  5.0",
        "whole  0  4  5",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAnArrayIsAssignedToAnAllocatableArrayWhole_ShouldAllocateItAsTheReferenceCompilersProgramDoes()
    {
        // Act
        var lines = _translation.Run("allocs.f90", Source, "ALLOCS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("real, allocatable :: b ( : )|b = b ( 1:2 )", "What is assigned to the allocatable array B whole reads B in another shape, and may have it allocated again first; that is not handled yet.")]
    [InlineData("real, allocatable :: b ( : )|real c ( 0:3 )|b = c", "B is allocated by an assignment with the bounds of C, which do not begin at one, and no ALLOCATE gives it lower bounds; that is not handled yet.")]
    [InlineData("real, allocatable :: b ( :, : )|real c ( 3 )|b = c", "B has 2 dimension(s), and what is assigned to it has 1.")]
    public void Translate_WhenAnAssignmentThatAllocatesIsNotHandled_ShouldSayWhy(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", $"subroutine try|{body}|end subroutine try|".Replace('|', '\n'));

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
