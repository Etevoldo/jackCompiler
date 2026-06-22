using System.Text.RegularExpressions;

namespace JackAnalyzer;

public class JackTokenizer
{
    private string _sourceCode;
    public TokenType TokenType { get; private set; }
    public string Keyword { get; private set; } = "";
    public char Symbol { get; private set; }
    public string Identifier { get; private set; } = "";
    public int IntVal { get; private set; }
    public string StringVal { get; private set; } = "";

    public List<string> Lines {get; set;} = [];
    public JackTokenizer(string inputFile)
    {
        _sourceCode = File.ReadAllText(inputFile);

        //clearing "//" comments
        _sourceCode = Regex.Replace(_sourceCode, @"\/\/.*" , "");

        //clearing "/* coment */" and "/** comment */ comments
        _sourceCode = Regex.Replace(_sourceCode, @"/\*\*(?:.|\n)*?\*/",  "");

        // clearing all other whitespace
        _sourceCode = Regex.Replace(_sourceCode, @"\s+", " ");

        _sourceCode = _sourceCode.Trim();
    }

    private string Tokenize()
    {
        //TODO loop
        string token = TokenizeKeyword();
        if (token == "")
        {
            token = TokenizeSymbol();
        }
        if (token == "")
        {
            token = TokenizeIntegerConstant();
        }
        if (token == "")
        {
            token = TokenizeStringConstant();
        }
        if (token == "")
        {
            token = TokenizeIdentifier();
        }

        return token;
    }

    private string TokenizeKeyword()
    {
        foreach (string keyword in keywords) 
        {
            if (_sourceCode.StartsWith(keyword))
            {
                TokenType = TokenType.KEYWORD;
                Keyword = keyword;
                return keyword;
            }
        }
        return "";
    }

    private static readonly List<string> keywords = 
    [
        "class", "constructor", "function", "method", "field", "static", "var",
        "int", "char", "boolean", "void", "true", "false", "null", "this",
        "let", "do", "if", "else", "while", "return"
    ];

    private string TokenizeSymbol()
    {
        foreach (char symbol in symbols)
        {
            if (_sourceCode[0] == symbol)
            {
                TokenType = TokenType.SYMBOL;
                Symbol = symbol;
                return symbol.ToString();
            }
        }
        return "";
    }

    private static readonly List<char> symbols =
    [
        '{', '}', '(', ')', '[', ']', '.', ',', ';', '+', '-', '*', '/',
        '&', '|', '<', '>', '=', '~'
    ];

    private string TokenizeIntegerConstant()
    {
        Match match = Regex.Match(_sourceCode, @"^\d+");
        if (!match.Success)
        {
            return "";
        }
        TokenType = TokenType.INT_CONST;
        IntVal = int.Parse(match.ToString());
        return match.ToString();
    }

    private string TokenizeStringConstant()
    {   // regex: whithin quotes (""), a sequence of 0 or more (*) characters,
        // not including newline ([^\n]) or double quotes (*? lazy)
        Match match = Regex.Match(_sourceCode, @"^""[^\n]*?""");
        if (!match.Success)
        {
            return "";
        }
        TokenType = TokenType.STRING_CONST;
        StringVal = match.ToString().Replace("\"", "");
        return StringVal;
    }

    private string TokenizeIdentifier()
    {
        Match match = Regex.Match(_sourceCode, @"(?!\s\d)\w+");
        if (!match.Success)
        {
            return "";
        }
        TokenType = TokenType.IDENTIFIER;
        Identifier = match.ToString();
        return match.ToString();
    }

    public bool HasMoreTokens()
    {
        return _sourceCode.Length <= 0 ? false : true;
    }

    public string LookAhead() => Tokenize();
    public string Advance()
    {
        string token = Tokenize();
        if (TokenType != TokenType.STRING_CONST)
            _sourceCode = _sourceCode.Substring(token.Length).Trim();
        else
            _sourceCode = _sourceCode.Substring(token.Length + 2).Trim();
        return token;
    }
}

public enum TokenType { KEYWORD, SYMBOL, IDENTIFIER, INT_CONST, STRING_CONST }