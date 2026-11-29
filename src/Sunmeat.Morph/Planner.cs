
namespace Sunmeat.Morph;

internal sealed record RuleSet(Type Input, Type Output, IReadOnlyDictionary<string, SourceSlot> Explicit, IReadOnlySet<string> Ignore,
    Func<object, object>? Factory)
{
    public SourceSlot? Slot(Lookup lookup, string name, out bool ambiguous)
    {
        ambiguous = false;
        return Explicit.TryGetValue(name, out var match) ? match : lookup.Match(name, out ambiguous);
    }
}

internal sealed class Layout
{
    public Layout(Type input, Type output, Lookup lookup, MorphOptions options, RuleSet? rules, bool dynamic, bool existing = false, IReadOnlySet<string>? allowed = null)
    {
        EnforceRequired = !existing && rules?.Factory is null;
        var shape = Contract.For(output);
        var bindings = new List<MorphBinding>();
        var diagnostics = new List<MorphDiagnostic>();
        var writes = new List<Assignment>();
        var constructorNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!existing && rules?.Factory is null)
        {
            var candidates = new List<(Contract.Constructor Ctor, SourceSlot?[] Slots, int Bound, int Exact)>();
            foreach (var candidate in shape.Constructors)
            {
                var slots = new SourceSlot?[candidate.Parameters.Length];
                var valid = true;
                var count = 0;
                var exact = 0;
                for (var i = 0; i < slots.Length; i++)
                {
                    var param = candidate.Parameters[i];
                    var member = shape.Members.FirstOrDefault(entry => string.Equals(entry.Name, param.Name, StringComparison.OrdinalIgnoreCase));
                    if (member?.Ignored == true || Ignored(member?.Name ?? param.Name))
                    {
                        valid &= param.Info.HasDefaultValue;
                        continue;
                    }
                    var slot = Match(member?.Name ?? param.Name, out var ambiguity);
                    if (slot is null && !ambiguity && member is not null && member.Name != param.Name)
                        slot = Match(param.Name, out ambiguity);
                    if (ambiguity || slot is null && !param.Info.HasDefaultValue ||
                        slot is not null && !CanMap(slot.Type, param.Type, options))
                    {
                        valid = false;
                        break;
                    }
                    slots[i] = slot;
                    if (slot is not null)
                    {
                        count++;
                        if (Conversions.Unwrap(slot.Type) == Conversions.Unwrap(param.Type)) exact++;
                    }
                }
                if (valid)
                    candidates.Add((candidate, slots, count, exact));
            }

            var ranked = candidates.OrderByDescending(item => item.Bound).ThenByDescending(item => item.Exact)
                .ThenBy(item => item.Slots.Length).ToArray();
            if (ranked.Length > 0)
            {
                var best = ranked[0];
                if (ranked.Length > 1 && ranked[1].Bound == best.Bound && ranked[1].Exact == best.Exact &&
                    ranked[1].Slots.Length == best.Slots.Length)
                    Add("MORPH_AMBIGUOUS_CONSTRUCTOR", "$", "More than one public constructor has the same binding priority.");
                else
                {
                    Constructor = best.Ctor;
                    Arguments = best.Slots;
                    for (var i = 0; i < best.Slots.Length; i++)
                    {
                        var param = best.Ctor.Parameters[i];
                        constructorNames.Add(param.Name);
                        bindings.Add(new MorphBinding(param.Name, best.Slots[i]?.Name, "Constructor"));
                    }
                }
            }
            else if (!output.IsValueType)
            {
                if (dynamic && shape.Constructors.Length > 0)
                    Add("MORPH_RUNTIME_CONSTRUCTOR", "$", "Constructor selection depends on runtime keys.", MorphSeverity.Warning);
                else
                    Add("MORPH_CONSTRUCTOR", "$", "No public constructor has unambiguous compatible inputs.");
            }
        }

