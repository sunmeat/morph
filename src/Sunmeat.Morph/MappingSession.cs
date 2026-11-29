using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Sunmeat.Morph;

internal sealed class MappingSession(MorphMapper mapper, bool shallow = false, bool clone = false, CancellationToken token = default)
{
    private readonly Dictionary<Node, object> mapped = new(NodeComparer.Instance);
    private readonly HashSet<Node> active = new(NodeComparer.Instance);
    private readonly MorphOptions options = mapper.Options;
    private int visited;

    public object? Map(object? value, Type destination, string path = "$", int depth = 0, bool? acceptsNull = null)
    {
        Visit(path, depth, value?.GetType() ?? typeof(object), destination);
        if (destination.IsGenericType && destination.GetGenericTypeDefinition() == typeof(Optional<>))
        {
            if (value is IOptionalValue { HasValue: false })
                return Activator.CreateInstance(destination);
            var inner = destination.GenericTypeArguments[0];
            var mappedValue = Map(value is IOptionalValue optional ? optional.Untyped : value, inner, path, depth);
            return destination.GetMethod(nameof(Optional<int>.Some), BindingFlags.Static | BindingFlags.Public)!.Invoke(null, [mappedValue]);
        }
        if (value is IOptionalValue supplied)
        {
            if (!supplied.HasValue)
                throw Error("MORPH_REQUIRED", path, value.GetType(), destination, "The optional source value is absent.");
            value = supplied.Untyped;
        }
        var target = Conversions.Unwrap(destination);
        if (value is JsonElement json)
        {
            if (target == typeof(JsonElement))
                return json.Clone();
            value = JsonScalar(json, target, path);
        }
        if (value is null)
            return Null(destination, acceptsNull ?? Nullability.Accepts(destination), path);

        var input = value.GetType();
        if (Conversions.Unsupported(input) || Conversions.Unsupported(target))
            throw Error("MORPH_UNSUPPORTED", path, input, destination, "This runtime object cannot be mapped safely.");
        if (value is string text && text.Length > options.MaxInputSize)
            throw Error("MORPH_INPUT_LIMIT", path, input, target, "The scalar text exceeds the configured limit.");

        if (shallow && depth > 0 && target.IsInstanceOfType(value))
            return value;

        if (target == typeof(object))
            target = LogicalType(value);
        else if (clone && target.IsAssignableFrom(input))
            target = input;

        foreach (var converter in options.Converters)
            if (!clone && converter.CanConvert(input, target))
            {
                var converted = converter.Convert(value, target, options.Culture);
                if (converted is null)
                    return Null(destination, acceptsNull ?? Nullability.Accepts(destination), path);
                if (!target.IsInstanceOfType(converted))
                    throw Error("MORPH_CONVERTER_RESULT", path, input, target, "The converter returned an incompatible type.");
                return converted;
            }
        try
        {
            if (Conversions.TryBuiltIn(value, target, options, out var scalar))
                return scalar;
        }
        catch (Exception error) when (error is FormatException or ArithmeticException or InvalidCastException or NotSupportedException or ArgumentException)
        {
            throw Error("MORPH_CONVERSION", path, input, target, "The source value cannot be converted within the configured policy.");
        }

        if (Conversions.IsScalar(input) || Conversions.IsScalar(target))
            throw Error("MORPH_CONVERSION", path, input, target, "The source and destination types have no supported conversion.");
        if ((target.IsAbstract || target.IsInterface) && target.IsAssignableFrom(input) &&
            Collections.DictionaryTypes(target) is null && Collections.ItemType(target) is null)
            target = input;
        if (target == typeof(object))
            throw Error("MORPH_UNSUPPORTED", path, input, target, "A plain object instance has no transferable public contract.");

