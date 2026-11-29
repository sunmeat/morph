using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;
using Force.DeepCloner;
using Mapster;
using Sunmeat.Morph;

// AgileMapper's distributed assembly triggers the validator even with an optimized benchmark build.
var config = DefaultConfig.Instance.WithOptions(ConfigOptions.DisableOptimizationsValidator);
BenchmarkSwitcher.FromAssembly(typeof(NestedMappingBenchmarks).Assembly).Run(args, config);

[MemoryDiagnoser]
public class NestedMappingBenchmarks
{
    private readonly PersonSource source = new() { Id = 18, Name = "Example", Location = new() { City = "Kyiv" } };
    private readonly MorphMapper compiled = Morph.CreateMapper(new MorphOptions { Engine = MorphEngine.Compiled });
    private readonly MorphMapper reflected = Morph.CreateMapper(new MorphOptions { Engine = MorphEngine.Reflection });
    private readonly GeneratedMapper generated = new();

    [GlobalSetup]
    public void Prime()
    {
        var expected = Manual();
        foreach (var value in new[] { MorphCompiled(), MorphReflection(), Mapster(), Mapperly(), AgileMapper() })
            if (value.Id != expected.Id || value.Name != expected.Name || value.Location.City != expected.Location.City ||
                ReferenceEquals(value.Location, source.Location))
                throw new InvalidOperationException("Benchmark fixtures must produce equivalent DTOs.");
    }

    [Benchmark(Baseline = true)]
    public PersonView Manual() => new() { Id = source.Id, Name = source.Name, Location = new() { City = source.Location.City } };
    [Benchmark] public PersonView MorphCompiled() => compiled.Map<PersonView>(source);
    [Benchmark] public PersonView MorphReflection() => reflected.Map<PersonView>(source);
    [Benchmark] public PersonView Mapster() => source.Adapt<PersonView>();
    [Benchmark] public PersonView Mapperly() => generated.Map(source);
    [Benchmark] public PersonView AgileMapper() => AgileObjects.AgileMapper.Mapper.Map(source).ToANew<PersonView>();
}

[MemoryDiagnoser]
public class PublicCloneBenchmarks
{
    private PersonSource source = null!;

    [GlobalSetup]
    public void Prepare()
    {
        source = new PersonSource { Id = 18, Name = "Example", Location = new() { City = "Kyiv" } };
        foreach (var clone in new[] { MorphClone(), DeepCloner() })
            if (ReferenceEquals(clone, source) || ReferenceEquals(clone.Location, source.Location) || clone.Location.City != "Kyiv")
                throw new InvalidOperationException("Clone operations must allocate independent public graphs.");
    }

    [Benchmark(Baseline = true)]
    public PersonSource ManualDeepClone() =>
        new() { Id = source.Id, Name = source.Name, Location = new() { City = source.Location.City } };
    [Benchmark] public PersonSource MorphClone() => Morph.DeepClone(source);
    [Benchmark] public PersonSource DeepCloner() => source.DeepClone();
}

[MemoryDiagnoser]
public class CollectionBenchmarks
{
    [Params(100, 10_000, 100_000)] public int Count { get; set; }
    private Item[] sources = null!;

    [GlobalSetup]
    public void Prepare() => sources = Enumerable.Range(0, Count).Select(i => new Item(i, "Example")).ToArray();

    [Benchmark(Baseline = true)]
    public List<ItemView> Manual() => sources.Select(x => new ItemView(x.Id, x.Name)).ToList();

    [Benchmark] public List<ItemView> MorphCollection() => Morph.MapMany<ItemView>(sources);
}

[MemoryDiagnoser]
public class PlanAndConversionBenchmarks
{
    private readonly Dictionary<string, object?> source = new() { ["Id"] = "17", ["Name"] = "Example" };
    private readonly Item item = new(17, "Example");

    [Benchmark] public MorphPlan ConstructPlan() => Morph.CreateMapper().GetPlan<Item, ItemView>();
    [Benchmark] public ItemView MapImmutable() => Morph.Map<ItemView>(item);
    [Benchmark] public ItemView ConvertStringDictionary() => Morph.Map<ItemView>(source);
    [Benchmark]
    public ItemView[] FourConcurrentMappings()
    {
        var result = new ItemView[4];
        Parallel.For(0, result.Length, index => result[index] = Morph.Map<ItemView>(item));
        return result;
    }
}

[MemoryDiagnoser]
public class ColdStartBenchmarks
{
    private readonly PersonSource source = new() { Id = 18, Name = "Example", Location = new() { City = "Kyiv" } };
    [Benchmark] public PersonView FirstCompiledMapping() => Morph.Map<PersonView>(source);
}

[Riok.Mapperly.Abstractions.Mapper]
public partial class GeneratedMapper
{
    public partial PersonView Map(PersonSource source);
    private partial LocationView Map(LocationSource source);
}
public sealed class PersonSource
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public LocationSource Location { get; set; } = new();
}
public sealed class LocationSource { public string City { get; set; } = ""; }
public sealed class PersonView
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public LocationView Location { get; set; } = new();
}
public sealed class LocationView { public string City { get; set; } = ""; }
public sealed record Item(int Id, string Name);
public sealed record ItemView(int Id, string Name);
