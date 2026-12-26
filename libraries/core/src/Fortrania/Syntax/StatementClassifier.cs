namespace Fortrania.Syntax;

/// <summary>
/// Decides what kind of statement a tokenized statement is, which the parser
/// has to know before it can split any keyword off a name.
/// </summary>
/// <remarks>
/// It reads the statement's shape only and never its meaning: an assignment
/// and a statement function definition are both
/// <see cref="StatementKind.Assignment"/>, and telling them apart is left to
/// whoever knows what has been declared.
/// </remarks>
internal static class StatementClassifier
{
    private const string FunctionKeyword = "FUNCTION";

    // The words a type statement can start with. DOUBLEPRECISION comes before
    // any shorter word it could be confused with; none of the rest is a prefix
    // of another.
    private static readonly string[] TypeKeywords =
    [
        "DOUBLEPRECISION", "DOUBLECOMPLEX", "INTEGER", "REAL", "COMPLEX", "LOGICAL", "CHARACTER",
    ];

    // Keywords recognized by prefix alone, tried in order. No entry is a
    // prefix of a later one, so the order matters only for reading.
    // The keywords a block's name may follow as one word with them.
    private static readonly string[] WordsBeforeBlockName = ["ENDIF", "ENDDO", "ENDSELECT", "CASEDEFAULT", "ELSE"];

    private static readonly (string Keyword, StatementKind Kind)[] PrefixKeywords =
    [
        ("BLOCKDATA", StatementKind.BlockData),
        ("MODULE", StatementKind.Module),
        ("USE", StatementKind.Use),
        ("IMPLICIT", StatementKind.Implicit),
        ("PARAMETER", StatementKind.Parameter),
        ("DIMENSION", StatementKind.Dimension),
        ("COMMON", StatementKind.Common),
        ("EQUIVALENCE", StatementKind.Equivalence),
        ("EXTERNAL", StatementKind.External),
        ("INTRINSIC", StatementKind.Intrinsic),
        ("SAVE", StatementKind.Save),
        ("DATA", StatementKind.Data),
        ("INCLUDE", StatementKind.Include),
        ("PROGRAM", StatementKind.Program),
        ("RECURSIVESUBROUTINE", StatementKind.Subroutine),
        ("SUBROUTINE", StatementKind.Subroutine),
        (FunctionKeyword, StatementKind.Function),
        ("ENTRY", StatementKind.Entry),
        ("CALL", StatementKind.Call),
        ("RETURN", StatementKind.Return),
        ("STOP", StatementKind.Stop),
        ("PAUSE", StatementKind.Pause),
        ("GOTO", StatementKind.GoTo),
        ("ASSIGN", StatementKind.AssignLabel),
        ("ENDFILE", StatementKind.EndFile),
        ("READ", StatementKind.Read),
        ("WRITE", StatementKind.Write),
        ("PRINT", StatementKind.Print),
        ("ALLOCATE", StatementKind.Allocate),
        ("DEALLOCATE", StatementKind.Deallocate),
        ("OPEN", StatementKind.Open),
        ("CLOSE", StatementKind.Close),
        ("INQUIRE", StatementKind.Inquire),
        ("REWIND", StatementKind.Rewind),
        ("BACKSPACE", StatementKind.Backspace),
        ("FORMAT", StatementKind.Format),
    ];

    /// <summary>Decides what kind of statement <paramref name="statement"/> is.</summary>
    /// <param name="statement">A tokenized statement.</param>
    /// <param name="startsProgramUnit">
    /// Whether this is the first statement of a program unit. Only there can
    /// <c>INTEGER FUNCTION F(X)</c> be a function statement; anywhere else the
    /// same text declares an array.
    /// </param>
    /// <returns>The kind of the statement.</returns>
    /// <exception cref="FortranSyntaxException">The statement is neither an assignment nor starts with a known keyword.</exception>
    public static StatementKind Classify(TokenizedStatement statement, bool startsProgramUnit)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var tokens = statement.Tokens;
        if (tokens.Count == 0)
        {
            return StatementKind.Empty;
        }

        // Two colons side by side outside every parenthesis are a
        // declaration of Fortran 90, which may give a constant its value
        // with an equals sign and is no assignment for that.
        var isDeclaration = HasDoubleColon(statement);

