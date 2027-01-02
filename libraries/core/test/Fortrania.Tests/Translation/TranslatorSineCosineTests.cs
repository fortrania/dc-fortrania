using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The sine and the cosine in double precision, SIN and COS and their
/// specific names: of one number, over a section, and passed to a
/// procedure; and the sine, the cosine and the tangent in single
/// precision. The results are written as their bits, and the expected
/// lines are the numbers rounded correctly, as the routines the runtime's
/// are ported from wrote them. Three of the numbers are ones whose sine or
/// cosine a system's own library was seen to round the other way, so that
/// a translation which took that library's would write other lines there.
/// </summary>
public sealed class TranslatorSineCosineTests : IDisposable
{
    private const string Source =
        """
        subroutine apply ( f, x, r )
          implicit none
          double precision f, x, r
          external f
          r = f ( x )
        end subroutine apply

        subroutine sines ( log )
          implicit none
          character*(*) log
          double precision x(6), y(3), r
          intrinsic dsin, dcos
          integer i
          open ( 26, file=log, status='new' )
          x = (/ 0.0d0, 0.5d0, -96.5d0, -97.8125d0, -95.1875d0, 1.0d22 /)
          do i = 1, 6
            write ( 26, '(z16.16,1x,z16.16)' ) sin ( x(i) ), cos ( x(i) )
          end do
          write ( 26, '(z16.16,1x,z16.16)' ) dsin ( x(3) ), dcos ( x(3) )
          y = sin ( x(3:5) )
          write ( 26, '(3(z16.16,1x))' ) y
          y = cos ( x(5:3:-1) )
          write ( 26, '(3(z16.16,1x))' ) y
          call apply ( dsin, x(4), r )
          write ( 26, '(z16.16)' ) r
          call apply ( dcos, x(5), r )
          write ( 26, '(z16.16)' ) r
          close ( 26 )
        end subroutine sines
        """;

    private static readonly string[] Expected =
    [
        "0000000000000000 3FF0000000000000",
        "3FDEAEE8744B05F0 3FEC1528065B7D50",
        "BFE8DA88A685AE7C BFE428236AB41735",
        "3FDA47817135D3C5 BFED2D8A4B5EE46D",
        "BFE9D62A2DEBC4E4 3FE2E1649FAABFF3",
        "BFEB453AB76BF397 3FE0BE2CEF01C8F4",
        "BFE8DA88A685AE7C BFE428236AB41735",
        "BFE8DA88A685AE7C 3FDA47817135D3C5 BFE9D62A2DEBC4E4",
        "3FE2E1649FAABFF3 BFED2D8A4B5EE46D BFE428236AB41735",
        "3FDA47817135D3C5",
        "3FE2E1649FAABFF3",
    ];

    private const string SingleSource =
        """
        subroutine singles ( log )
          implicit none
          character*(*) log
          real x(5)
          integer i
          open ( 26, file=log, status='new' )
          x = (/ 0.0, 0.5, -96.5, 9830.398, 1.0e22 /)
          do i = 1, 5
            write ( 26, '(z8.8,1x,z8.8,1x,z8.8)' ) sin ( x(i) ), cos ( x(i) ), tan ( x(i) )
          end do
          close ( 26 )
        end subroutine singles
        """;

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAProgramTakesTheSineTheCosineAndTheTangentInSinglePrecision_ShouldWriteTheNumbersRoundedCorrectly()
    {
        // Act
        var lines = _translation.Run("singles.f90", SingleSource, "SINGLES");

        // Assert: the fourth number is one whose sine in double precision
        // is too near half way between two numbers of single precision
        // to round by.
        lines.ShouldBe(
        [
            "00000000 3F800000 00000000",
            "3EF57744 3F60A940 3F0BDA7B",
            "BF46D445 BF21411B 3F9DD379",
            "BEB1FA5D BF70090B 3EBDD0B4",
            "BF3BECC4 3F2DD6F7 BF8A5EFE",
        ]);
    }

    [Fact]
    public void Run_WhenAProgramTakesTheSineAndTheCosineInDoublePrecision_ShouldWriteTheNumbersRoundedCorrectly()
    {
        // Act
        var lines = _translation.Run("sines.f90", Source, "SINES");

        // Assert
        lines.ShouldBe(Expected);
    }
}
