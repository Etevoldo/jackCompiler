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

        _writer = XmlWriter.Create(inputPath + "T_test.xml", settings);

        _writer.WriteStartElement("tokens");
        //writer.WriteEndElement();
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
        _writer.WriteStartElement("subRoutineDec");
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
        _writer.WriteEndElement();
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
        else return; // no parameters case

        //varName
        if (_tokenizer.TokenType == TokenType.IDENTIFIER)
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
        _writer.WriteEndElement();
    }

    private void CompileSubroutineBody()
    {
        _writer.WriteStartElement("subRoutineBody");
        Process("{");
        while(_currentToken == "var")
        {
            CompileVarDec();
            //DEBUG
            _currentToken = _tokenizer.Advance();
        }
        Process("}");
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
        _writer.WriteEndElement();
    }

    private void CompileVarDec()
    {
        _writer.WriteStartElement("varDec");
        _writer.WriteEndElement();

    }

    private void CompileTerm()
    {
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