        // An equals sign outside every parenthesis settles most statements:
        // only an assignment, a DO, and a logical IF that holds an assignment
        // can have one.
        var assign = isDeclaration ? -1 : FindAtDepthZero(tokens, TokenKind.Assign, 0);
        if (assign >= 0)
        {
            if (StartsWithIfCondition(statement, out var afterCondition) && tokens[afterCondition].Kind is not (TokenKind.Assign or TokenKind.LeftParenthesis))
            {
                return StatementKind.LogicalIf;
            }

            // A WHERE that holds its assignment, told from an assignment
            // to an array of that name as a logical IF is.
            if (StartsWithCondition(statement, "WHERE", out var afterMask) && tokens[afterMask].Kind is not (TokenKind.Assign or TokenKind.LeftParenthesis))
            {
                return StatementKind.WhereStatement;
            }

            if (FindAtDepthZero(tokens, TokenKind.Comma, assign + 1) < 0)
            {
                return StatementKind.Assignment;
            }

            if (statement.GetText(tokens[0]).StartsWith("DO", StringComparison.Ordinal))
            {
                return StatementKind.Do;
            }

            throw new FortranSyntaxException(statement.Source.Line, "A comma follows an assignment, and the statement is not a DO.");
        }

        if (tokens[0].Kind != TokenKind.Name)
        {
            throw new FortranSyntaxException(statement.Source.Line, "The statement starts with neither a name nor a keyword.");
        }

