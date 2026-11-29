using System.Collections;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Sunmeat.Morph;

/// <summary>Convention-based mapping, cloning, copy and protected updates.</summary>
public static partial class Morph
{
    internal static MorphMapper Default { get; } = new();

    /// <summary>Maps a source conventionally to the requested destination type.</summary>
    public static TDestination Map<TDestination>(object? source, MorphOptions? options = null) => Mapper(options).Map<TDestination>(source);

    /// <summary>Maps a typed source conventionally.</summary>
    public static TDestination Map<TSource, TDestination>(TSource source, MorphOptions? options = null) =>
        Mapper(options).Map<TDestination>(source);

    /// <summary>Attempts mapping and returns sanitized library diagnostics on failure.</summary>
    public static MorphResult<TDestination> TryMap<TDestination>(object? source, MorphOptions? options = null) =>
        Mapper(options).TryMap<TDestination>(source);

    /// <summary>Attempts mapping and returns a mapped value on success.</summary>
    public static bool TryMap<TDestination>(object? source, out TDestination? destination, MorphOptions? options = null)
    {
        var result = TryMap<TDestination>(source, options);
        destination = result.Value;
        return result.IsSuccess;
    }

    /// <summary>Maps a bounded sequence to a list.</summary>
    public static List<TDestination> MapMany<TDestination>(IEnumerable source, MorphOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        return Map<List<TDestination>>(source, options);
    }

    /// <summary>Maps one bounded stream of source items with cancellation.</summary>
    public static async IAsyncEnumerable<TDestination> MapManyAsync<TSource, TDestination>(
        IAsyncEnumerable<TSource> source, MorphOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var mapper = Mapper(options);
        var session = new MappingSession(mapper, token: cancellationToken);
        var count = 0;
        await foreach (var item in source.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (count++ >= mapper.Options.MaxCollectionSize)
                throw Problems.Error("MORPH_COLLECTION_LIMIT", "$", typeof(TSource), typeof(TDestination), "The collection size limit was exceeded.");
            yield return (TDestination)session.Map(item, typeof(TDestination))!;
        }
    }

    /// <summary>Maps an independent JSON document using the specified public destination type.</summary>
    public static TDestination MapJson<TDestination>(string json, MorphOptions? options = null) =>
        Mapper(options).MapJson<TDestination>(json);

    /// <summary>Creates an independent mapper with reusable configuration and contracts.</summary>
    public static MorphMapper CreateMapper(MorphOptions? options = null) => new(options);

    /// <summary>Begins a reusable typed mapping configuration.</summary>
    public static MorphConfiguration<TSource, TDestination> Configure<TSource, TDestination>(MorphOptions? options = null) => new(options);

    /// <summary>Returns a structural mapping plan.</summary>
    public static MorphPlan GetPlan<TSource, TDestination>(MorphOptions? options = null) =>
        Mapper(options).GetPlan<TSource, TDestination>();

    /// <summary>Returns structural validation diagnostics without evaluating source values.</summary>
    public static MorphPlan Validate<TSource, TDestination>(MorphOptions? options = null) => GetPlan<TSource, TDestination>(options);

    /// <summary>Clones supported mutable values, preserving graph identity where the destination can be allocated first.</summary>
    public static T DeepClone<T>(T source, MorphOptions? options = null) => Mapper(options).DeepClone(source);

    /// <summary>Creates a new public-member shell and preserves nested references.</summary>
    public static T ShallowClone<T>(T source, MorphOptions? options = null) => Mapper(options).ShallowClone(source);

    /// <summary>Copies converted public members into an existing mutable destination.</summary>
    public static void Copy(object source, object destination, MorphOptions? options = null) => Mapper(options).Copy(source, destination);

    internal static MorphMapper Mapper(MorphOptions? options) => options is null ? Default : new MorphMapper(options);
}

