using System.ComponentModel;
using System.Data;
using System.Net;
namespace JackAnalyzer;

public class CompilationEngine
{
    private string _currentToken;
    private string _className;
    private int _labelCounter = 0;
    private JackTokenizer _tokenizer;
    private VMWriter _vmWriter;
    private SymbolTable _classTable = new();
    private SymbolTable _subroutineTable = new();

    public CompilationEngine(string inputPath, string outputPath)
    {
        _tokenizer = new(inputPath);
        _className = Path.GetFileNameWithoutExtension(inputPath);
        _currentToken = _tokenizer.Advance();

        outputPath = outputPath.Replace(".jack", ".vm");
        _vmWriter = new(outputPath);

    }

    public void CompileClass()
    {
        Process("class");
        Process(_currentToken);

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

        //type
        string type;
        type = _currentToken;
        Process(_currentToken);

        //varName
        string name;
        name = _currentToken;

        _classTable.Define(name, type, kind);

        Process(_currentToken);

        while (_currentToken == ",")
        {
            Process(",");
            //varName
            name = _currentToken;
            _classTable.Define(name, type, kind);

            Process(_currentToken);
        }

        Process(";");
    }

    private record SubroutineInfo
    (
        string Kind, string ReturnType, string Name
    );

    private void CompileSubRoutine()
    {
        _subroutineTable.Reset(); // pg. 291

        // constructor || function || method
        string subRoutineKind = _tokenizer.Keyword;
        Process(_tokenizer.Keyword);

        if (subRoutineKind == "method")
            _subroutineTable.Define("this", _className, Kind.ARG);

        // ('void' || type)
        string subroutineReturnType = _currentToken;
        Process(_currentToken);

        //subroutineName
        string subroutineName = _tokenizer.Identifier;
        Process(_tokenizer.Identifier);

        SubroutineInfo info =
            new(subRoutineKind, subroutineReturnType, subroutineName);

        Process("(");
        CompileParameterList();
        Process(")");
        // passing header info to write the header after var declaration
        CompileSubroutineBody(info);

    }

    private int CompileParameterList()
    {
        int parameterListLenght = 0;
        if (_currentToken == ")") // empty parameter list
        {
            return parameterListLenght;
        }

        //type
        string type = _currentToken;
        Process(_currentToken);

        //varName
        string name = _currentToken;
        Process(_currentToken);
        parameterListLenght++;

        _subroutineTable.Define(name, type, Kind.ARG);

        //(',' type varName)*
        while (_currentToken == ",")
        {
            Process(",");
            //type
            type = _currentToken;
            Process(_currentToken);

            name = _currentToken;
            Process(_currentToken);
            parameterListLenght++;

            _subroutineTable.Define(name, type, Kind.ARG);
        }
        return parameterListLenght;
    }

    private void CompileSubroutineBody(SubroutineInfo subroutineInfo)
    {
        Process("{");
        while(_currentToken == "var")
        {
            CompileVarDec();
        }

        string functionCommandName = $"{_className}.{subroutineInfo.Name}";
        int nVars = _subroutineTable.VarCount(Kind.VAR);
        _vmWriter.WriteFunction(functionCommandName, nVars);

        // aligns base memory of the object
        if (subroutineInfo.Kind == "method") 
        {
            _vmWriter.WritePush(Segment.ARGUMENT, 0);
            _vmWriter.WritePop(Segment.POINTER, 0);
        }

        if (subroutineInfo.Kind == "constructor")
        {
            int nFields = _classTable.VarCount(Kind.FIELD);
            _vmWriter.WritePush(Segment.CONSTANT, nFields);
            _vmWriter.WriteCall("Memory.alloc", 1);
            _vmWriter.WritePop(Segment.POINTER, 0);
        }

        CompileStatements();
        Process("}");

        if (subroutineInfo.ReturnType == "void")
        {
            _vmWriter.WritePush(Segment.CONSTANT, 0);
            _vmWriter.WriteReturn();
        }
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
    }

    private void CompileLetStatement()
    {

        Process("let");
        string varName = _tokenizer.Identifier;
        Process(_tokenizer.Identifier); // varName
        if (!TryFindVar(varName, out Symbol symbol))
        {
            throw new KeyNotFoundException($"{varName} does not exist");
        }

        // ('[' expression ']')?
        if (_currentToken == "[")
        {
            _vmWriter.WritePush(KindToSegment(symbol.Kind), symbol.Index);
            Process("[");
            CompileExpression(); // can of worms
            _vmWriter.WriteArithmetic(Command.add);
            Process("]");
            Process("=");
            CompileExpression();
            _vmWriter.WritePop(Segment.TEMP, 0);
            _vmWriter.WritePop(Segment.POINTER, 1);
            _vmWriter.WritePush(Segment.TEMP, 0);
            _vmWriter.WritePop(Segment.THAT, 0);
            Process(";");
        }
        else // non-array assignment case
        {
            Process("=");
            CompileExpression();
            Segment segment = KindToSegment(symbol.Kind);
            _vmWriter.WritePop(segment, symbol.Index);
            Process(";");
        }
    }

