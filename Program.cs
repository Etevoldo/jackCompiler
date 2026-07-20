namespace JackAnalyzer;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine(args[0]);
        if (args.Length == 0)
        {
            Console.WriteLine("Missing Input Jack file argument");
            return;
        }
        JackCompiler.Compile(args[0]);
        //VMwriterTesting();
    }
}