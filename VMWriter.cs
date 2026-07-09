namespace JackAnalyzer;

public class VMWriter
{
    private List<string> _lines = [];
    private string _outputPath;
    public VMWriter(string outputPath)
    {
        _outputPath = outputPath;
    }

    public void WritePush(Segment seg, int index)
    {
        _lines.Add($"push {seg.ToString().ToLower()} {index}");
    }

    public void WritePop(Segment seg, int index)
    {
        _lines.Add($"pop {seg.ToString().ToLower()} {index}");
    }

    public void WriteArithmetic(Command command) => _lines.Add($"{command}");

    public void WriteLabel(string label) => _lines.Add($"label {label}");

    public void WriteGoto(string label) => _lines.Add($"goto {label}");

    public void WriteIf(string label) => _lines.Add($"if-goto {label}");

    public void WriteCall(string name, int nArgs)
    {
        _lines.Add($"call {name} {nArgs}");
    }

    public void WriteFunction(string name, int nVars)
    {
        _lines.Add($"function {name} {nVars}");
    }

    public void WriteReturn() => _lines.Add("return");


    public void Close() => File.WriteAllLines(_outputPath, _lines);

}
public enum Segment 
{
    CONSTANT, ARGUMENT, LOCAL, STATIC, THIS, THAT, POINTER, TEMP 
}

public enum Command { add, sub, neg, eq, gt, lt, and, or, not }
