using System.Linq.Expressions;

namespace Sunmeat.Morph;

/// <summary>Builds an immutable reusable mapping for a pair of root types.</summary>
public sealed class MorphConfiguration<TSource, TDestination>
{
    private readonly MorphOptions? options;
    private readonly Dictionary<string, SourceSlot> mappings = new(StringComparer.Ordinal);
    private readonly HashSet<string> ignored = new(StringComparer.Ordinal);
    private Func<object, object>? factory;
    private string? latest;

    internal MorphConfiguration(MorphOptions? options) => this.options = options;

    /// <summary>Maps a destination member from a typed expression.</summary>
    public MorphConfiguration<TSource, TDestination> Map<TMember, TValue>(
        Expression<Func<TDestination, TMember>> destination, Expression<Func<TSource, TValue>> source)
    {
        var name = Selector.Name(destination);
        ArgumentNullException.ThrowIfNull(source);
        Selector.RejectIgnoredReads(source);
        var compiled = source.Compile(preferInterpretation: !System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeCompiled);
        mappings[name] = new SourceSlot("(configured)", typeof(TValue), (value, _) => compiled((TSource)value), Custom: true);
        ignored.Remove(name);
        latest = name;
        return this;
    }

    /// <summary>Supplies a constant destination value.</summary>
    public MorphConfiguration<TSource, TDestination> Constant<TMember>(Expression<Func<TDestination, TMember>> destination, TMember value) =>
        Map(destination, _ => value);

    /// <summary>Applies a condition to the most recently configured mapping only.</summary>
    public MorphConfiguration<TSource, TDestination> When(Func<TSource, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        if (latest is null)
            throw new InvalidOperationException("Configure a member before adding a condition.");
        mappings[latest] = mappings[latest] with { Condition = value => condition((TSource)value) };
        return this;
    }

    /// <summary>Excludes a named destination member from runtime mapping.</summary>
    public MorphConfiguration<TSource, TDestination> Ignore<TMember>(Expression<Func<TDestination, TMember>> destination)
    {
        var name = Selector.Name(destination, permitIgnored: true);
        ignored.Add(name);
        mappings.Remove(name);
        latest = null;
        return this;
    }

    /// <summary>Supplies a trusted destination factory.</summary>
    public MorphConfiguration<TSource, TDestination> ConstructUsing(Func<TSource, TDestination> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        factory = source => create((TSource)source)!;
        return this;
    }

    /// <summary>Freezes the configuration for concurrent reuse.</summary>
    public TypedMorphMapper<TSource, TDestination> Build() => new(new MorphMapper(options,
        new RuleSet(typeof(TSource), typeof(TDestination), new Dictionary<string, SourceSlot>(mappings, StringComparer.Ordinal),
            new HashSet<string>(ignored, StringComparer.Ordinal), factory)));
}

/// <summary>A reusable typed mapping with a fixed source and destination.</summary>
public sealed class TypedMorphMapper<TSource, TDestination>
{
    private readonly MorphMapper mapper;
    internal TypedMorphMapper(MorphMapper mapper) => this.mapper = mapper;

    /// <summary>Maps a source model.</summary>
    public TDestination Map(TSource source) => mapper.Map<TDestination>(source);
    /// <summary>Attempts mapping and returns a diagnostic result.</summary>
    public MorphResult<TDestination> TryMap(TSource source) => mapper.TryMap<TDestination>(source);
    /// <summary>Creates a structural mapping plan.</summary>
    public MorphPlan GetPlan() => mapper.GetPlan<TSource, TDestination>();
    /// <summary>Validates the structural mapping contract.</summary>
    public MorphPlan ValidateConfiguration() => GetPlan();
}

internal static class Selector
{
    public static string Name(LambdaExpression selector, bool permitIgnored = false)
    {
        ArgumentNullException.ThrowIfNull(selector);
        var body = selector.Body is UnaryExpression { NodeType: ExpressionType.Convert } conversion ? conversion.Operand : selector.Body;
        if (body is not MemberExpression member || member.Expression != selector.Parameters[0] ||
            !Contract.For(selector.Parameters[0].Type).Members.Any(item => item.Info == member.Member && (permitIgnored || !item.Ignored)))
            throw new ArgumentException("Choose a direct non-excluded public member.", nameof(selector));
        return member.Member.Name;
    }

    public static void RejectIgnoredReads(LambdaExpression expression) => new IgnoreGuard().Visit(expression);

    private sealed class IgnoreGuard : ExpressionVisitor
    {
        protected override Expression VisitMember(MemberExpression node)
        {
            if (Attribute.IsDefined(node.Member, typeof(MorphIgnoreAttribute), inherit: true))
                throw new ArgumentException("A configured expression cannot read an excluded member.");
            return base.VisitMember(node);
        }
    }
}
