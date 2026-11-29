using System.Collections;

namespace Sunmeat.Morph;

public static partial class Morph
{
    /// <summary>Maps explicitly dotted string keys into a nested public destination model.</summary>
    public static TDestination Unflatten<TDestination>(IEnumerable<KeyValuePair<string, object?>> values, MorphOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(values);
        var mapper = Mapper(options);
        var names = mapper.Options.Naming == MorphNaming.Exact ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var root = new Branch(names);
        var inputs = 0;
        var segments = 0;
        foreach (var (path, value) in values)
        {
            if (++inputs > mapper.Options.MaxCollectionSize || string.IsNullOrEmpty(path) || path.Length > mapper.Options.MaxInputSize)
                throw Failure("MORPH_LIMIT", "The unflattened input exceeds a path or collection limit.");
            var parts = path.Split('.', mapper.Options.MaxDepth + 2);
            if (parts.Length > mapper.Options.MaxDepth + 1 || parts.Any(string.IsNullOrWhiteSpace))
                throw Failure("MORPH_PATH", "A dotted path has empty or excessive segments.");

            var current = root;
            for (var i = 0; i < parts.Length; i++)
            {
                if (++segments > mapper.Options.MaxNodes)
                    throw Failure("MORPH_LIMIT", "The unflattened input exceeds the node limit.");
                var segment = parts[i];
                if (i == parts.Length - 1)
                {
                    if (!current.Values.TryAdd(segment, value))
                        throw Failure("MORPH_DUPLICATE", "The dotted input contains duplicate or overlapping paths.");
                    continue;
                }
                if (!current.Values.TryGetValue(segment, out var existing))
                {
                    var child = new Branch(names);
                    current.Values.Add(segment, child);
                    current = child;
                }
                else if (existing is Branch branch)
                    current = branch;
                else
                    throw Failure("MORPH_DUPLICATE", "The dotted input contains duplicate or overlapping paths.");
            }
        }

        return mapper.Map<TDestination>(root);

        static MorphException Failure(string code, string message) =>
            Problems.Error(code, "$", typeof(IEnumerable<KeyValuePair<string, object?>>), typeof(TDestination), message);
    }

    private sealed class Branch(StringComparer comparer) : IReadOnlyDictionary<string, object?>
    {
        public Dictionary<string, object?> Values { get; } = new(comparer);
        public int Count => Values.Count;
        public IEnumerable<string> Keys => Values.Keys;
        IEnumerable<object?> IReadOnlyDictionary<string, object?>.Values => Values.Values;
        public object? this[string key] => Values[key];
        public bool ContainsKey(string key) => Values.ContainsKey(key);
        public bool TryGetValue(string key, out object? value) => Values.TryGetValue(key, out value);
        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
