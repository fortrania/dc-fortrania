using Dracocephalum.Fortrania.Analysis;
using Dracocephalum.Fortrania.Emit;
using Dracocephalum.Fortrania.Syntax;
using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Emit;

/// <summary>
/// Allocatable arrays of a routine: declared with a colon for each
/// dimension, given their bounds and their memory by <c>ALLOCATE</c>,
/// read and passed on as any array is, and given back by
/// <c>DEALLOCATE</c> or when the routine is left. The expected lines are
/// what the reference compiler's program printed, the numbers of a
/// failure among them.
/// </summary>
public class CSharpEmitterAllocatableTests
{
    private const string Source =
        """
              PROGRAM ALLOC
              INTEGER I
              DO 10 I = 1, 2
                 CALL WORK ( 3, 4 )
           10 CONTINUE
              CALL STATUS
              END
        
              SUBROUTINE WORK ( M, N )
              INTEGER M, N
              DOUBLE PRECISION, ALLOCATABLE :: A(:,:), V(:)
              INTEGER, DIMENSION(:), ALLOCATABLE :: K
              REAL, ALLOCATABLE :: Z(:)
              DOUBLE PRECISION TOTAL
              INTEGER I, J
              ALLOCATE ( A(M,N), V(0:N), K(-2:2) )
              ALLOCATE ( Z(0) )
              DO 20 J = 1, N
                 DO 10 I = 1, M
                    A(I,J) = 10 * I + J
           10    CONTINUE
                 V(J) = J
           20 CONTINUE
              V(0) = 100.0D0
              DO 30 I = -2, 2
                 K(I) = I * I
           30 CONTINUE
              CALL SUMUP ( A, M, M, N, TOTAL )
              PRINT '(A,F8.1,2F7.1,5I3)', 'work', TOTAL, V(0), V(N), K
              CALL SUMUP ( A(1,2), M, M, N - 1, TOTAL )
              PRINT '(A,F8.1)', 'from the second column', TOTAL
              DEALLOCATE ( V )
              ALLOCATE ( V(2*N) )
              V(2*N) = 7.0D0
              PRINT '(A,F5.1)', 'again', V(2*N)
              IF ( M .GT. 0 ) DEALLOCATE ( K )
              END
        
              SUBROUTINE SUMUP ( A, LDA, M, N, TOTAL )
              INTEGER LDA, M, N, I, J
              DOUBLE PRECISION A(LDA,*), TOTAL
              TOTAL = 0.0D0
              DO 20 J = 1, N
                 DO 10 I = 1, M
                    TOTAL = TOTAL + A(I,J)
           10    CONTINUE
           20 CONTINUE
              END
        
              SUBROUTINE STATUS
              INTEGER, ALLOCATABLE :: P(:), Q(:)
              INTEGER S
              ALLOCATE ( P(5), STAT = S )
              PRINT '(A,I6)', 'first', S
              ALLOCATE ( P(5), STAT = S )
              PRINT '(A,I6)', 'twice', S
              ALLOCATE ( Q(3), P(2), STAT = S )
              PRINT '(A,I6)', 'one of two', S
              DEALLOCATE ( P, STAT = S )
              PRINT '(A,I6)', 'given back', S
              DEALLOCATE ( P, STAT = S )
              PRINT '(A,I6)', 'not there', S
              END
        """;

    private static readonly string[] Expected =
    [
        "work   270.0  100.0    4.0  4  1  0  1  4",
        "from the second column   207.0",
        "again  7.0",
        "work   270.0  100.0    4.0  4  1  0  1  4",
        "from the second column   207.0",
        "again  7.0",
        "first     0",
        "twice  5014",
        "one of two  5014",
        "given back     0",
        "not there     1",
        "left 0",
    ];

    private const string Driver =
        """
            public static string Run()
            {
                using var output = new System.IO.StringWriter();
                using var context = new FortranContext(new FortranContextOptions(), FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
                context.IO.Output = output;
                context.IO.NewLine = "~";
                context.GetOrCreate<Library>().ALLOC();
                return output.ToString() + "left " + context.Heap.GetBytes(FortranHeapUsage.Allocated);
            }
        """;

