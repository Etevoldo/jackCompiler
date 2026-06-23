using System.Xml;
namespace JackAnalyzer;

class JackAnalyzer
{
    public static void Analyze(string path)
    {
        if (path.EndsWith(".jack"))
        {
            AnalyzeOne(path);
        }
        else
        {
            AnalyzeMany(path);
        }
    }
    public static void AnalyzeOne(string path)
    {
        CompilationEngine cEngine = new(path, path);
        cEngine.CompileClass();
        //TODO multiple files case, copy from other programs
    }
    public static void AnalyzeMany(string path)
    {
        var files = Directory.EnumerateFiles(path);

        foreach (var file in files)
        {
            if (file.EndsWith(".jack"))
            {
                AnalyzeOne(file);
            }
        }
    }

}