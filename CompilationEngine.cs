using System.Xml;
namespace JackAnalyzer;

public class CompilationEngine
{
    private string _currentToken;
    private JackTokenizer _tokenizer;
    private VMWriter _vmWriter;
    private SymbolTable _classTable = new();
    private SymbolTable _subroutineTable = new();

    public CompilationEngine(string inputPath, string outputPath)
    {
        _tokenizer = new(inputPath);
        _currentToken = _tokenizer.Advance();

        outputPath = outputPath.Replace(".jack", ".vm");
        _vmWriter = new(outputPath);
    }

    public void CompileClass()
    {
        Process("class");
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            WriteNonIndexedIndentifier("class", "declared");
            TryAdvance();
        }

        Process("{");
        // classVarDec*
        while(_currentToken == "static" || _currentToken == "field")
        {
            CompileClassVarDec();
        }
        while(_currentToken == "constructor" ||
            _currentToken == "function" ||
            _currentToken == "method")
        {
            CompileSubRoutine();
        }
        Process("}");

        _vmWriter.Close();
    }

    private void CompileClassVarDec()
    {
        // static || field (already asserted at function call)
        Kind kind = _currentToken switch
        {
            "static" => Kind.STATIC,
            "field" => Kind.FIELD,
            _ => Kind.NONE // not possible
        };
        Process(_currentToken);
        //TryAdvance();

        //type
        string type;
        if (_currentToken != "int" &&
            _currentToken != "char" &&
            _currentToken != "boolean" &&
            _tokenizer.TokenType != TokenType.IDENTIFIER)
        {
            Process("syntax error: expected a type but found: "
                    + _currentToken);
        }
        type = _currentToken;
        Process(_currentToken);

        //varName
        string name;
        if (_tokenizer.TokenType != TokenType.IDENTIFIER)
        {
            Process("syntax error: expected an identifier but found: "
                    + _currentToken);
        }
        name = _currentToken;
        _classTable.Define(name, type, kind);

        WriteIdentifier(name, _classTable[name], "declared");

        TryAdvance();

        while (_currentToken == ",")
        {
            Process(",");
            //varName
            if (_tokenizer.TokenType != TokenType.IDENTIFIER)
            {
                Process("syntax error: expected an identifier but found: "
                        + _currentToken);
            }
            name = _currentToken;
            _classTable.Define(name, type, kind);

            WriteIdentifier(name, _classTable[name], "declared");

            TryAdvance();
        }

        Process(";");
    }

    private void CompileSubRoutine()
    {
        // constructor || function || method
        // (already asserted at function call)
        Process(_currentToken);

        // 'void' || type
        if (_currentToken == "void")
        {
            Process("void");
        } //type
        else if (_currentToken == "int" ||
            _currentToken == "char" ||
            _currentToken == "boolean")
        {
            Process(_tokenizer.Keyword);
        }
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            WriteNonIndexedIndentifier("class", "used");
            TryAdvance();
        }

        //subroutineName
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            WriteNonIndexedIndentifier("subroutine","declared");
            TryAdvance();
        }
        Process("(");
        CompileParameterList();
        Process(")");
        CompileSubroutineBody();
    }

    private void CompileParameterList()
    {
        if (_currentToken == ")") // empty parameter list
        {
            return;
        }

        //type
        if (_currentToken != "int" &&
            _currentToken != "char" &&
            _currentToken != "boolean" &&
            _tokenizer.TokenType != TokenType.IDENTIFIER)
        {
            Process("syntax error: expected a type but found: "
                    + _currentToken);
            return;
        }
        string type = _currentToken;
        Process(_currentToken);

        //varName
        string name;
        if (_tokenizer.TokenType != TokenType.IDENTIFIER)
        {
            Process("syntax error: expected an identifier but found: "
                    + _currentToken);
        }
        name = _currentToken;

        _subroutineTable.Define(name, type, Kind.ARG);

        WriteIdentifier(name, _subroutineTable[name], "declared");

        TryAdvance();

        //(',' type varName)*
        while (_currentToken == ",")
        {
            Process(",");
            //type
            if (_currentToken != "int" &&
                _currentToken != "char" &&
                _currentToken != "boolean" &&
                _tokenizer.TokenType != TokenType.IDENTIFIER)
            {
                Process("syntax error: expected a type but found: "
                        + _currentToken);
            }
            type = _currentToken;
            Process(_currentToken);

            if (_tokenizer.TokenType != TokenType.IDENTIFIER)
            {
                Process("syntax error: expected an identifier but found: "
                        + _currentToken);
            }
            name = _currentToken;

            _subroutineTable.Define(name, type, Kind.ARG);

            WriteIdentifier(name, _subroutineTable[name], "declared");

            TryAdvance();
        }
    }

    private void CompileSubroutineBody()
    {
        Process("{");
        while(_currentToken == "var")
        {
            CompileVarDec();
        }
        CompileStatements();
        Process("}");
    }

    private void CompileStatements()
    {
        bool isStatement = _currentToken switch
        {
            "let" or "if" or "while" or "do" or "return" => true,
            _=> false
        };
        while (isStatement)
        {
            switch (_currentToken)
            {
                case "let": CompileLetStatement(); break;
                case "if": CompileIfStatement(); break;
                case "while": CompileWhileStatement(); break;
                case "do": CompileDoStatement(); break;
                case "return": CompileReturnStatement(); break;
            }

            //redundant repetition but less weird than using a do statement
            isStatement = _currentToken switch
            {
                "let" or "if" or "while" or "do" or "return" => true,
                _=> false
            };
        }
        // WriteEndElement would write a short
        // end tag "<tag/>" if the list is empty
    }

    private void CompileLetStatement()
    {

        Process("let");
        if (_tokenizer.TokenType == TokenType.IDENTIFIER) // varName
        {
            Process(_tokenizer.Identifier);
        }

        // ('[' expression ']')?
        if (_currentToken == "[")
        {
            Process("[");
            CompileExpression(); // can of worms
            Process("]");
        }
        Process("=");
        CompileExpression();
        Process(";");

    }
    private void CompileIfStatement()
    {
        Process("if");
        Process("(");
        CompileExpression();
        Process(")");
        Process("{");
        CompileStatements();
        Process("}");

        if (_currentToken == "else") // ('else' '{' statements '}')?
        {
            Process(_currentToken);
            Process("{");
            CompileStatements();
            Process("}");
        }
    }

    private void CompileWhileStatement()
    {
        Process("while");
        Process("(");
        CompileExpression();
        Process(")");
        Process("{");
        CompileStatements();
        Process("}");
    }

    private void CompileDoStatement()
    {
        Process("do");
        LookAheadCase(); 
        Process(";");
    }

    private void CompileReturnStatement()
    {
        Process("return");
        if (_currentToken != ";")
        {
            CompileExpression();
        }
        Process(";");
    }

    private void CompileExpression()
    {
        CompileTerm();
        bool isOp = _currentToken switch
        {
            "+" or "-" or "*" or "/" or "&" or
            "|" or "<" or ">" or "=" => true,
            _=> false
        };
        while (isOp)
        {
            Process(_currentToken);
            CompileTerm();
            isOp = _currentToken switch
            {
                "+" or "-" or "*" or "/" or "&" or
                "|" or "<" or ">" or "=" => true,
                _=> false
            };
        }
    }

    private void CompileTerm()
    {

        if (_tokenizer.TokenType == TokenType.INT_CONST ||
            _tokenizer.TokenType == TokenType.STRING_CONST)
        {
            Process(_currentToken);
        }
        else if (_currentToken == "true" ||
                 _currentToken == "false"||
                 _currentToken == "null" ||
                 _currentToken == "this")
        {
            Process(_currentToken);
        }
        else if (_currentToken == "(")
        {
            Process("(");
            CompileExpression();
            Process(")");
        }
        else if (_currentToken == "-" || _currentToken == "~")
        {
            Process(_currentToken);
            CompileTerm();
        } 
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            LookAheadCase();
        }

    }

    /* lookahead case
        * there are 4 cases when the current token is an identifier:
        * 1. varName '[' ...
        * 2. subroutineName '(' ...
        * 3. (className | varName) '.' ...
        * 4. varName <anything else>
        * using the lookahead to determine which of these rules to call
    */
    private void LookAheadCase()
    {
        string lookAhead = _tokenizer.LookAhead();
        if (lookAhead == "[")
        {
            Process(_currentToken);
            Process("[");
            CompileExpression();
            Process("]");
        }
        else if (lookAhead == "(")
        {
            //Process(_currentToken); // subroutineName
            WriteNonIndexedIndentifier("subroutine", "used");
            TryAdvance();
            Process("(");
            CompileExpressionList();
            Process(")");
        }
        else if (lookAhead == ".")
        {
            Process(_currentToken); // className | varName
            Process(".");
            if (_tokenizer.TokenType == TokenType.IDENTIFIER)
            {
                WriteNonIndexedIndentifier("subroutine", "used");
                TryAdvance();
            }
            Process("(");
            CompileExpressionList();
            Process(")");
        }
        else // varName <anything else>
        {
            Process(_currentToken);
        }
    }

    private void CompileExpressionList()
    {

        if (_currentToken == ")") // unhappy path
        {
            return;
        }

        CompileExpression();
        while (_currentToken == ",")
        {
            Process(",");
            CompileExpression();
        }

    }
    private void CompileVarDec()
    {

        Process("var");
        //type
        if (_currentToken != "int" &&
            _currentToken != "char" &&
            _currentToken != "boolean" &&
            _tokenizer.TokenType != TokenType.IDENTIFIER)
        {
            Process("syntax error: expected a type but found: "
                    + _currentToken);
        }
        string type = _currentToken;
        Process(_currentToken);

        // varName
        if (_tokenizer.TokenType != TokenType.IDENTIFIER)
        {
            Process("syntax error: expected an identifier but found: "
                    + _currentToken);
        }
        string name = _currentToken;

        _subroutineTable.Define(name, type, Kind.VAR);

        WriteIdentifier(name, _subroutineTable[name], "declared");

        TryAdvance();

        while (_currentToken == ",")
        {
            Process(",");
            // varName
            if (_tokenizer.TokenType != TokenType.IDENTIFIER)
            {
                Process("syntax error: expected an identifier but found: "
                        + _currentToken);
            }
            name = _currentToken;

            _subroutineTable.Define(name, type, Kind.VAR);

            WriteIdentifier(name, _subroutineTable[name], "declared");
            TryAdvance();
        }
        Process(";");

    }

    private void Process(string str)
    {
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            // uses symbolTable.TryGetValue(value, out value), if fails
            Symbol symbol;
            if (_subroutineTable.TryGetEntry(str, out symbol))
            {
                WriteIdentifier(str, symbol, "used");
            }
            else if (_classTable.TryGetEntry(str, out symbol))
            {
                WriteIdentifier(str, symbol, "used");
            }
            else // can only be class category
            {
                WriteNonIndexedIndentifier("class", "used");
            }
        }
        else if (_currentToken == str)
            WriteElement(str);
        else
        {
            //throw new SyntaxErrorException(
            //    $"SYNTAX ERROR: ${_currentToken} is expected to be ${str}");
        }

        TryAdvance();
    }

    private void TryAdvance()
    {
        if (!_tokenizer.HasMoreTokens()) return;
        _currentToken = _tokenizer.Advance();
    }

    public void WriteElement(string token)
    {
        string xmlTag = _tokenizer.TokenType switch
        {
            TokenType.KEYWORD => "keyword",
            TokenType.SYMBOL => "symbol",
            TokenType.IDENTIFIER => "identifier",
            TokenType.INT_CONST => "integerConstant",
            TokenType.STRING_CONST => "stringConstant",
            _ => "TOKEN TYPE ERROR",
        };

    }

    private void WriteIdentifier(string name, Symbol symbol, string usage)
    {
    }

    private void WriteNonIndexedIndentifier(string category, string usage)
    {
    }
}