    private static Segment KindToSegment(Kind kind) => kind switch
    {
        Kind.ARG => Segment.ARGUMENT,
        Kind.FIELD => Segment.THIS,
        Kind.STATIC => Segment.STATIC,
        Kind.VAR => Segment.LOCAL,
        _ => throw new InvalidEnumArgumentException(
            $"Invalid Kind: {kind}")
    };

    private string GetNextLabel() => $"L{_labelCounter++}";
    private void CompileIfStatement()
    {
        Process("if");
        Process("(");
        CompileExpression();

        string labelFalse = GetNextLabel();
        _vmWriter.WriteArithmetic(Command.not);
        _vmWriter.WriteIf(labelFalse);

        Process(")");
        Process("{");
        CompileStatements();
        Process("}");

        string labelOut = GetNextLabel();
        _vmWriter.WriteGoto(labelOut);
        //TODO has to exist
        _vmWriter.WriteLabel(labelFalse); 
        if (_currentToken == "else") // ('else' '{' statements '}')?
        {
            Process(_tokenizer.Keyword);
            Process("{");
            CompileStatements();
            Process("}");
        }

        _vmWriter.WriteLabel(labelOut);
    }

    private void CompileWhileStatement()
    {
        Process("while");
        Process("(");

        string labelTrue = GetNextLabel();
        _vmWriter.WriteLabel(labelTrue);

        CompileExpression();

        string labelFalse = GetNextLabel();
        _vmWriter.WriteArithmetic(Command.not);
        _vmWriter.WriteIf(labelFalse);

        Process(")");
        Process("{");
        CompileStatements();

        _vmWriter.WriteGoto(labelTrue);

        Process("}");

        _vmWriter.WriteLabel(labelFalse);
    }

    private void CompileDoStatement()
    {
        Process("do");
        LookAheadCase(); 
        Process(";");
        _vmWriter.WritePop(Segment.TEMP, 0);
    }

    private void CompileReturnStatement()
    {
        Process("return");
        if (_currentToken != ";")
        {
            CompileExpression();
        }
        Process(";");
        _vmWriter.WriteReturn();
    }

    private void CompileExpression()
    {
        // term
        CompileTerm();

        // (op term)*;
        while (IsOperator(_currentToken))
        {
            string curOperator = _currentToken;
            Process(_currentToken);
            CompileTerm();
            // postfix write
            WriteOperation(curOperator);
        }
    }

    private static bool IsOperator(string token) => token switch
    {
        "+" or "-" or "*" or "/" or "&" or
        "|" or "<" or ">" or "=" => true,
        _=> false
    };

    // Takes care of OS classes for multiplication and division
    private void WriteOperation(string op)
    {
        if (op == "*")
        {
            _vmWriter.WriteCall("Math.multiply", 2);
        }
        else if (op == "/")
        {
            _vmWriter.WriteCall("Math.Divide", 2);
        }
        else
        {
            _vmWriter.WriteArithmetic(OpToCommand(op));
        }

    }

    // important: does not work for Command.neg as both share the same keyword
    private static Command OpToCommand(string op) => op switch
    {
        "+" => Command.add,
        "-" => Command.sub,
        "=" => Command.eq,
        ">" => Command.gt,
        "<" => Command.lt,
        "&" => Command.and,
        "|" => Command.or,
        _ => throw new InvalidEnumArgumentException(op)
    };

