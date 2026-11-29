using System.Collections.Immutable;
using System.Globalization;

namespace Sunmeat.Morph;

/// <summary>Excludes a public member from Morph's member-based operations.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
public sealed class MorphIgnoreAttribute : Attribute;

/// <summary>Controls convention matching for source and destination names.</summary>
public enum MorphNaming
{
    /// <summary>Matches names ordinally.</summary>
    Exact,
    /// <summary>Matches names without case.</summary>
    IgnoreCase,
    /// <summary>Matches names without case, underscores, hyphens or spaces.</summary>
    Separated
}

/// <summary>Controls built-in conversions.</summary>
public enum MorphConversionPolicy
{
    /// <summary>Requires compatible types or an explicit converter.</summary>
    Strict,
    /// <summary>Enables common conversions and checks numeric round trips.</summary>
    Safe,
    /// <summary>Enables numeric narrowing with rounding or truncation. Overflow still fails.</summary>
    Permissive
}

/// <summary>Controls propagation of explicitly supplied nulls.</summary>
public enum MorphNullHandling
{
    /// <summary>Writes null to members and values that accept it.</summary>
    Preserve,
    /// <summary>Leaves the destination member unchanged when its input is null.</summary>
    Skip,
    /// <summary>Rejects null mapping inputs.</summary>
    Throw
}

/// <summary>Controls revisits to a reference on the active mapping path.</summary>
public enum MorphCycleHandling
{
    /// <summary>Preserves cycles when the destination shell is already allocated.</summary>
    Preserve,
    /// <summary>Rejects cycles even when an allocated destination is available.</summary>
    Throw,
    /// <summary>Substitutes null at cycle edges that accept null.</summary>
    Skip
}

/// <summary>Controls member accessor implementation.</summary>
public enum MorphEngine
{
    /// <summary>Uses compiled accessors when dynamic compilation is available.</summary>
    Auto,
    /// <summary>Uses reflection for public member access.</summary>
    Reflection,
    /// <summary>Requires compiled accessors. Boxed struct assignments still use reflection.</summary>
    Compiled
}

/// <summary>The policies and budgets of a mapper. Value-producing callbacks must be safe to share if used concurrently.</summary>
public sealed record MorphOptions
{
    /// <summary>Convention used to match names.</summary>
    public MorphNaming Naming { get; init; } = MorphNaming.IgnoreCase;
    /// <summary>Built-in conversion setting.</summary>
    public MorphConversionPolicy ConversionPolicy { get; init; } = MorphConversionPolicy.Safe;
    /// <summary>Default per-member null behavior.</summary>
    public MorphNullHandling NullHandling { get; init; } = MorphNullHandling.Preserve;
    /// <summary>Revisit strategy for active object graphs.</summary>
    public MorphCycleHandling CycleHandling { get; init; } = MorphCycleHandling.Preserve;
    /// <summary>Retains shared references per source reference and destination contract.</summary>
    public bool PreserveReferences { get; init; } = true;
    /// <summary>Requires input for every public destination member writable at construction.</summary>
    public bool RequireAllDestinationMembers { get; init; }
    /// <summary>Pairs concatenated destination names with unique nested source paths.</summary>
    public bool Flatten { get; init; } = true;
    /// <summary>Uses public contracts with the selected accessor implementation.</summary>
    public MorphEngine Engine { get; init; }
    /// <summary>Date, number and human-readable report culture. Defaults to invariant.</summary>
    public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;
    /// <summary>Maximum traversal depth, with the root at level zero.</summary>
    public int MaxDepth { get; init; } = 64;
    /// <summary>Maximum total nodes visited during one operation.</summary>
    public int MaxNodes { get; init; } = 1_000_000;
    /// <summary>Maximum length of each input collection or dictionary.</summary>
    public int MaxCollectionSize { get; init; } = 100_000;
    /// <summary>Maximum characters for JSON input and individual scalar strings.</summary>
    public int MaxInputSize { get; init; } = 4 * 1024 * 1024;
    /// <summary>Trusted conversion delegates, consulted in registration order.</summary>
    public ImmutableArray<IMorphConverter> Converters { get; init; } = [];

    internal MorphOptions Checked()
    {
        if (!Enum.IsDefined(Naming) || !Enum.IsDefined(ConversionPolicy) || !Enum.IsDefined(NullHandling) ||
            !Enum.IsDefined(CycleHandling) || !Enum.IsDefined(Engine) || Culture is null ||
            MaxDepth is < 1 or > 256 || MaxNodes is < 1 or > 10_000_000 ||
            MaxCollectionSize is < 1 or > 1_000_000 || MaxInputSize is < 1 or > 128 * 1024 * 1024 ||
            Converters.IsDefault || Converters.Any(item => item is null))
            throw new ArgumentException("Invalid Morph options.");
        return this with { Culture = CultureInfo.ReadOnly((CultureInfo)Culture.Clone()) };
    }
}

/// <summary>A trusted user converter. Exceptions from its implementation propagate to the caller.</summary>
public interface IMorphConverter
{
    /// <summary>Reports support for a declared source and destination pair.</summary>
    bool CanConvert(Type sourceType, Type destinationType);
    /// <summary>Converts a non-null input.</summary>
    object? Convert(object source, Type destinationType, CultureInfo culture);
}

/// <summary>Distinguishes an absent patch value from an explicit null or default.</summary>
public readonly struct Optional<T> : IOptionalValue
{
    private readonly T? value;

    private Optional(T? value) => (this.value, HasValue) = (value, true);

    /// <summary>Whether the patch includes this member.</summary>
    public bool HasValue { get; }

    /// <summary>The supplied value. Throws when this member is absent.</summary>
    public T? Value => HasValue ? value : throw new InvalidOperationException("No optional value was supplied.");

    /// <summary>Creates an explicitly supplied value, including null where permitted.</summary>
    public static Optional<T> Some(T? value) => new(value);

    /// <summary>Marks a value as supplied.</summary>
    public static implicit operator Optional<T>(T? value) => Some(value);

    object? IOptionalValue.Untyped => value;
}

internal interface IOptionalValue
{
    bool HasValue { get; }
    object? Untyped { get; }
}