        var node = new Node(value, target);
        var track = !input.IsValueType;
        if (track && active.Contains(node))
        {
            if (options.CycleHandling == MorphCycleHandling.Skip)
                return Null(destination, acceptsNull ?? Nullability.Accepts(destination), path);
            if (options.CycleHandling == MorphCycleHandling.Preserve && options.PreserveReferences &&
                mapped.TryGetValue(node, out var shell))
                return shell;
            throw Error("MORPH_CYCLE", path, input, target, "A cycle reaches a destination which cannot be reused under this policy.");
        }
        if (track && options.PreserveReferences && mapped.TryGetValue(node, out var prior))
            return prior;
        if (track)
            active.Add(node);

        try
        {
            if (Collections.DictionaryTypes(target) is { } dictionary)
                return MapDictionary(value, target, dictionary.Key, dictionary.Value, node, track, path, depth);
            if (Collections.ItemType(target) is { } item)
                return MapSequence(value, target, item, node, track, path, depth);
            if (target.IsInterface || target.IsAbstract || typeof(IEnumerable).IsAssignableFrom(target) ||
                value is IEnumerable && !Collections.IsDictionarySource(value) || value is JsonElement { ValueKind: JsonValueKind.Array })
                throw Error("MORPH_UNSUPPORTED", path, input, target, "No supported concrete destination contract is available.");

            return MapObject(value, target, node, track, path, depth);
        }
        finally
        {
            if (track)
                active.Remove(node);
        }
    }

    public void Copy(object source, object destination, IReadOnlySet<string>? allowed = null, bool rejectUnlisted = false,
        bool skipNull = false, bool preferExisting = false)
    {
        var input = source.GetType();
        var target = destination.GetType();
        if (target.IsValueType || Conversions.IsScalar(target) || target == typeof(object) ||
            Conversions.Unsupported(target) || Conversions.Unsupported(input) || source is JsonElement { ValueKind: not JsonValueKind.Object } ||
            Conversions.IsScalar(input) || destination is IEnumerable)
            throw Error("MORPH_UNSUPPORTED", "$", input, target, "Updates require a mutable destination object and a source member contract.");

        Visit("$", 0, input, target);
        var lookup = Find(source);
        if (allowed is not null)
        {
            var writable = Contract.For(target).Members.Where(member => member.CanWrite && !member.InitOnly && !member.Ignored)
                .Select(member => member.Name).ToHashSet(StringComparer.Ordinal);
            if (allowed.Any(name => !writable.Contains(name)))
                throw Error("MORPH_ALLOWLIST", "$", input, target, "An allowed member is excluded or cannot be updated.");
            if (rejectUnlisted)
            {
                var granted = allowed.Select(name => lookup.Match(name, out _)).OfType<SourceSlot>().ToHashSet();
                foreach (var slot in lookup.Slots.Where(item => item.Direct && !granted.Contains(item)))
                {
                    // Do not evaluate unlisted CLR getters. A typed patch can include Optional fields that are absent.
                    if (slot.Type.IsGenericType && slot.Type.GetGenericTypeDefinition() == typeof(Optional<>) &&
                        Read(slot, source, "$", target) is IOptionalValue { HasValue: false })
                        continue;
                    throw Error("MORPH_ALLOWLIST", "$", input, target, "The input contains a member outside the allowed set.");
                }
            }
        }

        var rules = mapper.RulesFor(input, target, "$");
        var layout = new Layout(input, target, lookup, options, rules, dynamic: false, existing: true, allowed: allowed);
        ThrowDiagnostics(layout, "$", input, target);
        var node = new Node(source, target);
        active.Add(node);
        Track(node, destination, !input.IsValueType);
        try
        {
            var writes = Prepare(source, target, layout, "$", 0, skipNull, preferExisting ? destination : null);
            Write(destination, writes, input);
        }
        finally { active.Remove(node); }
    }

    private object MapObject(object source, Type target, Node node, bool track, string path, int depth)
    {
        var input = source.GetType();
        var rules = clone ? null : mapper.RulesFor(input, target, path);
        var dynamic = Collections.IsDictionarySource(source);
        var layout = dynamic
            ? new Layout(input, target, Find(source), options, rules, dynamic: false)
            : mapper.LayoutFor(input, target, rules);
        ThrowDiagnostics(layout, path, input, target);

