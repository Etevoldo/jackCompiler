using System.Xml;
namespace JackAnalyzer;

class JackAnalyzer
{
    public static void AnalyzeOne(string path)
    {
        JackTokenizer tokenizer = new(path);

        CompilationEngine cEngine = new(path, path, tokenizer);
        cEngine.CompileClass();
    }

}