    private void CompileTerm()
    {
        if ( _tokenizer.TokenType == TokenType.STRING_CONST)
        {
            CompileString();
        }
        else if (_tokenizer.TokenType == TokenType.INT_CONST)
        {
            _vmWriter.WritePush(Segment.CONSTANT, _tokenizer.IntVal);
            Process(_currentToken);
        }
        else if (_currentToken == "false" || _currentToken == "null")
        {
            Process(_currentToken);
            _vmWriter.WritePush(Segment.CONSTANT, 0);
        }
        else if (_currentToken == "true")
        {
            Process(_currentToken);
            _vmWriter.WritePush(Segment.CONSTANT, 1);
            _vmWriter.WriteArithmetic(Command.neg);
        }
        else if (_currentToken == "this")
        {
            Process(_currentToken);
            _vmWriter.WritePush(Segment.POINTER, 0);
        }
        else if (_currentToken == "(")
        {
            Process("(");
            CompileExpression();
            Process(")");
        }
        else if (_currentToken == "-" || _currentToken == "~")
        {
            Command command
                    = (_currentToken == "-") ? Command.neg : Command.not;
            Process(_currentToken);
            CompileTerm();
            _vmWriter.WriteArithmetic(command);
        } 
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            LookAheadCase();
        }

    }

    /* lookahead case
        * there are 4 cases when the current token is an identifier:
        * 1. varName '[' ...
        * 2. method '(' ...
        * 3. (className | varName) '.' ...
        * 4. varName '<anything else>'
        * using the lookahead to determine which of these rules to call
    */
    private void LookAheadCase()
    {
        string lookAhead = _tokenizer.LookAhead();
        if (lookAhead == "[")
        {
            string identifier = _currentToken;
            if (!TryFindVar(identifier, out Symbol symbol))
            {
                throw new KeyNotFoundException(identifier);
            }
            _vmWriter.WritePush(KindToSegment(symbol.Kind), symbol.Index);
            Process(_currentToken);
            Process("[");
            CompileExpression(); 
            Process("]");
            // (arr + expression) at stack top
            _vmWriter.WriteArithmetic(Command.add);
            // make THAT point to (arr + expression)
            _vmWriter.WritePop(Segment.POINTER, 1);
            // and push the value pointed to!
            _vmWriter.WritePush(Segment.THAT, 0);
        }
        else if (lookAhead == "(") // current object method call
        {
            string subroutineName = _currentToken;
            Process(_currentToken); // subroutineName
            Process("(");
            int nArgs = CompileExpressionList();
            Process(")");
            // current object reference
            _vmWriter.WritePush(Segment.POINTER, 0);
            _vmWriter.WriteCall($"{_className}.{subroutineName}", nArgs + 1);
        }
        else if (lookAhead == ".")
        {
            string identifier = _currentToken;
            Process(_currentToken);
            if (TryFindVar(identifier, out Symbol symbol)) 
            { // varName case, method call
                Process(".");
                string methodName = _currentToken;
                Process(_currentToken); // methodName
                Process("(");
                int nArgs = CompileExpressionList();
                Process(")");
                _vmWriter.WritePush(KindToSegment(symbol.Kind), symbol.Index);
                _vmWriter.WriteCall($"{symbol.Type}.{methodName}", nArgs + 1);
            }
            else
            { // className case, constructor or function call
                Process(".");
                string subroutineName = _currentToken;
                Process(_currentToken); // subroutineName
                Process("(");
                int nArgs = CompileExpressionList();
                Process(")");
                _vmWriter.WriteCall($"{identifier}.{subroutineName}", nArgs);
            }
        }
        // varName <anything else>
        else if (TryFindVar(_currentToken, out Symbol symbol))
        {
            Process(_tokenizer.Identifier);
            Segment segment = KindToSegment(symbol.Kind);
            _vmWriter.WritePush(segment, symbol.Index);
        }
        else // variable not found
        {
            Process(_currentToken);
        }
    }

    private int CompileExpressionList()
    {
        int numberOfExpressions = 0;
        if (_currentToken == ")") // unhappy path
        {
            return numberOfExpressions;
        }
        CompileExpression();
        numberOfExpressions++;
        while (_currentToken == ",")
        {
            Process(",");
            CompileExpression();
            numberOfExpressions++;
        }
        return numberOfExpressions;
    }
    private void CompileVarDec()
    {
        Process("var");
        //type
        string type = _currentToken;
        Process(_currentToken);

        // varName
        string name = _currentToken;
        Process(_currentToken);

        _subroutineTable.Define(name, type, Kind.VAR);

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
            Process(_currentToken);

            _subroutineTable.Define(name, type, Kind.VAR);
        }
        Process(";");

    }

    private void Process(string str)
    {
        if (_currentToken == str)
        {
            
        }
        else
        {
            throw new SyntaxErrorException(
                $"SYNTAX ERROR: ${_currentToken} is expected to be ${str}");
        }

        TryAdvance();
    }

    private void CompileString()
    {
        string stringVal = _currentToken;
        Process(_currentToken);
        _vmWriter.WritePush(Segment.CONSTANT, stringVal.Length);
        _vmWriter.WriteCall("String.new", 1);
        // loop
        foreach (var ch in stringVal)
        {
            int charCode = CharToCode(ch);
            _vmWriter.WritePush(Segment.CONSTANT, charCode);
            // first argument is string object, second is the charCode
            _vmWriter.WriteCall("String.appendChar", 2);
        }
    }

    private static int CharToCode(char ch) => ch switch
    {
        '\n' => 128, _ => ch //dunno if it's redundant
    };

    private bool TryFindVar(string exp, out Symbol symbol)
    {
        if (_subroutineTable.TryGetEntry(exp, out Symbol s1))
        {
            symbol = s1;
            return true;
        }
        if (_classTable.TryGetEntry(exp, out Symbol s2))
        {
            symbol = s2;
            return true;
        }
        symbol = new();
        return false;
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