        object destination;
        if (rules?.Factory is { } factory)
        {
            destination = factory(source);
            if (destination is null || !target.IsInstanceOfType(destination))
                throw Error("MORPH_FACTORY", path, input, target, "The configured constructor returned an incompatible destination.");
        }
        else if (layout.Constructor is { } constructor)
        {
            var arguments = new object?[constructor.Parameters.Length];
            for (var i = 0; i < arguments.Length; i++)
            {
                var parameter = constructor.Parameters[i];
                var currentPath = Child(path, parameter.Name);
                if (layout.Arguments[i] is { } slot &&
                    TryRead(source, slot, currentPath, parameter.Type, skipNull: false, out var raw))
                {
                    arguments[i] = Map(raw, parameter.Type, currentPath, depth + 1, parameter.AcceptsNull);
                }
                else if (parameter.Info.HasDefaultValue)
                    arguments[i] = parameter.Info.DefaultValue;
                else
                    throw Error("MORPH_REQUIRED", currentPath, input, target, "A constructor argument has no supplied value.");
            }
            try { destination = constructor.Create(arguments, mapper.Compiled); }
            catch (Exception error) when (Ordinary(error))
            {
                throw Error("MORPH_CONSTRUCTOR", path, input, target, "The destination constructor failed.");
            }
        }
        else
        {
            destination = Activator.CreateInstance(target)!;
        }

        Track(node, destination, track);
        Write(destination, Prepare(source, target, layout, path, depth, skipNull: false, null), input);
        return destination;
    }

    private List<WriteSlot> Prepare(object source, Type target, Layout layout, string path, int depth, bool skipNull, object? existing)
    {
        var writes = new List<WriteSlot>(layout.Assignments.Length);
        foreach (var assignment in layout.Assignments)
        {
            var member = assignment.Member;
            var at = Child(path, member.Name);
            if (existing is not null && member.CanRead && ReadMember(member, existing, at, target) is not null)
                continue;
            if (!TryRead(source, assignment.Slot, at, member.Type, skipNull, out var raw))
            {
                if (member.Required && layout.EnforceRequired && layout.Constructor?.SetsRequired != true)
                    throw Error("MORPH_REQUIRED", at, source.GetType(), target, "A required destination member has no supplied value.");
                continue;
            }
            writes.Add(new WriteSlot(member, Map(raw, member.Type, at, depth + 1, member.AcceptsNull), at));
        }
        return writes;
    }

    private bool TryRead(object source, SourceSlot slot, string path, Type target, bool skipNull, out object? value)
    {
        token.ThrowIfCancellationRequested();
        value = null;
        if (slot.Condition?.Invoke(source) == false)
            return false;
        value = Read(slot, source, path, target);
        if (value is IOptionalValue optional)
        {
            if (!optional.HasValue)
                return false;
            value = optional.Untyped;
        }
        return !((skipNull || options.NullHandling == MorphNullHandling.Skip) &&
            (value is null || value is JsonElement { ValueKind: JsonValueKind.Null }));
    }

    private object? Read(SourceSlot slot, object input, string path, Type target)
    {
        if (slot.Custom)
            return slot.Read(input, mapper.Compiled);
        try { return slot.Read(input, mapper.Compiled); }
        catch (Exception error) when (Ordinary(error))
        {
            throw Error("MORPH_GETTER", path, input.GetType(), target, "A public source getter failed.");
        }
    }

    private object? ReadMember(Contract.Member member, object input, string path, Type target)
    {
        try { return member.Read(input, mapper.Compiled); }
        catch (Exception error) when (Ordinary(error))
        {
            throw Error("MORPH_GETTER", path, input.GetType(), target, "A public member getter failed.");
        }
    }

