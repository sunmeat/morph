using System.Linq.Expressions;

namespace Sunmeat.Morph;

/// <summary>Allowlist for updates to one destination type.</summary>
public sealed class MorphUpdateOptions<T>
{
    private readonly HashSet<string> names = new(StringComparer.Ordinal);

    /// <summary>Whether to fail when the source includes any member outside the allowed set.</summary>
    public bool RejectUnlisted { get; set; }
    internal IReadOnlySet<string> Names => names;

    /// <summary>Permits updating a single mutable public destination member.</summary>
    public MorphUpdateOptions<T> Allow<TMember>(Expression<Func<T, TMember>> member)
    {
        names.Add(Selector.Name(member));
        return this;
    }
}

/// <summary>Controls merging into a public-member destination.</summary>
public sealed record MorphMergeOptions
{
    /// <summary>Skips explicit null incoming values.</summary>
    public bool IgnoreNullValues { get; init; }
    /// <summary>Preserves every existing non-null member, including zero and false.</summary>
    public bool PreferExistingNonNull { get; init; }
}

/// <summary>Policy for forming a collection by unique key.</summary>
public sealed record CollectionMergeOptions
{
    /// <summary>Adds keys introduced by the second collection.</summary>
    public bool AddMissing { get; init; } = true;
    /// <summary>Uses the incoming model for a matched key, with an optional merge callback.</summary>
    public bool UpdateExisting { get; init; } = true;
    /// <summary>Removes keys absent from the second collection.</summary>
    public bool RemoveMissing { get; init; }
}

public static partial class Morph
{
    /// <summary>Updates only explicitly allowed, supplied destination members.</summary>
    public static void Update<T>(T destination, object changes, Action<MorphUpdateOptions<T>> configure,
        MorphOptions? options = null) where T : class
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(changes);
        ArgumentNullException.ThrowIfNull(configure);
        var permissions = new MorphUpdateOptions<T>();
        configure(permissions);
        if (permissions.Names.Count == 0)
            throw new ArgumentException("Allow at least one mutable destination member.");
        new MappingSession(Mapper(options)).Copy(changes, destination, permissions.Names, permissions.RejectUnlisted);
    }

    /// <summary>Maps a JSON partial update into explicitly allowed mutable members.</summary>
    public static void UpdateJson<T>(T destination, string changes, Action<MorphUpdateOptions<T>> configure,
        MorphOptions? options = null) where T : class
    {
        var patch = Mapper(options).MapJson<Dictionary<string, System.Text.Json.JsonElement>>(changes);
        Update(destination, patch, configure, options);
    }

    /// <summary>Clones the first object and replaces supplied writable members from the second.</summary>
    public static T Merge<T>(T first, object incoming, MorphMergeOptions? merge = null, MorphOptions? options = null) where T : class
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(incoming);
        var mapper = Mapper(options);
        var copy = mapper.DeepClone(first);
        new MappingSession(mapper).Copy(incoming, copy, skipNull: merge?.IgnoreNullValues == true,
            preferExisting: merge?.PreferExistingNonNull == true);
        return copy;
    }

    /// <summary>Applies merge policy to an existing mutable object.</summary>
    public static void MergeInto(object destination, object incoming, MorphMergeOptions? merge = null, MorphOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(incoming);
        new MappingSession(Mapper(options)).Copy(incoming, destination, skipNull: merge?.IgnoreNullValues == true,
            preferExisting: merge?.PreferExistingNonNull == true);
    }

    /// <summary>Builds a new collection by unique key, preserving destination order and appending new keys.</summary>
    public static List<T> MergeCollections<T, TKey>(IEnumerable<T> existing, IEnumerable<T> incoming, Func<T, TKey> keySelector,
        CollectionMergeOptions? options = null, IEqualityComparer<TKey>? comparer = null, Func<T, T, T>? merge = null,
        MorphOptions? mapping = null) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(incoming);
        ArgumentNullException.ThrowIfNull(keySelector);
        options ??= new CollectionMergeOptions();
        var mapper = Mapper(mapping);
        var old = Index(existing);
        var next = Index(incoming);
        var staged = new List<T>();
        foreach (var key in old.Keys)
        {
            var value = old.Items[key];
            if (next.Items.TryGetValue(key, out var change))
                staged.Add(!options.UpdateExisting ? value : merge is null ? change : merge(value, change));
            else if (!options.RemoveMissing)
                staged.Add(value);
        }
        if (options.AddMissing)
            foreach (var key in next.Keys)
                if (!old.Items.ContainsKey(key))
                    staged.Add(next.Items[key]);

        // Clone the completed collection in one graph pass so aliases between items survive.
        return mapper.DeepClone(staged);

        (Dictionary<TKey, T> Items, List<TKey> Keys) Index(IEnumerable<T> source)
        {
            var result = new Dictionary<TKey, T>(comparer);
            var keys = new List<TKey>();
            foreach (var item in source)
            {
                if (result.Count >= mapper.Options.MaxCollectionSize)
                    throw Problems.Error("MORPH_COLLECTION_LIMIT", "$", typeof(T), typeof(T), "The collection size limit was exceeded.");
                var key = keySelector(item);
                if (key is null || !result.TryAdd(key, item))
                    throw Problems.Error("MORPH_DUPLICATE", "$", typeof(T), typeof(T), "The collection contains a missing or duplicate identity.");
                keys.Add(key);
            }
            return (result, keys);
        }
    }
}
