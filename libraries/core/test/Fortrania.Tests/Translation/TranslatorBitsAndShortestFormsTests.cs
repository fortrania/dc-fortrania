using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The descriptors of bits, <c>B</c>, <c>O</c> and <c>Z</c>, written and
/// read; <c>G</c> of no width for each type; and a group of a format
/// repeated without limit. The values each descriptor writes are in the
/// runtime's own tests, a case for each; here a program of them, as a
/// translation calls the runtime. The expected lines are what the
/// reference compiler's program wrote.
/// </summary>
public sealed class TranslatorBitsAndShortestFormsTests : IDisposable
{
    private const string Source =
        """
        subroutine fmt ( log )
          implicit none
          character*(*) log
          integer :: n, m, k, s
          integer(8) :: w
          real(8) :: x
          character(len=40) :: line
          open ( 26, file=log, status='new' )
          write ( 26, '(3(z8,1x),z8.8,1x,z0,1x,z0.4)' ) 255, -1, 0, 255, 255, 255
          write ( 26, '(o8,1x,o8.6,1x,o0,1x,b12,1x,b12.10,1x,b0)' ) 255, 255, -1, 255, 255, 5
          write ( 26, '(z16.16,1x,z8.8,1x,z0)' ) 1.5d0, 1.0, 2.0d0
          write ( 26, '(z20,1x,z0,1x,o0,1x,b0)' ) -1_8, 4294967296_8, 8_8, 3_8
          write ( 26, '(a,z4,a)' ) '[', 1048575, ']'
          write ( 26, '(a,g0,a,g0,a,g0,a,g0.5,a)' ) '[', 42, '|', -7, '|', 123456789012_8, '|', 9, ']'
          write ( 26, '(a,g0,a,g0,a,g0,a)' ) '[', .true., '|', 'text ', '|', .false., ']'
          write ( 26, '(a,g0,a,g0.4,a,g0,a)' ) '[', 1234.5678d0, '|', -0.000123456789d0, '|', 0.1, ']'
          write ( 26, '(*(g0,1x))' ) 1, 2.5d0, 'a', .true.
          write ( 26, '(*(i3,:,","))' ) 1, 2, 3
          write ( 26, '(a,*(i3))' ) 'n', 1, 2, 3
          line = '      FF 377 1010 ffffffff'
          read ( line, '(z8,1x,o3,1x,b4,1x,z8)' ) n, m, k, s
          write ( 26, '(4(i0,1x))' ) n, m, k, s
          line = 'FFFFFFFFFFFFFFFF  1 2 '
          read ( line, '(z16,bz,z6)' ) w, n
          write ( 26, '(i0,1x,i0)' ) w, n
          line = '12G'
          read ( line, '(z3)', iostat=s ) n
          write ( 26, '(a,l1)' ) 'bad digit ', s /= 0
          line = '1FFFFFFFF'
          read ( line, '(z9)', iostat=s ) n
          write ( 26, '(a,l1)' ) 'too many ', s /= 0
          x = 1.5d0
          write ( line, '(z2.5)', iostat=s ) 255
          write ( 26, '(a,l1)' ) 'fewer places ', s /= 0
          write ( 26, '(2z3,1x,3(o2))' ) 1, 2, 3, 4, 5
          close ( 26 )
        end subroutine fmt

        """;

    private static readonly string[] Expected =
    [
        "      FF FFFFFFFF        0 000000FF FF 00FF",
        "     377   000377 37777777777     11111111   0011111111 101",
        "3FF8000000000000 3F800000 4000000000000000",
        "    FFFFFFFFFFFFFFFF 100000000 10 11",
        "[****]",
        "[42|-7|123456789012|9]",
        "[T|text |F]",
        "[1234.5678000000000|-0.1235E-003|0.100000001]",
        "1 2.5000000000000000 a T",
        "  1,  2,  3",
        "n  1  2  3",
        "255 255 10 -1",
        "-1 4128",
        "bad digit T",
        "too many T",
        "fewer places T",
        "  1  2  3 4 5",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenBitsAndShortestFormsAreWrittenAndRead_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("fmt.f90", Source, "FMT");

        // Assert
        lines.ShouldBe(Expected);
    }
}
