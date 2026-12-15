using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Allocatable arrays kept between calls, by the attribute and by a SAVE
/// of everything, with their bounds and their values from one call to the
/// next; an allocatable array of text; and what ERRMSG= is given where an
/// ALLOCATE or a DEALLOCATE fails, cut short to a text too short for it.
/// The expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorAllocatableTests : IDisposable
{
    private const string Source =
        """
        subroutine allocs ( log )
           character*(*) log
           integer p, s, i
           real, allocatable :: a ( : )
           character*60 m
           character*10 short
           p = 24
           open ( p, file=log, status='new' )
           m = 'untouched'
           allocate ( a ( 3 ), stat=s, errmsg=m )
           write ( p, '(i5,1x,a)' ) s, m ( 1:43 )
           allocate ( a ( 3 ), errmsg=m, stat=s )
           write ( p, '(i5,1x,a)' ) s, m ( 1:43 )
           deallocate ( a, stat=s, errmsg=m )
           write ( p, '(i5,1x,a)' ) s, m ( 1:43 )
           deallocate ( a, stat=s, errmsg=m )
           write ( p, '(i5,1x,a)' ) s, m ( 1:43 )
           short = 'x'
           deallocate ( a, stat=s, errmsg=short )
           write ( p, '(i5,1x,a,a)' ) s, short, '|'
           do i = 1, 3
              call kept ( p )
              call saved ( p )
           end do
           close ( p )
        end subroutine allocs
        
        subroutine kept ( p )
           integer p
           integer, allocatable, save :: k ( : )
           character*3, allocatable :: t ( :, : )
           if ( .not. allocated ( k ) ) then
              allocate ( k ( 0:2 ) )
              k = (/ 7, 8, 9 /)
              write ( p, '(a)' ) 'allocated'
           else
              k = k + 1
           end if
           write ( p, '(3i3,2i3)' ) k, lbound ( k ), ubound ( k )
           allocate ( t ( 2, 2 ) )
           t ( 1, 1 ) = 'abc'
           t ( 2, 1 ) = 'de'
           t ( :, 2 ) = t ( :, 1 )
           write ( p, '(4a4,i3)' ) t, len ( t )
        end subroutine kept
        
        subroutine saved ( p )
           integer p, n
           double precision, allocatable :: w ( :, : )
           save
           data n / 0 /
           n = n + 1
           if ( n .eq. 1 ) allocate ( w ( 2, n + 1 ) )
           w ( 1, 1 ) = n
           write ( p, '(a,2i3,f5.1)' ) 'saved', shape ( w ), w ( 1, 1 )
        end subroutine saved
        """;

    private static readonly string[] Expected =
    [
        "    0 untouched                                  ",
        " 5014 Attempt to allocate an allocated object    ",
        "    0 Attempt to allocate an allocated object    ",
        "    1 Attempt to deallocate an unallocated object",
        "    1 Attempt to|",
        "allocated",
        "  7  8  9  0  2",
        " abc de  abc de   3",
        "saved  2  2  1.0",
        "  8  9 10  0  2",
        " abc de  abc de   3",
        "saved  2  2  2.0",
        "  9 10 11  0  2",
        " abc de  abc de   3",
        "saved  2  2  3.0",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAllocatableArraysAreKeptOrOfTextAndAFailureIsWorded_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("allocs.f90", Source, "ALLOCS");
        var kept = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "KEPT.g.cs"));

        // Assert
        lines.ShouldBe(Expected);

        // The kept array's record is among what the unit keeps, and the
        // other is given back as the routine is left.
        kept.ShouldContain("FortranArrayDescriptor.GetKeptAllocatable<int>(_state + 0, 1, 4)");
        kept.ShouldContain("FortranArrayDescriptor.InitializeAllocatable<byte>(&t_storage, 2, 3)");
        kept.ShouldContain("_context.ReleaseArray(t_array);");
        kept.ShouldNotContain("_context.ReleaseArray(k_array);");
    }

    [Theory]
    [InlineData("allocate ( a ( 3 ), source = b )", "SOURCE= in ALLOCATE is of a later Fortran and is not translated yet; STAT= and ERRMSG= are.")]
    [InlineData("allocate ( a ( 3 ), stat = k, stat = k )", "STAT= is given twice in ALLOCATE.")]
    [InlineData("deallocate ( a, status = k )", "DEALLOCATE has no STATUS=; it takes STAT= and ERRMSG=.")]
    public void Translate_WhenAnAllocateIsGivenWhatItDoesNotTake_ShouldSayWhat(string statement, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", $"subroutine try|real, allocatable :: a ( : )|real b ( 3 )|integer k|{statement}|end subroutine try|".Replace('|', '\n'));

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
