using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Named constants that are arrays: of text, of a length taken from their
/// values, of numbers of each type, of more than one dimension by
/// <c>RESHAPE</c>, with a lower bound, given one value for every element;
/// read by element, written whole and passed to a procedure. Their elements
/// are the assembly's: text in the library's block of character constants,
/// under a name every element is written above, and numbers in a span the
/// class gives. The expected lines are what the reference compiler's
/// program wrote.
/// </summary>
public sealed class TranslatorConstantArrayTests : IDisposable
{
    private const string Source =
        """
        subroutine tables ( log )
           character*(*) log
           character ( len = 9 ), parameter, dimension(12) :: month = (/ &
              'January  ', 'February ', 'March    ', 'April    ', &
              'May      ', 'June     ', 'July     ', 'August   ', &
              'September', 'October  ', 'November ', 'December ' /)
           character ( len = * ), parameter :: pair(2) = (/ 'ab', 'cd' /)
           real ( kind = 8 ), parameter :: weight(3) = (/ 0.5D+00, 1.25D+00, -3.0D+00 /)
           integer, parameter :: grid(2,3) = reshape ( (/ 11, 21, 12, 22, 13, 23 /), (/ 2, 3 /) )
           integer, parameter, dimension(0:4) :: square = (/ 0, 1, 4, 9, 16 /)
           complex, parameter :: root(2) = (/ (1.0, 2.0), (3.0, -4.0) /)
           logical, parameter :: odd(3) = (/ .true., .false., .true. /)
           real, parameter :: same(4) = 2.5
           integer i
           open ( 26, file=log, status='new' )
           do i = 1, 12, 5
              write ( 26, '(a,a,a)' ) '[', month(i), ']'
           end do
           write ( 26, '(a)' ) month(7)(1:4) // '!'
           write ( 26, '(2a)' ) pair
           write ( 26, '(3f8.3)' ) weight
           write ( 26, '(6i4)' ) grid
           write ( 26, '(2i4)' ) grid(2,3), square(3)
           write ( 26, '(4f6.2)' ) root
           write ( 26, '(3l2)' ) odd
           write ( 26, '(4f6.2)' ) same
           call total ( weight, 3, 26 )
           call first ( month, 26 )
           close ( 26 )
        end subroutine tables

        subroutine total ( x, n, unit )
           integer n, unit
           real ( kind = 8 ) x(n)
           write ( unit, '(a,f8.3)' ) 'total', x(1) + x(2) + x(3)
        end subroutine total

        subroutine first ( names, unit )
           integer unit
           character ( len = 9 ) names(3)
           write ( unit, '(3(a,1x))' ) names
        end subroutine first

        """;

    private static readonly string[] Expected =
    [
        "[January  ]",
        "[June     ]",
        "[November ]",
        "July!",
        "abcd",
        "   0.500   1.250  -3.000",
        "  11  21  12  22  13  23",
        "  23   9",
        "  1.00  2.00  3.00 -4.00",
        " T F T",
        "  2.50  2.50  2.50  2.50",
        "total  -1.250",
        "January   February  March    ",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenNamedConstantsAreArrays_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("tables.f90", Source, "TABLES");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Run_WhenCharacterConstantsAreWrittenWhereTheyAreUsed_ShouldWriteTheSame()
    {
        // Arrange
        _translation.Emit.TextConstantPooling = TranslationOptions.TextConstantPooling.Disabled;

        // Act
        var lines = _translation.Run("tables.f90", Source, "TABLES");

        // Assert
        lines.ShouldBe(Expected);
        Read("TABLES.g.cs").ShouldContain("byte* month = AddrOf(\"January  February March    ");
    }

    [Fact]
    public void Translate_WhenAConstantArrayIsOfText_ShouldReachItByANameItsEveryElementIsWrittenAbove()
    {
        // Act
        _translation.Translate("tables.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert
        Read("TABLES.g.cs").ShouldContain("byte* month = __text + _MONTH_of_TABLES;");
        var block = Read("Core.Text.g.cs");
        block.ShouldContain(
            """
                // MONTH(12) of TABLES, 12 elements of 9 characters:
                //    (1) "January  "
                //    (2) "February "
            """.ReplaceLineEndings("\n"));
        block.ShouldContain("//   (12) \"December \"\n    private const int _MONTH_of_TABLES = ");
        block.ShouldContain("// PAIR(2) of TABLES, 2 elements of 2 characters:");
    }

    [Fact]
    public void Translate_WhenAConstantArrayIsOfNumbers_ShouldGiveItAsASpanOfTheClassAColumnToALine()
    {
        // Act
        _translation.Translate("tables.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert
        var unit = Read("TABLES.g.cs");
        unit.ShouldContain(
            """
                // GRID(2,3) of TABLES, 6 elements, a column to a line.
                private static ReadOnlySpan<int> _GRID_of_TABLES =>
                [
                    11, 21,
                    12, 22,
                    13, 23,
                ];
            """.ReplaceLineEndings("\n"));
        unit.ShouldContain("// SQUARE(0:4) of TABLES, 5 elements.");
        unit.ShouldContain("// ROOT(2) of TABLES, 2 elements, each its real part and then its imaginary.");
        unit.ShouldContain("double* weight = AddrOf(_WEIGHT_of_TABLES);");
        unit.ShouldContain("FortranComplex* root = (FortranComplex*)AddrOf(_ROOT_of_TABLES);");
        unit.ShouldContain("int* odd = AddrOf(_ODD_of_TABLES);");
    }

    [Theory]
    [InlineData("integer, parameter :: a(3) = (/ 1, 2, 3 /)\na(2) = 5", "A is assigned to, and it is a named constant.")]
    [InlineData("integer, parameter :: a(3) = (/ 1, 2, 3 /)\ndata a / 3*0 /", "A is given a value by DATA, and it is a named constant.")]
    [InlineData("integer b(3)\ninteger, parameter :: a(3) = (/ 1, 2, 3 /)\nequivalence ( a, b )", "A shares its storage by EQUIVALENCE, and it is a named constant.")]
    [InlineData("integer, parameter :: a(2,2) = (/ 1, 2, 3, 4 /)", "A has 2 dimensions, and its value is an array of one: RESHAPE gives it their shape.")]
    [InlineData("integer, parameter :: a(2,2) = reshape ( (/ 1, 2, 3, 4 /), (/ 4, 1 /) )", "The shape RESHAPE gives the value of A is not the array's own.")]
    [InlineData("integer, parameter :: a(3) = (/ 1, 2 /)", "A has 3 elements, and its value gives 2.")]
    [InlineData("character ( len = * ), parameter :: a(2) = (/ 'a', 'bc' /)", "The values of A are of different lengths, and an array's elements are of one.")]
    [InlineData("integer n\ninteger, parameter :: a(2) = (/ n, 1 /)", "The value of A is not a constant expression")]
    public void Translate_WhenAConstantArrayIsGivenAValueOrAShapeOtherwise_ShouldRefuseItAsTheReferenceCompilerDoes(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", $"subroutine s\n{body}\nprint *, a\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void Translate_WhenAModuleHasAConstantArray_ShouldRefuseItByName()
    {
        // Act
        var result = _translation.Translate("tabs.f90", "module tabs\ninteger, parameter :: primes(4) = (/ 2, 3, 5, 7 /)\nend module tabs\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(
            "PRIMES of the module TABS is a named constant that is an array, which a module does not hold yet.", StringComparison.Ordinal));
    }

    private string Read(string file) =>
        File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", file)).ReplaceLineEndings("\n");
}
