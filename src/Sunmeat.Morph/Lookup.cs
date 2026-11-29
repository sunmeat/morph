using System.Collections;
using System.Text.Json;

namespace Sunmeat.Morph;

internal sealed class Lookup
{
    private readonly Dictionary<string, List<SourceSlot>> entries;
    private readonly MorphOptions options;
    private int count;
    public Lookup(MorphOptions options)
    {
        this.options = options;
        entries = new Dictionary<string, List<SourceSlot>>(options.Naming == MorphNaming.Exact
            ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
    }

    public IEnumerable<SourceSlot> Slots => entries.Values.SelectMany(items => items);

    public static Lookup Typed(Type source, MorphOptions options, bool flatten)
    {
        var result = new Lookup(options);
        result.AddMembers(source, [], "", flatten, new HashSet<Type>());
        return result;
    }

    public static Lookup Dynamic(IEnumerable<KeyValuePair<string, object?>> values, MorphOptions options)
    {
        var result = new Lookup(options);
        foreach (var pair in values)
            result.Add(pair.Key, new SourceSlot(pair.Key, pair.Value?.GetType() ?? typeof(object), (_, _) => pair.Value));
        return result;
    }

    public SourceSlot? Match(string name, out bool ambiguous)
    {
        if (!entries.TryGetValue(Name(name), out var candidates))
        {
            ambiguous = false;
            return null;
        }

        var direct = candidates.Where(slot => slot.Direct).ToArray();
        var active = direct.Length == 0 ? candidates : (IReadOnlyList<SourceSlot>)direct;
        ambiguous = active.Count != 1;
        return ambiguous ? null : active[0];
    }

    private void AddMembers(Type parent, Contract.Member[] ancestors, string path, bool flatten, HashSet<Type> active)
    {
        if (!active.Add(parent))
            return;
        try
        {
            foreach (var member in Contract.For(parent).Members)
            {
                if (!member.CanRead || member.Ignored || Conversions.Unsupported(member.Type))
                    continue;
                var members = ancestors.Append(member).ToArray();
                var fullPath = path.Length == 0 ? member.Name : path + "." + member.Name;
                var match = members.Length == 1 ? member.Name : string.Concat(members.Select(item => item.Name));
                Add(match, new SourceSlot(fullPath, member.Type,
                    (instance, compiled) => ReadPath(instance, compiled, members), members.Length == 1));
                var child = Conversions.Unwrap(member.Type);
                if (flatten && members.Length < Math.Min(6, options.MaxDepth) && child != typeof(object) &&
                    !child.IsInterface && !child.IsAbstract && !Conversions.IsScalar(child) &&
                    !typeof(IEnumerable).IsAssignableFrom(child) && child != typeof(JsonElement) && !Conversions.Unsupported(child))
                    AddMembers(child, members, fullPath, flatten, active);
            }
        }
        finally { active.Remove(parent); }
    }

    private static object? ReadPath(object? value, bool compiled, Contract.Member[] members)
    {
        foreach (var member in members)
        {
            if (value is null)
                return null;
            value = member.Read(value, compiled);
        }
        return value;
    }

    private void Add(string name, SourceSlot slot)
    {
        if (++count > Math.Min(options.MaxNodes, 100_000))
            throw Problems.Error("MORPH_LIMIT", "$", typeof(object), typeof(object), "The source binding budget was exceeded.");
        var key = Name(name);
        if (!entries.TryGetValue(key, out var candidates))
            entries.Add(key, candidates = []);
        candidates.Add(slot);
    }

    private string Name(string value) => options.Naming == MorphNaming.Separated
        ? string.Concat(value.Where(character => character is not ('_' or '-' or ' '))) : value;
}

internal sealed record SourceSlot(string Name, Type Type, Func<object, bool, object?> Read, bool Direct = true, bool Custom = false,
    Func<object, bool>? Condition = null);