    private void Write(object destination, List<WriteSlot> writes, Type input)
    {
        // The conversion stage has completed. Arbitrary setter side effects cannot be rolled back reliably.
        foreach (var item in writes)
        {
            try { item.Member.Write(destination, item.Value, mapper.Compiled); }
            catch (Exception error) when (Ordinary(error))
            {
                throw Error("MORPH_SETTER", item.Path, input, destination.GetType(), "A public destination setter failed.");
            }
        }
    }

    private object MapSequence(object source, Type target, Type item, Node node, bool track, string path, int depth)
    {
        if (source is string || Collections.IsDictionarySource(source) ||
            source is not IEnumerable && source is not JsonElement { ValueKind: JsonValueKind.Array } ||
            !Collections.SupportsSequence(target, item))
            throw Error("MORPH_COLLECTION", path, source.GetType(), target, "A compatible supported sequence is required.");

        var inputs = new List<object?>();
        foreach (var next in Collections.Items(source))
        {
            Collect(inputs.Count, path, source.GetType(), target);
            inputs.Add(next);
        }

        var shell = target.IsArray ? Array.CreateInstance(item, inputs.Count) : Collections.ExtensionShell(target, item, source);
        if (shell is not null)
            Track(node, shell, track);

        var converted = new object?[inputs.Count];
        for (var index = 0; index < inputs.Count; index++)
            converted[index] = Map(inputs[index], item, Index(path, index), depth + 1);
        var output = Collections.FinishSequence(target, item, shell, converted, source);
        Track(node, output, track);
        return output;
    }

    private object MapDictionary(object source, Type target, Type key, Type value, Node node, bool track, string path, int depth)
    {
        if (!Collections.SupportsMap(target, key, value))
            throw Error("MORPH_COLLECTION", path, source.GetType(), target, "The destination dictionary contract is unsupported.");
        var shell = Collections.MapShell(target, key, value, source);
        if (shell is not null)
            Track(node, shell, track);
        var entries = Collections.IsDictionarySource(source)
            ? Collections.Entries(source)
            : ObjectEntries(source, key, target, path);
        var converted = new List<KeyValuePair<object, object?>>();
        var rawNames = source is JsonElement ? new HashSet<object>() : null;
        foreach (var pair in entries)
        {
            Collect(converted.Count, path, source.GetType(), target);
            if (rawNames is not null && !rawNames.Add(pair.Key))
                throw Error("MORPH_DUPLICATE", path, source.GetType(), target, "The JSON object contains a duplicate property.");
            var at = Index(path, converted.Count);
            var actualKey = Map(pair.Key, key, at, depth + 1, acceptsNull: false)!;
            var actualValue = Map(pair.Value, value, at, depth + 1);
            converted.Add(new(actualKey, actualValue));
        }

        try
        {
            if (shell is null)
            {
                var immutable = Collections.FinishMap(key, value, [.. converted], source);
                Track(node, immutable, track);
                return immutable;
            }
            foreach (var pair in converted)
                shell.Add(pair.Key, pair.Value);
            return shell;
        }
        catch (ArgumentException)
        {
            throw Error("MORPH_DUPLICATE", path, source.GetType(), target, "Dictionary keys are duplicated after conversion.");
        }
    }

    private IEnumerable<KeyValuePair<object, object?>> ObjectEntries(object source, Type key, Type target, string path)
    {
        if (key != typeof(string) || source is IEnumerable || source is JsonElement)
            throw Error("MORPH_COLLECTION", path, source.GetType(), target, "An object can populate a string-keyed dictionary.");
        foreach (var member in Contract.For(source.GetType()).Members)
        {
            if (!member.CanRead || member.Ignored || Conversions.Unsupported(member.Type))
                continue;
            yield return new(member.Name, ReadMember(member, source, path, target));
        }
    }

