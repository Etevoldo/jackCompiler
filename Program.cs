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

    static void VMwriterTesting()
    {
        VMWriter writer = new("./test.vm");
        writer.WritePush(Segment.ARGUMENT, 1);
        writer.WritePop(Segment.POINTER, 1);
        writer.WritePush(Segment.CONSTANT, 0);
        writer.WritePop(Segment.THAT, 0);
        writer.WriteArithmetic(Command.sub);
        writer.WriteLabel("LOOP");
        writer.WritePush(Segment.ARGUMENT, 0);
        writer.WriteIf("COMPUTE_ELEMENT");
        writer.WriteGoto("END");
        writer.Close();
    }

    static void UnitTestingSymbolTable()
    {
        SymbolTable symbolTable = new();
        symbolTable.Define("p1", "Point", Kind.VAR);
        symbolTable.Define("p2", "Point", Kind.VAR);
        symbolTable.Define("d", "int", Kind.VAR);
        symbolTable.Define("c", "String", Kind.ARG);
        symbolTable.Define("e", "STATIC", Kind.ARG);

        foreach (var entry in symbolTable.Table)
        {
            Console.WriteLine(entry);
        }
        Console.WriteLine("VAR count: " +symbolTable.VarCount(Kind.VAR));
        Console.WriteLine("ARG count: " +symbolTable.VarCount(Kind.ARG));
        Console.WriteLine("FIELD count: " +symbolTable.VarCount(Kind.FIELD));
        symbolTable.Reset();
        symbolTable.Define("fdd", "String", Kind.FIELD);
        foreach (var entry in symbolTable.Table)
        {
            Console.WriteLine(entry);
        }
        Console.WriteLine("VAR count: " +symbolTable.VarCount(Kind.VAR));
        Console.WriteLine("ARG count: " +symbolTable.VarCount(Kind.ARG));
        Console.WriteLine("FIELD count: " +symbolTable.VarCount(Kind.FIELD));

        if (symbolTable.TryGetEntry("fdd", out Symbol entry1))
        {
            Console.WriteLine("fdd exists:" + entry1);
        }

        if (symbolTable.TryGetEntry("p2", out Symbol entry2))
        {
            Console.WriteLine("p2 exists:" + entry2);
        }
        else
        {
            Console.WriteLine("p2 doesn't exists");
        }
    }
}