/// <summary>A reusable mapper with cached plans and independent per-run state.</summary>
public sealed class MorphMapper
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly ConditionalWeakTable<Type, Lookup> lookups = new();
    private readonly ConditionalWeakTable<Type, ConditionalWeakTable<Type, Layout>> layouts = new();
    private readonly RuleSet? rules;

    internal MorphMapper(MorphOptions? options, RuleSet? rules) : this(options) => this.rules = rules;

    /// <summary>Creates a mapper with the requested default policy.</summary>
    public MorphMapper(MorphOptions? options = null)
    {
        Options = (options ?? new MorphOptions()).Checked();
        Compiled = Options.Engine != MorphEngine.Reflection && RuntimeFeature.IsDynamicCodeCompiled;
        if (Options.Engine == MorphEngine.Compiled && !Compiled)
            throw new PlatformNotSupportedException("Compiled mapping requires runtime dynamic code.");
    }

    /// <summary>The immutable mapping policy.</summary>
    public MorphOptions Options { get; }
    internal bool Compiled { get; }

    /// <summary>Maps with this mapper's configuration.</summary>
    public TDestination Map<TDestination>(object? source) =>
        (TDestination)new MappingSession(this).Map(source, typeof(TDestination))!;

    /// <summary>Attempts mapping with this mapper's configuration.</summary>
    public MorphResult<TDestination> TryMap<TDestination>(object? source)
    {
        try { return new MorphResult<TDestination>(Map<TDestination>(source), [], Options.Culture); }
        catch (MorphException error)
        {
            return new MorphResult<TDestination>(default, [error.Diagnostic], Options.Culture);
        }
    }

    /// <summary>Maps JSON using bounded structural parsing and the requested destination type.</summary>
    public TDestination MapJson<TDestination>(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (json.Length > Options.MaxInputSize)
            throw Problems.Error("MORPH_INPUT_LIMIT", "$", typeof(string), typeof(TDestination), "The JSON input exceeds the configured size.");
        JsonDocument document;
        try
        {
            _ = StrictUtf8.GetByteCount(json);
            document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = Options.MaxDepth });
        }
        catch (Exception error) when (error is JsonException or EncoderFallbackException)
        {
            throw Problems.Error("MORPH_JSON", "$", typeof(string), typeof(TDestination), "The JSON document is invalid or too deep.");
        }
        using (document)
            return Map<TDestination>(document.RootElement);
    }

    /// <summary>Creates a public-member deep clone using the source runtime type.</summary>
    public T DeepClone<T>(T source) => source is null ? source :
        (T)new MappingSession(this, clone: true).Map(source, source.GetType())!;

    /// <summary>Copies the public outer shell, preserving nested references.</summary>
    public T ShallowClone<T>(T source) => source is null ? source :
        (T)new MappingSession(this, shallow: true, clone: true).Map(source, source.GetType())!;

    /// <summary>Copies allowed public setters and fields into an existing destination.</summary>
    public void Copy(object source, object destination)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        new MappingSession(this).Copy(source, destination);
    }

    /// <summary>Describes the static mapping contract and reports possible runtime-dependent bindings.</summary>
    public MorphPlan GetPlan<TSource, TDestination>() => Inspect(typeof(TSource), typeof(TDestination));

    internal MorphPlan Inspect(Type input, Type output)
    {
        var topRules = RulesFor(input, output, "$");
        if (Dynamic(input))
            return new Layout(input, output, new Lookup(Options), Options, topRules, dynamic: true).Plan;
        if (Conversions.IsScalar(Conversions.Unwrap(input)) || Conversions.IsScalar(Conversions.Unwrap(output)) ||
            Collections.ItemType(input) is not null || Collections.ItemType(output) is not null ||
            Conversions.Unsupported(input) || Conversions.Unsupported(output))
        {
            var supported = Layout.CanMap(input, output, Options);
            var diagnostics = supported ? Array.Empty<MorphDiagnostic>() :
                [Problems.Describe("MORPH_UNSUPPORTED", "$", input, output, "No compatible static conversion is available.")];
            return new MorphPlan(input, output, null, [new MorphBinding("$", "$", "Value")], diagnostics, Options.Culture);
        }

        var layout = LayoutFor(input, output, topRules);
        var diagnosticsList = new List<MorphDiagnostic>(layout.Diagnostics);
        var active = new HashSet<(Type Source, Type Target)> { (input, output) };
        CheckChildren(layout, "", 0);
        return new MorphPlan(input, output, layout.Plan.Constructor, layout.Plan.Bindings, diagnosticsList, Options.Culture);

        void CheckChildren(Layout current, string parent, int depth)
        {
            if (depth >= Math.Min(Options.MaxDepth, 16))
                return;
            foreach (var assignment in current.Assignments)
            {
                var from = Conversions.Unwrap(assignment.Slot.Type);
                var to = Conversions.Unwrap(assignment.Member.Type);
                if (Dynamic(from) || Conversions.IsScalar(from) || Conversions.IsScalar(to) ||
                    Conversions.Unsupported(from) || Conversions.Unsupported(to) || to.IsInterface || to.IsAbstract ||
                    Options.Converters.Any(converter => converter.CanConvert(from, to)) ||
                    Collections.ItemType(from) is not null || Collections.ItemType(to) is not null || !active.Add((from, to)))
                    continue;
                var child = LayoutFor(from, to, null);
                var at = parent.Length == 0 ? assignment.Member.Name : parent + "." + assignment.Member.Name;
                diagnosticsList.AddRange(child.Diagnostics.Select(issue => issue with
                {
                    Path = issue.Path == "$" ? at : at + "." + issue.Path
                }));
                CheckChildren(child, at, depth + 1);
                active.Remove((from, to));
            }
        }

        static bool Dynamic(Type type) => type == typeof(object) || type == typeof(JsonElement) ||
            typeof(IDictionary).IsAssignableFrom(type) || Collections.DictionaryTypes(type) is not null;
    }

    internal Lookup LookupFor(Type input) => lookups.GetValue(input, type => Lookup.Typed(type, Options, Options.Flatten));

    internal Layout LayoutFor(Type input, Type output, RuleSet? applied)
    {
        if (applied is not null)
            return configured.GetValue(input, type => new Layout(type, output, LookupFor(type), Options, applied, dynamic: false));
        return layouts.GetValue(input, static _ => new ConditionalWeakTable<Type, Layout>())
            .GetValue(output, type => new Layout(input, type, LookupFor(input), Options, null, dynamic: false));
    }

    private readonly ConditionalWeakTable<Type, Layout> configured = new();

    internal RuleSet? RulesFor(Type input, Type output, string path) =>
        path == "$" && rules is not null && rules.Input.IsAssignableFrom(input) && rules.Output == output ? rules : null;
}
