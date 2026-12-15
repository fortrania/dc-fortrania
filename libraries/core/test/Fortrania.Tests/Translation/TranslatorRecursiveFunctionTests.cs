using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Functions whose result RESULT names, with a type before RECURSIVE,
/// after it or none, and of text; those declared RECURSIVE call
/// themselves, once and twice in one expression. The expected lines are
/// what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorRecursiveFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine recs ( log )
           character*(*) log
           integer p, k
           integer fact, fib
           double precision sumto
           character*8 named
           p = 24
           open ( p, file=log, status='new' )
           write ( p, '(a,3i8)' ) 'fact', fact ( 1 ), fact ( 5 ), fact ( 10 )
           write ( p, '(a,6i4)' ) 'fib', ( fib ( k ), k = 1, 6 )
           write ( p, '(a,f8.1)' ) 'sum', sumto ( 4 )
           write ( p, '(2a)' ) 'named ', named ( 3 )
        
           close ( p )
        contains
        end subroutine recs
        
        recursive integer function fact ( n ) result ( r )
           integer n
           if ( n .le. 1 ) then
              r = 1
           else
              r = n * fact ( n - 1 )
           end if
        end function fact
        
        recursive function fib ( n ) result ( f )
           integer n, f
           if ( n .le. 2 ) then
              f = 1
           else
              f = fib ( n - 1 ) + fib ( n - 2 )
           end if
        end function fib
        
        double precision recursive function sumto ( n ) result ( total )
           integer n
           total = n
           if ( n .gt. 1 ) total = total + sumto ( n - 1 )
        end function sumto
        
        function named ( n ) result ( text )
           integer n
           character*8 text
           text = 'x'
           if ( n .gt. 0 ) text = 'abc'
        end function named
        """;

    private static readonly string[] Expected =
    [
        "fact       1     120 3628800",
        "fib   1   1   2   3   5   8",
        "sum    10.0",
        "named abc     ",
    ];

    private const string Saves =
        """
        subroutine saves ( log )
           character*(*) log
           integer p, depth, k
           p = 24
           open ( p, file=log, status='new' )
           k = depth ( 4, p )
           write ( p, '(a,i4)' ) 'depth', k
           k = depth ( 2, p )
           write ( p, '(a,i4)' ) 'again', k
           close ( p )
        end subroutine saves
        
        recursive integer function depth ( n, p ) result ( r )
           integer n, p, calls
           save calls
           data calls / 0 /
           calls = calls + 1
           if ( n .gt. 0 ) then
              r = depth ( n - 1, p ) + 1
           else
              r = 0
           end if
           calls = calls + 10
           write ( p, '(a,2i4)' ) 'level', n, calls
        end function depth
        """;

    private static readonly string[] SavesExpected =
    [
        "level   0  15",
        "level   1  25",
        "level   2  35",
        "level   3  45",
        "level   4  55",
        "depth   4",
        "level   0  68",
        "level   1  78",
        "level   2  88",
        "again   2",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFunctionsNameTheirResultAndCallThemselves_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("recs.f90", Source, "RECS");
        var fact = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "FACT.g.cs"));

        // Assert
        lines.ShouldBe(Expected);
        fact.ShouldContain("FACT(");
    }

    [Fact]
    public void Run_WhenARecursiveFunctionChangesAKeptVariableAroundCallingItself_ShouldSeeEveryCallsChange()
    {
        // Act: each level adds one before it calls itself and ten after,
        // so a kept variable held in a local and not written back around
        // the call would lose what the calls inside it added.
        var lines = _translation.Run("saves.f90", Saves, "SAVES");

        // Assert
        lines.ShouldBe(SavesExpected);
    }

    [Theory]
    [InlineData("function f ( n ) result ( r )|integer n, r|r = f ( n - 1 )|end function f", "F is invoked inside itself, and the function is not declared RECURSIVE.")]
    [InlineData("recursive function f ( n )|integer n, f|f = f ( n - 1 )|end function f", "F is invoked inside itself, and a RECURSIVE function calls itself only where RESULT names its result.")]
    [InlineData("function f ( n ) result ( n )|integer n|end function f", "RESULT names N, which is the function or one of its arguments.")]
    [InlineData("function f ( n ) result ( r )|integer n, r|r = 1|entry g ( n )|end function f", "ENTRY G stands in a function whose result RESULT names, which is not handled yet.")]
    public void Translate_WhenAFunctionNamesItsResultWrongly_ShouldSayWhy(string source, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
