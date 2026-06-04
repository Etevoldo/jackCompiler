namespace JackAnalyzer;

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Missing Input Jack file argument");
            return;
        }
        CompilationEngine.CompileClass(args[0]);
    }
}