    private Lookup Find(object source)
    {
        if (!Collections.IsDictionarySource(source))
            return mapper.LookupFor(source.GetType());

        var values = new List<KeyValuePair<string, object?>>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in Collections.Entries(source))
        {
            Collect(values.Count, "$", source.GetType(), typeof(object));
            if (pair.Key is not string name || !names.Add(name) || name.Length > options.MaxInputSize)
                throw Error("MORPH_DICTIONARY_KEYS", "$", source.GetType(), typeof(object), "Object mapping requires unique bounded string keys.");
            values.Add(new(name, pair.Value));
        }
        return Lookup.Dynamic(values, options);
    }

    private object? JsonScalar(JsonElement value, Type target, string path)
    {
        try
        {
            return value.ValueKind switch
            {
                JsonValueKind.Object or JsonValueKind.Array => value,
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Null => null,
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Number when value.TryGetInt64(out var integer) => integer,
                JsonValueKind.Number when target == typeof(double) || target == typeof(float) || target == typeof(Half) =>
                    Conversions.Parse(value.GetRawText(), target, CultureInfo.InvariantCulture),
                JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
                JsonValueKind.Number => value.GetRawText(),
                _ => throw new FormatException()
            };
        }
        catch (Exception error) when (error is FormatException or InvalidOperationException)
        {
            throw Error("MORPH_JSON", path, typeof(JsonElement), target, "The JSON token is invalid for this mapping.");
        }
    }

    private static Type LogicalType(object value) => value switch
    {
        JsonElement { ValueKind: JsonValueKind.Object } => typeof(Dictionary<string, object?>),
        JsonElement { ValueKind: JsonValueKind.Array } => typeof(List<object?>),
        _ when Collections.DictionaryTypes(value.GetType()) is { } pair && !Collections.SupportsMap(value.GetType(), pair.Key, pair.Value) =>
            typeof(Dictionary<,>).MakeGenericType(pair.Key, pair.Value),
        _ => value.GetType()
    };

    private object? Null(Type target, bool acceptsNull, string path)
    {
        if (!acceptsNull || options.NullHandling == MorphNullHandling.Throw)
            throw Error("MORPH_NULL", path, typeof(object), target, "The target does not accept this null value.");
        return null;
    }

    private void Track(Node node, object target, bool track)
    {
        if (track && options.PreserveReferences)
            mapped[node] = target;
    }

    private void Visit(string path, int depth, Type source, Type target)
    {
        token.ThrowIfCancellationRequested();
        if (depth > options.MaxDepth || ++visited > options.MaxNodes)
            throw Error("MORPH_LIMIT", path, source, target, "The mapping depth or node limit was exceeded.");
    }

    private void Collect(int count, string path, Type source, Type target)
    {
        token.ThrowIfCancellationRequested();
        if (count >= options.MaxCollectionSize)
            throw Error("MORPH_COLLECTION_LIMIT", path, source, target, "The collection size limit was exceeded.");
    }

    private static bool Ordinary(Exception error) => error is not
        (OutOfMemoryException or StackOverflowException or AccessViolationException or OperationCanceledException) &&
        (error is not TargetInvocationException { InnerException: { } inner } || Ordinary(inner));

    private static void ThrowDiagnostics(Layout layout, string path, Type source, Type target)
    {
        if (layout.Diagnostics.FirstOrDefault(item => item.Severity == MorphSeverity.Error) is { } issue)
            throw Error(issue.Code, issue.Path == "$" ? path : Child(path, issue.Path), source, target, issue.Message);
    }

    private static string Child(string path, string name) => path == "$" ? name : path + "." + name;
    private static string Index(string path, int index) => path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
    private static MorphException Error(string code, string path, Type source, Type target, string message) =>
        Problems.Error(code, path, source, target, message);

    private readonly record struct WriteSlot(Contract.Member Member, object? Value, string Path);
    private readonly record struct Node(object Source, Type Destination);
    private sealed class NodeComparer : IEqualityComparer<Node>
    {
        public static NodeComparer Instance { get; } = new();
        public bool Equals(Node first, Node second) => ReferenceEquals(first.Source, second.Source) && first.Destination == second.Destination;
        public int GetHashCode(Node value) => HashCode.Combine(RuntimeHelpers.GetHashCode(value.Source), value.Destination);
    }
}
