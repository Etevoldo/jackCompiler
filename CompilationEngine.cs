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
        tokenizer.Lines.Add("<tokens>");
        while (tokenizer.HasMoreTokens())
        {
            tokenizer.Advance();
        }
        tokenizer.Lines.Add("</tokens>");
        File.WriteAllLines($"{inputPath}Test.xml", tokenizer.Lines);
    }
}