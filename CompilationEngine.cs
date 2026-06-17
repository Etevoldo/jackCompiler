using System.Xml;

namespace JackAnalyzer;

public class CompilationEngine
{
    public static void CompileClass(string inputPath)
    {
        if (inputPath.EndsWith(".Jack"))
        {
            TokenizeOne(inputPath);
        }
        else 
        {
            //TokenizeMany(inputName);
        }

    }

    private static void TokenizeOne(string inputPath)
    {
        JackTokenizer tokenizer = new(inputPath);

        XmlWriterSettings settings = new();
        settings.Indent = true;

        using XmlWriter writer
            = XmlWriter.Create(inputPath + "T_test.xml", settings);

        writer.WriteStartElement("tokens");
        while (tokenizer.HasMoreTokens())
        {
            tokenizer.Advance();
            WriteElements(tokenizer, writer);
        }
        writer.WriteEndElement();

    }
    private static void WriteElements(JackTokenizer tokenizer, XmlWriter writer)
    {
        // percent-encode special symbols, or convert it to a string
        //string? symbol = tokenizer.Symbol switch
        //{
        //    //'<' => "&lt;",
        //    //'>' => "&gt;",
        //    //'\"' => "&quot;",
        //    //'&' => "&amp;",
        //    _ => tokenizer.Symbol.ToString()
        //};
        string symbol = tokenizer.Symbol.ToString();
        switch(tokenizer.TokenType)
        {
            case TokenType.KEYWORD:
                writer.WriteElementString("keyword", tokenizer.Keyword); 
                break;
            case TokenType.SYMBOL:
                writer.WriteElementString("symbol", symbol);
                break;
            case TokenType.IDENTIFIER:
                writer.WriteElementString("identifier", tokenizer.Identifier);
                break;
            case TokenType.INT_CONST:
                writer.WriteElementString("integerConstant", tokenizer.IntVal.ToString());
                break;
            case TokenType.STRING_CONST:
                writer.WriteElementString("stringConstant", tokenizer.StringVal);
                break;
        }
    }
}