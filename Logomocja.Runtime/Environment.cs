namespace Logomocja.Runtime;

// dla kazdej funkcji jej srodowisko
public sealed class Environment
{
    private readonly Dictionary<string, object?> _values = new();

    public void Set(string name, object? value) => _values[name] = value;

    public bool TryGet(string name, out object? value) => _values.TryGetValue(name, out value);
}