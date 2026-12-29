using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A unit whose own names are close to the names the translator makes:
/// those of the locals it adds with the underscores at the other end, and
/// those that are another name of the unit's with what the translator
/// puts after one, for a text's length, a kept variable held in a local,
/// what a passed procedure belongs to and the bytes of an array sized at
/// the call. The expected lines are what the reference compiler's program
/// wrote.
/// </summary>
public sealed class TranslatorNameClashTests : IDisposable
{
    private const string Source =
        """
        subroutine clash ( log )
          implicit none
          character*(*) log
          integer, external :: twice
          open ( 27, file=log, status='new' )
          call work ( 'abc', 3, twice )
          call work ( 'abcde', 2, twice )
          close ( 27 )
        end subroutine clash

        integer function twice ( v )
          implicit none
          integer v
          twice = 2 * v
        end function twice

        subroutine work ( name, n, f )
          implicit none
          character*(*) name
          integer n
          integer, external :: f
          integer state_, text_, locals_, i1_, s1_, last1_, mark_
          integer name_len, kept_value, f_target, w_bytes, w_onstack
          integer i, total
          integer, save :: kept = 10
          real(8) w(n)
          character(len=8) buf
          state_ = 1
          text_ = 2
          locals_ = 3
          i1_ = 4
          s1_ = 5
          last1_ = 6
          mark_ = 7
          name_len = 8
          kept_value = 9
          f_target = 10
          w_bytes = 11
          w_onstack = 12
          kept = kept + 1
          buf = name // '!'
          total = 0
          do i = 1, n
            w(i) = i
            total = total + f ( i + 1 )
          end do
          write ( 27, '(a,1x,i0,1x,i0,1x,f4.1)' ) buf, len ( name ), kept, w(n)
          write ( 27, '(12(i0,1x))' ) state_, text_, locals_, i1_, s1_, last1_, mark_, name_len, kept_value, f_target, w_bytes, w_onstack
          write ( 27, '(i0)' ) total + n
        end subroutine work

        """;

    private static readonly string[] Expected =
    [
        "abc!     3 11  3.0",
        "1 2 3 4 5 6 7 8 9 10 11 12",
        "21",
        "abcde!   5 12  2.0",
        "1 2 3 4 5 6 7 8 9 10 11 12",
        "12",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAUnitHasNamesTheTranslatorWouldDerive_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("clash.f90", Source, "CLASH");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAUnitHasNamesTheTranslatorWouldDerive_ShouldKeepItsOwnAsWrittenAndGiveTheDerivedOnesANumber()
    {
        // Act
        _translation.Translate("clash.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: a local the translator adds begins with two underscores,
        // as no name of the unit's can, and the unit's are as written; and
        // a name the translator derives has a number after it where the
        // unit has the name without.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "WORK.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldContain("byte* __state = _state_WORK;");
        unit.ShouldContain("state_ = 1;");
        unit.ShouldContain("Arg(&__i1, i + 1)");
        unit.ShouldContain("i1_ = 4;");
        unit.ShouldContain("public void WORK(byte* name, int name_len2, int* n, delegate*<object, int*, int> f, object f_target2)");
        unit.ShouldContain("name_len = 8;");
        unit.ShouldContain("int kept_value2 = *kept;");
        unit.ShouldContain("kept_value = 9;");
        unit.ShouldContain("long w_bytes2 = ");
        unit.ShouldContain("w_bytes = 11;");
    }
}
