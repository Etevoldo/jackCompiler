namespace JackAnalyzer;

class JackCompiler
{
    public static void Compile(string path)
    {
        if (path.EndsWith(".jack"))
        {
            CompileOne(path);
        }
        else
        {
            CompileMany(path);
        }
    }
    public static void CompileOne(string path)
    {
        CompilationEngine cEngine = new(path, path);
        cEngine.CompileClass();
    }
    public static void CompileMany(string path)
    {
        var files = Directory.EnumerateFiles(path);

        foreach (var file in files)
        {
            if (file.EndsWith(".jack"))
            {
                CompileOne(file);
            }
        }
    }

}