        foreach (var member in shape.Members)
        {
            if (allowed is not null && !allowed.Contains(member.Name))
                continue;
            if (member.Ignored || Ignored(member.Name))
            {
                bindings.Add(new MorphBinding(member.Name, null, "Ignored"));
                if (member.Required && Constructor?.SetsRequired != true && !existing && rules?.Factory is null)
                    Add("MORPH_REQUIRED", member.Name, "A required member is excluded from mapping.");
                continue;
            }
            if (!member.CanWrite || existing && member.InitOnly || constructorNames.Contains(member.Name))
                continue;
            var slot = Match(member.Name, out var ambiguity);
            if (ambiguity)
            {
                Add("MORPH_AMBIGUOUS_MEMBER", member.Name, "More than one source member matches the destination name.");
                continue;
            }
            if (slot is null)
            {
                bindings.Add(new MorphBinding(member.Name, null, "Unmapped"));
                if (!existing && (member.Required && Constructor?.SetsRequired != true && rules?.Factory is null || options.RequireAllDestinationMembers))
                    Add("MORPH_REQUIRED", member.Name, "The destination member requires a source binding.",
                        dynamic ? MorphSeverity.Warning : MorphSeverity.Error);
                continue;
            }

            if (!CanMap(slot.Type, member.Type, options))
                Add("MORPH_CONVERSION", member.Name, "The member types have no supported conversion.");

            bindings.Add(new MorphBinding(member.Name, slot.Name, Strategy(slot, member.Type, options)));
            writes.Add(new Assignment(member, slot));
        }
        Assignments = [.. writes];
        Diagnostics = [.. diagnostics];
        Plan = new MorphPlan(input, output, rules?.Factory is not null ? "Custom factory" : Constructor?.Info.ToString(), bindings, diagnostics, options.Culture);

        bool Ignored(string name) => rules?.Ignore.Contains(name) == true;
        SourceSlot? Match(string name, out bool ambiguity) => rules is null
            ? lookup.Match(name, out ambiguity) : rules.Slot(lookup, name, out ambiguity);
        void Add(string code, string path, string text, MorphSeverity severity = MorphSeverity.Error) =>
            diagnostics.Add(Problems.Describe(code, path, input, output, text, severity));
    }

    public bool EnforceRequired { get; }
    public Contract.Constructor? Constructor { get; }
    public SourceSlot?[] Arguments { get; } = [];
    public Assignment[] Assignments { get; }
    public MorphDiagnostic[] Diagnostics { get; }
    public MorphPlan Plan { get; }

    public static bool CanMap(Type source, Type target, MorphOptions options)
    {
        source = Conversions.Unwrap(source);
        target = Conversions.Unwrap(target);
        if (Conversions.Unsupported(source) || Conversions.Unsupported(target))
            return false;
        if (source == typeof(object) || source == typeof(System.Text.Json.JsonElement) || target == typeof(System.Text.Json.JsonElement))
            return true;
        if (Conversions.CanTry(source, target, options))
            return true;
        if (Conversions.IsScalar(source) || Conversions.IsScalar(target))
            return false;
        if (Collections.DictionaryTypes(target) is { } map)
            return Collections.SupportsMap(target, map.Key, map.Value);
        if (Collections.ItemType(target) is { } item)
            return Collections.SupportsSequence(target, item) && typeof(System.Collections.IEnumerable).IsAssignableFrom(source);
        return !target.IsInterface && !target.IsAbstract && !typeof(System.Collections.IEnumerable).IsAssignableFrom(source) ||
            Collections.DictionaryTypes(source) is not null;
    }

    private static string Strategy(SourceSlot slot, Type target, MorphOptions options) =>
        slot.Custom ? slot.Condition is null ? "Custom" : "Conditional" :
        Collections.DictionaryTypes(target) is not null ? "Dictionary" :
        Collections.ItemType(target) is not null ? "Collection" :
        Conversions.IsScalar(Conversions.Unwrap(target)) && Conversions.CanTry(slot.Type, target, options) ? "Scalar" : "Nested";

    internal sealed record Assignment(Contract.Member Member, SourceSlot Slot);
}
