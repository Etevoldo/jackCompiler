namespace JackAnalyzer;

public class Symbol
{
    public string Type { get; } = "";
    public Kind Kind { get; } = Kind.NONE;
    public int Index { get; } = 0;

    public Symbol(string type, Kind kind, int index)
    {
        Type = type;
        Kind = kind;
        Index = index;
    }
    public Symbol() {}
}
public enum Kind { STATIC, FIELD, ARG, VAR, NONE }
