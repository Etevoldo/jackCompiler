using System.Data;
using System.Formats.Asn1;
using System.Security.Principal;
using System.Xml;
namespace JackAnalyzer;

public class CompilationEngine
{
    private string _inputFile;
    private string _outputFile;
    private string _currentToken;
    private XmlWriter _writer;
    private JackTokenizer _tokenizer;

    public CompilationEngine(
        string inputPath, string outputPath, JackTokenizer tokenizer)
    {
        _inputFile = inputPath;
        _outputFile = outputPath;
        _tokenizer = tokenizer;
        _currentToken = tokenizer.Advance();

        XmlWriterSettings settings = new();
        settings.Indent = true;
        settings.OmitXmlDeclaration = true;

        _writer = XmlWriter.Create(inputPath + "T_test.xml", settings);

    }

    public void CompileClass()
    {
        _writer.WriteStartElement("class");
        Process("class");
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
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

        _writer.WriteEndElement();
        _writer.Close();
    }

    private void CompileClassVarDec()
    {
        _writer.WriteStartElement("classVarDec");
        // static || field (already asserted at function call)
        Process(_currentToken);

        //type
        if (_currentToken == "int" ||
            _currentToken == "char" ||
            _currentToken == "boolean")
        {
            Process(_tokenizer.Keyword);
        }
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }

        //varName
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }

        while (_currentToken == ",")
        {
            Process(",");
            //varName
            if (_tokenizer.TokenType == TokenType.IDENTIFIER)
            {
                Process(_tokenizer.Identifier);
            }
        }

        Process(";");
        _writer.WriteEndElement();
    }

    private void CompileSubRoutine()
    {
        _writer.WriteStartElement("subroutineDec");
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
            Process(_tokenizer.Identifier);
        }

        //subroutineName
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }
        Process("(");
        CompileParameterList();
        Process(")");
        CompileSubroutineBody();
        _writer.WriteFullEndElement();
    }

    private void CompileParameterList()
    {
        _writer.WriteStartElement("parameterList");
        //type
        if (_currentToken == "int" ||
            _currentToken == "char" ||
            _currentToken == "boolean")
        {
            Process(_tokenizer.Keyword);
        }
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }
        //varName
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }
        //(',' type varName)*
        while (_currentToken == ",")
        {
            Process(",");
            //type
            if (_currentToken == "int" ||
                _currentToken == "char" ||
                _currentToken == "boolean")
            {
                Process(_tokenizer.Keyword);
            }
            else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
            {
                Process(_tokenizer.Identifier);
            }
        }
        _writer.WriteFullEndElement();
    }

    private void CompileSubroutineBody()
    {
        _writer.WriteStartElement("subroutineBody");
        Process("{");
        while(_currentToken == "var")
        {
            CompileVarDec();
        }
        CompileStatements();
        Process("}");
        _writer.WriteFullEndElement();
    }

    private void CompileStatements()
    {
        _writer.WriteStartElement("statements");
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
        _writer.WriteFullEndElement(); 
        // WriteEndElement would write a short
        // end tag "<tag/>" if the list is empty
    }

    private void CompileLetStatement()
    {
        _writer.WriteStartElement("letStatement");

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

        _writer.WriteFullEndElement();
    }
    private void CompileIfStatement()
    {
        _writer.WriteStartElement("ifStatement");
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
        _writer.WriteFullEndElement();
    }

    private void CompileWhileStatement()
    {
        _writer.WriteStartElement("whileStatement");
        Process("while");
        Process("(");
        CompileExpression();
        Process(")");
        Process("{");
        CompileStatements();
        Process("}");
        _writer.WriteFullEndElement();
    }

    private void CompileDoStatement()
    {
        _writer.WriteStartElement("doStatement");
        Process("do");
        //CompileExpression(); // see page 276
        // above line works fine, but wraps it as an expression xml element
        // not sure if it will matter in the VM code gen so keeping it here
        LookAheadCase(); 
        Process(";");
        _writer.WriteFullEndElement();
    }

    private void CompileReturnStatement()
    {
        _writer.WriteStartElement("returnStatement");
        Process("return");
        if (_currentToken != ";")
        {
            CompileExpression();
        }
        Process(";");
        _writer.WriteFullEndElement();
    }

    private void CompileExpression()
    {
        _writer.WriteStartElement("expression");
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
        _writer.WriteFullEndElement();
    }

    private void CompileTerm()
    {
        _writer.WriteStartElement("term");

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

        _writer.WriteFullEndElement();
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
            Process(_currentToken); // subroutineName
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
                Process(_currentToken);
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
        _writer.WriteStartElement("expressionList");

        if (_currentToken == ")") // unhappy path
        {
            _writer.WriteFullEndElement();
            return;
        }

        CompileExpression();
        while (_currentToken == ",")
        {
            Process(",");
            CompileExpression();
        }

        _writer.WriteFullEndElement();
    }
    private void CompileVarDec()
    {
        _writer.WriteStartElement("varDec");

        Process("var");
        Process(_currentToken); //type shorthand
        //type
        if (_currentToken == "int" ||
            _currentToken == "char" ||
            _currentToken == "boolean")
        {
            Process(_tokenizer.Keyword);
        }
        else if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }

        // varName
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
        {
            Process(_tokenizer.Identifier);
        }

        while (_currentToken == ",")
        {
            Process(",");
            // varName
            if (_tokenizer.TokenType == TokenType.IDENTIFIER)
            {
                Process(_tokenizer.Identifier);
            }
        }
        Process(";");
        _writer.WriteFullEndElement();

    }

    private void Process(string str)
    {
        if (_currentToken == str)
            WriteElement(str);
        else
        {
            _writer.WriteElementString("SYNTAX_ERROR", str);
            //throw new SyntaxErrorException(
            //    $"SYNTAX ERROR: ${_currentToken} is expected to be ${str}");
        }

        if (!_tokenizer.HasMoreTokens()) return;
        _currentToken = _tokenizer.Advance();
    }

    public void WriteElement(string token)
    {
        string xmlTag;
        switch(_tokenizer.TokenType)
        {
            case TokenType.KEYWORD:      xmlTag = "keyword"; break;
            case TokenType.SYMBOL:       xmlTag = "symbol"; break;
            case TokenType.IDENTIFIER:   xmlTag = "identifier"; break;
            case TokenType.INT_CONST:    xmlTag = "integerConstant"; break;
            case TokenType.STRING_CONST: xmlTag = "stringConstant"; break;
            default:                     xmlTag = "TOKEN TYPE ERROR"; break;
        }
        _writer.WriteElementString(xmlTag, token); 
    }
}