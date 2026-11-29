namespace Sunmeat.Morph.Extensions;

/// <summary>Optional convenience methods for object mapping and cloning.</summary>
public static class MorphExtensions
{
    /// <summary>Maps an object to the requested type.</summary>
    public static TDestination MapTo<TDestination>(this object? source, MorphOptions? options = null) =>
        Morph.Map<TDestination>(source, options);

    /// <summary>Clones the source's supported public graph.</summary>
    public static T DeepClone<T>(this T source, MorphOptions? options = null) => Morph.DeepClone(source, options);

    /// <summary>Returns a string-keyed snapshot of the public members.</summary>
    public static Dictionary<string, object?> ToMorphDictionary(this object source, MorphOptions? options = null) =>
        Morph.Map<Dictionary<string, object?>>(source, options);
}
