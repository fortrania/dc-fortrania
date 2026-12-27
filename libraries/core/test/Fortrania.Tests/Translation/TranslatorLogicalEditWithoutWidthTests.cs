using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A logical value written and read under an <c>L</c> with no width, alone,
/// counted, in a group and beside one with a width: an extension the
/// reference compiler has, which takes the field as one column wide. The
/// expected lines are what its program wrote.
/// </summary>
public sealed class TranslatorLogicalEditWithoutWidthTests : IDisposable
{
    private const string Source =
        """
        subroutine widthless ( name )
          character(len=*) :: name
          logical :: a(3), b, c
          character(len=12) :: text
          a = (/ .true., .false., .true. /)
          open ( unit = 26, file = name, status = 'new' )
          write ( 26, '(a,l)' ) 'one:', a(1)
          write ( 26, '(a,l,a)' ) '[', a(2), ']'
          write ( 26, '(2x,i2,4x,3(1x,1l))' ) 7, a
          write ( 26, '(3l,a)' ) a, '|'
          write ( 26, '(l,l5,l)' ) a
          write ( 26, '(L,1X,L)' ) a(1), a(2)
          text = 'T  F'
          read ( text, '(l,2x,l)' ) b, c
          write ( 26, '(2l2)' ) b, c
          text = 'FT'
          read ( text, '(2l)' ) b, c
          write ( 26, '(2l2)' ) b, c
          close ( 26 )
        end subroutine widthless
        """;

    private static readonly string[] Expected =
    [
        "one:T",
        "[F]",
        "   7     T F T",
        "TFT|",
        "T    FT",
        "T F",
        " T F",
        " F T",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenALogicalEditHasNoWidth_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("widthless.f90", Source, "WIDTHLESS");

        // Assert
        lines.ShouldBe(Expected);
    }
}