    [Fact]
    public void Run_WhenRoutinesHaveAllocatableArrays_ShouldPrintWhatTheReferenceCompilersProgramPrintsAndLeaveNothingAllocated()
    {
        // Arrange
        var program = TranslatedProgram.Compile(Source, Driver);

        // Act
        var lines = program.Run<string>("Run").Split('~', StringSplitOptions.RemoveEmptyEntries);

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Emit_WhenNoAllocateGivesALowerBound_ShouldWriteItAsOne()
    {
        // Arrange
        const string Plain = "      SUBROUTINE S ( N )|      INTEGER N|      REAL(KIND=4), ALLOCATABLE, DIMENSION(:,:) :: Z|      ALLOCATE ( Z(N,2) )|      Z(1,2) = 1.0|      END";

        // Act
        var file = TranslatedProgram.Translate(Plain.Replace('|', '\n'))[0];

        // Assert
        file.ShouldContain("FortranArray2D<float> z_storage = default;");
        file.ShouldContain("_context.AllocateArray(z_array, 1, *n, 1, 2);");
        file.ShouldContain("z[(2 - 1) * z_ub1] = 1F;");
        file.ShouldNotContain("z_lb1");
        file.ShouldContain("_context.ReleaseArray(z_array);");
    }

    [Theory]
    [InlineData("      REAL, ALLOCATABLE, SAVE :: Z(:)", "Z is an allocatable array that is saved, which is not translated yet.")]
    [InlineData("      CHARACTER*4, ALLOCATABLE :: Z(:)", "Z is an allocatable array of text, which is not translated yet.")]
    [InlineData("      REAL, ALLOCATABLE :: A(:)", "A is an allocatable array that is an argument, which is not translated yet.")]
    [InlineData("      REAL, ALLOCATABLE :: Z", "Z is declared ALLOCATABLE, and each dimension of such an array is a colon; one that is no array is not translated yet.")]
    [InlineData("      REAL, ALLOCATABLE :: Z(4)", "Z is declared ALLOCATABLE, and each dimension of such an array is a colon; one that is no array is not translated yet.")]
    [InlineData("      REAL Z(:)", "Z has a colon for a dimension and is not declared ALLOCATABLE; an array that takes its shape from elsewhere is not translated yet.")]
    [InlineData("      REAL, ALLOCATABLE :: Z(:)|      ALLOCATE ( Z(2,2) )", "Z has 1 dimension(s) and is allocated with 2.")]
    [InlineData("      REAL Z(4)|      ALLOCATE ( Z(4) )", "Z is allocated and is not declared an allocatable array.")]
    [InlineData("      REAL Z(4)|      DEALLOCATE ( Z )", "Z is deallocated and is not declared an allocatable array.")]
    public void Translate_WhenAnAllocatableArrayIsNotHandled_ShouldSayWhy(string body, string expected)
    {
        // Arrange
        var source = $"      SUBROUTINE S ( A )|{body}|      END".Replace('|', '\n');

        // Act & Assert
        Should.Throw<FortranAnalysisException>(() => TranslatedProgram.Translate(source)).Message.ShouldEndWith(expected);
    }

    [Theory]
    [InlineData("      ALLOCATE ( Z(4), ERRMSG = M )", "ERRMSG= in ALLOCATE is not translated yet; STAT= is.")]
    [InlineData("      ALLOCATE ( Z(*) )", "Each dimension of Z is given its greatest subscript where it is allocated.")]
    [InlineData("      ALLOCATE ( STAT = K )", "ALLOCATE names no array.")]
    public void Parse_WhenAnAllocateIsNotHandled_ShouldSayWhy(string statement, string expected)
    {
        // Arrange
        var source = $"      SUBROUTINE S|      REAL, ALLOCATABLE :: Z(:)|{statement}|      END".Replace('|', '\n');

        // Act & Assert
        Should.Throw<FortranSyntaxException>(() => TranslatedProgram.Translate(source)).Message.ShouldEndWith(expected);
    }

    [Fact]
    public void Emit_WhenAnAllocatableArrayIsKept_ShouldRefuseIt()
    {
        // Arrange
        const string Kept = "      SUBROUTINE S|      REAL, ALLOCATABLE :: Z(:)|      SAVE|      ALLOCATE ( Z(4) )|      Z(1) = 1.0|      END";

        // Act & Assert
        Should.Throw<FortranUnsupportedConstructException>(() => TranslatedProgram.Translate(Kept.Replace('|', '\n')))
            .Message.ShouldContain("an array whose size is not constant that is kept between calls");
    }
}