        return ClassifyKeywordStatement(statement, startsProgramUnit);
    }

    /// <summary>
    /// Tells whether a statement has two colons side by side outside
    /// parentheses, which the declarations of Fortran 90 put before the
    /// names they declare.
    /// </summary>
    /// <param name="statement">The statement.</param>
    /// <returns>Whether it has.</returns>
    public static bool HasDoubleColon(TokenizedStatement statement)
    {
        var depth = 0;
        for (var index = 0; index + 1 < statement.Tokens.Count; index++)
        {
            switch (statement.Tokens[index].Kind)
            {
                case TokenKind.LeftParenthesis:
                    depth++;
                    break;
                case TokenKind.RightParenthesis:
                    depth--;
                    break;
                case TokenKind.Colon when depth == 0 && statement.Tokens[index + 1].Kind == TokenKind.Colon:
                    return true;
            }
        }

        return false;
    }

    private static StatementKind ClassifyKeywordStatement(TokenizedStatement statement, bool startsProgramUnit)
    {
        var tokens = statement.Tokens;
        var first = statement.GetText(tokens[0]);
        var second = tokens.Count > 1 ? tokens[1].Kind : (TokenKind?)null;

        switch (first)
        {
            case "END":
                return StatementKind.End;
            case "ENDIF":
                return StatementKind.EndIf;
            case "ENDDO":
                return StatementKind.EndDo;

            // Each may name the loop it is of, and with the blanks gone
            // the name is one word with the keyword. A statement of one
            // word that begins so is nothing else.
            case var _ when tokens.Count == 1 && first.StartsWith("EXIT", StringComparison.Ordinal):
                return StatementKind.Exit;
            case var _ when tokens.Count == 1 && first.StartsWith("CYCLE", StringComparison.Ordinal):
                return StatementKind.Cycle;
            case "ENDSELECT":
                return StatementKind.EndSelect;
            case "ENDWHERE":
                return StatementKind.EndWhere;
            case "ELSEWHERE" when tokens.Count == 1 || (second == TokenKind.LeftParenthesis && FindClosingParenthesis(tokens, 1) == tokens.Count - 1):
                return StatementKind.ElseWhere;
            case "WHERE" when second == TokenKind.LeftParenthesis && FindClosingParenthesis(tokens, 1) == tokens.Count - 1:
                return StatementKind.WhereConstruct;

            // With anything after its mask it holds a statement, which
            // the parser has an assignment or refuses by name.
            case "WHERE" when StartsWithCondition(statement, "WHERE", out _):
                return StatementKind.WhereStatement;
            case "CONTAINS" when tokens.Count == 1:
                return StatementKind.Contains;
            case var _ when tokens.Count == 1 && first.StartsWith("ENDINTERFACE", StringComparison.Ordinal):
                return StatementKind.EndInterface;
            case var _ when tokens.Count == 1 && !startsProgramUnit && first.StartsWith("INTERFACE", StringComparison.Ordinal):
                return StatementKind.Interface;

            // Within a unit only: where a unit may start, the words open
            // a module, whatever its name.
            case var _ when !startsProgramUnit && first.StartsWith("MODULEPROCEDURE", StringComparison.Ordinal) && second is null or TokenKind.Comma or TokenKind.Colon:
                return StatementKind.ModuleProcedure;
            case "CASEDEFAULT":
                return StatementKind.Case;
            case "SELECTCASE" when second == TokenKind.LeftParenthesis:
                return StatementKind.SelectCase;
            case "CASE" when second == TokenKind.LeftParenthesis:
                return StatementKind.Case;
            case "ELSE":
                return StatementKind.Else;
            case "CONTINUE":
                return StatementKind.Continue;

            // END SUBROUTINE, END FUNCTION and END PROGRAM, with or without
            // the unit's name, which are not FORTRAN 77's and say what END
            // says.
            case var _ when tokens.Count == 1
                && (first.StartsWith("ENDSUBROUTINE", StringComparison.Ordinal)
                    || first.StartsWith("ENDFUNCTION", StringComparison.Ordinal)
                    || first.StartsWith("ENDPROGRAM", StringComparison.Ordinal)
                    || first.StartsWith("ENDMODULE", StringComparison.Ordinal)):
                return StatementKind.End;
            case "EXIT" when tokens.Count == 1:
                return StatementKind.Exit;
            case "CYCLE" when tokens.Count == 1:
                return StatementKind.Cycle;
            case "ELSEIF" when second == TokenKind.LeftParenthesis:
                return StatementKind.ElseIf;
            case "IF" when StartsWithIfCondition(statement, out var afterCondition):
                return ClassifyIf(statement, afterCondition);
        }

        if (startsProgramUnit && IsTypedFunction(statement))
        {
            return StatementKind.Function;
        }

        foreach (var keyword in TypeKeywords)
        {
            if (first.StartsWith(keyword, StringComparison.Ordinal))
            {
                return StatementKind.TypeDeclaration;
            }
        }

        foreach (var (keyword, kind) in PrefixKeywords)
        {
            if (first.StartsWith(keyword, StringComparison.Ordinal))
            {
                return kind;
            }
        }

        // RECURSIVE before FUNCTION, with a type between them or none.
        if (startsProgramUnit && first.StartsWith("RECURSIVE", StringComparison.Ordinal) && first.Contains(FunctionKeyword, StringComparison.Ordinal))
        {
            return StatementKind.Function;
        }

        // A DO with no control, of Fortran 90, has no equals sign either:
        // the word alone, or with the label of the statement it ends at,
        // which fixed form joins to the word. It is read as DO WHILE of a
        // condition that holds, which an EXIT leaves.
        var isBareDo = first is "DO" && (tokens.Count == 1 || (tokens.Count == 2 && second == TokenKind.IntegerLiteral));
        var isBareDoJoined = tokens.Count == 1 && first.Length > 2 && first.StartsWith("DO", StringComparison.Ordinal) && first[2..].IndexOfAnyExceptInRange('0', '9') < 0;
        if (isBareDo || isBareDoJoined)
        {
            return StatementKind.DoWhile;
        }

        // DO WHILE has no equals sign, so it arrives here; a label may sit
        // between the two words.
        if (first.StartsWith("DO", StringComparison.Ordinal) && first.EndsWith("WHILE", StringComparison.Ordinal) && second == TokenKind.LeftParenthesis)
        {
            return StatementKind.DoWhile;
        }

        throw new FortranSyntaxException(statement.Source.Line, $"'{first}' does not start any known statement.");
    }

    // What follows the condition of an IF decides which of the three it is.
    private static StatementKind ClassifyIf(TokenizedStatement statement, int afterCondition)
    {
        var tokens = statement.Tokens;
        var next = tokens[afterCondition];

        if (next.Kind == TokenKind.IntegerLiteral)
        {
            return StatementKind.ArithmeticIf;
        }

        var isThen = next.Kind == TokenKind.Name && afterCondition == tokens.Count - 1 && statement.GetText(next) is "THEN";
        return isThen ? StatementKind.BlockIf : StatementKind.LogicalIf;
    }

    // True for "IF ( ... ) something"; afterCondition is the index of the
    // first token past the closing parenthesis.
    private static bool StartsWithIfCondition(TokenizedStatement statement, out int afterCondition) =>
        StartsWithCondition(statement, "IF", out afterCondition);

    /// <summary>
    /// Takes off a statement the name of the block it is of, where it
    /// ends with one: <c>END IF NAME</c>, <c>END DO NAME</c>,
    /// <c>END SELECT NAME</c>, <c>ELSE NAME</c>,
    /// <c>ELSE IF ( condition ) THEN NAME</c>, <c>CASE ( values ) NAME</c>
    /// and <c>CASE DEFAULT NAME</c>. With the blanks gone the name is one
    /// word with the keyword before it, and no statement that begins and
    /// ends so is anything else.
    /// </summary>
    /// <param name="statement">The statement, which is given back without the name where it had one.</param>
    /// <returns>The name, or nothing where the statement ends with none.</returns>
    public static string? TakeBlockName(ref TokenizedStatement statement)
    {
        var tokens = statement.Tokens;
        var last = tokens[^1];
        if (tokens[0].Kind != TokenKind.Name || last.Kind != TokenKind.Name)
        {
            return null;
        }

        // How much of the last word is the keyword.
        var first = statement.GetText(tokens[0]);
        int kept;
        if (tokens.Count == 1)
        {
            var whole = first.ToString();
            var keyword = WordsBeforeBlockName.FirstOrDefault(word => whole.StartsWith(word, StringComparison.Ordinal));
            if (keyword is null || first.Length == keyword.Length || first is "ELSEWHERE")
            {
                return null;
            }

            kept = keyword.Length;
        }
        else if (tokens[1].Kind == TokenKind.LeftParenthesis && FindClosingParenthesis(tokens, 1) == tokens.Count - 2)
        {
            var word = statement.GetText(last);
            if (first is "CASE")
            {
                kept = 0;
            }
            else if (first is "IF" or "ELSEIF" && word.Length > 4 && word.StartsWith("THEN", StringComparison.Ordinal))
            {
                kept = 4;
            }
            else
            {
                return null;
            }
        }
        else
        {
            return null;
        }

        var name = statement.Text.Substring(last.Start + kept, last.Length - kept);
        statement = statement with
        {
            Tokens = kept == 0 ? [.. tokens.Take(tokens.Count - 1)] : [.. tokens.Take(tokens.Count - 1), last with { Length = kept }],
        };
        return name;
    }

    // The same for any word that is followed by a condition in parentheses.
    private static bool StartsWithCondition(TokenizedStatement statement, string keyword, out int afterCondition)
    {
        var tokens = statement.Tokens;
        afterCondition = -1;

        if (tokens.Count < 2 || tokens[0].Kind != TokenKind.Name || tokens[1].Kind != TokenKind.LeftParenthesis || !statement.GetText(tokens[0]).SequenceEqual(keyword))
        {
            return false;
        }

        var close = FindClosingParenthesis(tokens, 1);
        if (close < 0 || close + 1 >= tokens.Count)
        {
            return false;
        }

        afterCondition = close + 1;
        return true;
    }

    // "type [*length] FUNCTION name ( arguments )" and nothing after it.
    private static bool IsTypedFunction(TokenizedStatement statement)
    {
        var tokens = statement.Tokens;
        var rest = statement.GetText(tokens[0]);
        var nameIndex = 0;

        var type = Array.Find(TypeKeywords, keyword => statement.GetText(tokens[0]).StartsWith(keyword, StringComparison.Ordinal));
        if (type is null)
        {
            return false;
        }

        rest = rest[type.Length..];

        // A type may come before RECURSIVE as well as after it.
        if (rest.StartsWith("RECURSIVE", StringComparison.Ordinal))
        {
            rest = rest["RECURSIVE".Length..];
        }

        // With a length, "REAL*8 FUNCTION F" lexes as REAL, *, 8, FUNCTIONF;
        // with a kind, "REAL(WP) FUNCTION F", as REAL, the kind in its
        // parentheses, FUNCTIONF.
        if (rest.IsEmpty)
        {
            if (tokens.Count < 4 || tokens[1].Kind is not (TokenKind.Star or TokenKind.LeftParenthesis))
            {
                return false;
            }

            nameIndex = tokens[1].Kind == TokenKind.LeftParenthesis
                ? FindClosingParenthesis(tokens, 1) + 1
                : tokens[2].Kind == TokenKind.LeftParenthesis ? FindClosingParenthesis(tokens, 2) + 1 : 3;
            if (nameIndex <= 0 || nameIndex >= tokens.Count || tokens[nameIndex].Kind != TokenKind.Name)
            {
                return false;
            }

            rest = statement.GetText(tokens[nameIndex]);
        }

        // The arguments end the statement, or RESULT and its name do.
        var last = tokens.Count >= 4
            && tokens[^4].Kind == TokenKind.Name && statement.GetText(tokens[^4]) is "RESULT"
            && tokens[^3].Kind == TokenKind.LeftParenthesis && tokens[^1].Kind == TokenKind.RightParenthesis
                ? tokens.Count - 5
                : tokens.Count - 1;
        return rest.Length > FunctionKeyword.Length
            && rest.StartsWith(FunctionKeyword, StringComparison.Ordinal)
            && nameIndex + 1 < tokens.Count
            && tokens[nameIndex + 1].Kind == TokenKind.LeftParenthesis
            && FindClosingParenthesis(tokens, nameIndex + 1) == last;
    }

    private static int FindAtDepthZero(IReadOnlyList<Token> tokens, TokenKind kind, int from)
    {
        var depth = 0;
        for (var index = 0; index < tokens.Count; index++)
        {
            var current = tokens[index].Kind;
            if (current == TokenKind.LeftParenthesis)
            {
                depth++;
            }
            else if (current == TokenKind.RightParenthesis)
            {
                depth--;
            }
            else if (current == kind && depth == 0 && index >= from)
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindClosingParenthesis(IReadOnlyList<Token> tokens, int open)
    {
        var depth = 0;
        for (var index = open; index < tokens.Count; index++)
        {
            if (tokens[index].Kind == TokenKind.LeftParenthesis)
            {
                depth++;
            }
            else if (tokens[index].Kind == TokenKind.RightParenthesis && --depth == 0)
            {
                return index;
            }
        }

        return -1;
    }
}
