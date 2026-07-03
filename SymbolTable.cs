namespace JackAnalyzer;

class SymbolTable
{
    public Dictionary<string, Symbol> Table = [];
    private readonly List<int> _indexes = [0,0,0,0,0,0];

    public void Reset() { Table.Clear(); _indexes.ForEach(i => i = 0); }

    public void Define(string name, string type, Kind kind)
    {
        int indexKind = (int)kind;
        Symbol symbol = new Symbol(type, kind, _indexes[indexKind]);
        _indexes[indexKind]++;
        Table.Add("name", symbol);
    }
    public int VarCount(Kind kind) => _indexes[(int)kind];
    public int IndexOf(string name) => Table[name].Index;
    public Kind KindOf(string name) => Table[name].Kind;
    public string TypeOf(string name) => Table[name].Type;
}

public record Symbol(string Type, Kind Kind, int Index);

public enum Kind { FIELD, STATIC, VAR, ARG, CLASS, SUBROUTINE }
