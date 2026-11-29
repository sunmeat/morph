using System.Globalization;
using System.Runtime.CompilerServices;

namespace Sunmeat.Morph.Tests;

public sealed class GraphAndUpdateTests
{
    [Theory]
    [InlineData(MorphEngine.Reflection)]
    [InlineData(MorphEngine.Compiled)]
    public void DeepCloneBreaksMutableLinksAndPreservesAliases(MorphEngine engine)
    {
        var child = new Branch { Name = "Shared" };
        var root = new Branch { Name = "Root", Children = [child, child], Relatives = new Dictionary<string, Branch> { ["A"] = child } };
        child.Parent = root;
        root.Parent = root;
        var copy = Morph.DeepClone(root, new MorphOptions { Engine = engine });
        Assert.NotSame(root, copy);
        Assert.NotSame(root.Children, copy.Children);
        Assert.NotSame(child, copy.Children[0]);
        Assert.Same(copy.Children[0], copy.Children[1]);
        Assert.Same(copy.Children[0], copy.Relatives["A"]);
        Assert.Same(copy, copy.Parent);
        Assert.Same(copy, copy.Children[0].Parent);
        copy.Children[0].Name = "Changed";
        Assert.Equal("Shared", child.Name);
    }

    [Fact]
    public void ShallowCloneCreatesAnOuterShellAndKeepsNestedReferences()
    {
        var node = new Branch { Name = "Example", Children = [new Branch()], Password = "private-fixture" };
        var copy = Morph.ShallowClone(node);
        Assert.NotSame(node, copy);
        Assert.Same(node.Children, copy.Children);
        Assert.Same(node.Children[0], copy.Children[0]);
        Assert.Equal("", copy.Password);
        Assert.Equal("", Morph.DeepClone(node).Password);
        Assert.DoesNotContain("Password", Morph.Map<Dictionary<string, object?>>(node).Keys);
    }

    [Fact]
    public void CyclesEnforcePoliciesAndSharedNodesCanBeCopiedTwice()
    {
        var root = new Branch();
        root.Parent = root;
        Assert.Equal("MORPH_CYCLE", Assert.Throws<MorphException>(() =>
            Morph.DeepClone(root, new MorphOptions { CycleHandling = MorphCycleHandling.Throw })).Diagnostic.Code);
        Assert.Null(Morph.DeepClone(root, new MorphOptions { CycleHandling = MorphCycleHandling.Skip }).Parent);
        Assert.Throws<MorphException>(() => Morph.DeepClone(root, new MorphOptions { PreserveReferences = false }));

        var leaf = new Branch();
        var expanded = Morph.DeepClone(new Branch { Children = [leaf, leaf] }, new MorphOptions { PreserveReferences = false });
        Assert.NotSame(expanded.Children[0], expanded.Children[1]);
    }

    [Fact]
    public void DeepClonePreservesConcreteDerivedTypesAndSetComparers()
    {
        Animal source = new Cat { Name = "Sample", Lives = 9 };
        var kennel = new Kennel { Pet = source };
        var cloned = Assert.IsType<Cat>(Morph.DeepClone(kennel).Pet);
        Assert.NotSame(source, cloned);
        Assert.Equal(9, cloned.Lives);
        var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Example" };
        Assert.Contains("EXAMPLE", Morph.DeepClone(tags), StringComparer.OrdinalIgnoreCase);
        Assert.Same(StringComparer.OrdinalIgnoreCase, Morph.DeepClone(tags).Comparer);
        Assert.True(Morph.DeepClone(new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Test"] = 1 }).ContainsKey("TEST"));
    }

    [Fact]
    public void CollectionShellsHandleSelfReferencesAndConstructorCyclesAreReported()
    {
        var source = new List<object>();
        source.Add(source);
        var copy = Morph.DeepClone(source);
        Assert.Same(copy, copy[0]);
        var map = new Dictionary<string, object>();
        map["self"] = map;
        var mapped = Morph.DeepClone(map);
        Assert.Same(mapped, mapped["self"]);

        var loop = new ConstructorNode(null);
        loop.Next = loop;
        Assert.Equal("MORPH_CYCLE", Assert.Throws<MorphException>(() => Morph.DeepClone(loop)).Diagnostic.Code);
    }

    [Fact]
    public void IgnoreAppliesToSourceTargetAndExplicitExpressions()
    {
        var source = new Branch { Name = "Example", Password = "secret-fixture" };
        var dest = Morph.Map<PublicView>(source);
        Assert.Equal("", dest.Password);
        Assert.Throws<ArgumentException>(() => Morph.Configure<Branch, PublicView>().Map(x => x.Name, x => x.Password));
        Assert.Throws<ArgumentException>(() => Morph.Configure<Branch, PublicView>().Map(x => x.Excluded, x => x.Name));
        var members = Morph.GetPlan<Branch, PublicView>().ToJson();
        Assert.DoesNotContain("secret-fixture", members, StringComparison.Ordinal);
    }

    [Fact]
    public void CopyStagesConversionsBeforeAnyMutationAndLeavesInitializationMembersAlone()
    {
        var user = new Entity { Name = "Original", Limit = 7, Nickname = "before", Code = "initial" };
        var failure = Assert.Throws<MorphException>(() => Morph.Copy(new { Name = "Next", Limit = "9999999999999", Code = "changed" }, user));
        Assert.Equal("MORPH_CONVERSION", failure.Diagnostic.Code);
        Assert.Equal("Original", user.Name);
        Assert.Equal(7, user.Limit);
        Morph.Copy(new { Name = "Next", Limit = "8", Nickname = (string?)null, Code = "ignored" }, user,
            new MorphOptions { NullHandling = MorphNullHandling.Skip });
        Assert.Equal("Next", user.Name);
        Assert.Equal(8, user.Limit);
        Assert.Equal("before", user.Nickname);
        Assert.Equal("initial", user.Code);
    }

    [Fact]
    public void PartialUpdatesDiscriminateMissingNullAndPrivilegeFields()
    {
        var user = new Entity { Name = "Original", Nickname = "Initial", Limit = 7 };
        Morph.Update(user, new EntityPatch { Nickname = Optional<string?>.Some(null), Limit = 0 }, fields =>
        {
            fields.Allow(x => x.Name).Allow(x => x.Nickname).Allow(x => x.Limit);
        });
        Assert.Equal("Original", user.Name);
        Assert.Null(user.Nickname);
        Assert.Equal(0, user.Limit);
        Morph.UpdateJson(user, """{"Name":"Changed","IsAdmin":true}""", fields => fields.Allow(x => x.Name));
        Assert.Equal("Changed", user.Name);
        Assert.False(user.IsAdmin);
        Assert.Throws<MorphException>(() => Morph.UpdateJson(user, """{"IsAdmin":true,"Name":"Forbidden"}""", fields =>
        {
            fields.Allow(x => x.Name);
            fields.RejectUnlisted = true;
        }));
        Assert.Equal("Changed", user.Name);
        Assert.Throws<ArgumentException>(() => Morph.Update(user, new { Name = "One" }, _ => { }));
    }

    [Fact]
    public void JsonCanPopulateTypedOptionalFieldsAndParsesNumberTokensInvariantly()
    {
        var patch = Morph.MapJson<EntityPatch>("""{"Nickname":null,"Limit":0}""");
        Assert.False(patch.Name.HasValue);
        Assert.True(patch.Nickname.HasValue);
        Assert.Null(patch.Nickname.Value);
        Assert.True(patch.Limit.HasValue);
        Assert.Equal(0, patch.Limit.Value);
        var culture = new MorphOptions { Culture = CultureInfo.GetCultureInfo("uk-UA") };
        Assert.Equal(12.5, Morph.MapJson<double>("12.5", culture));
        Assert.Equal(12.5f, Morph.MapJson<float>("12.5", culture));
    }

    [Fact]
    public void MergeCreatesASeparateGraphAndHonorsNullAndDefaultPolicies()
    {
        var first = new Entity { Name = "Before", Nickname = "Keep", Limit = 7, Home = new Address { City = "Kyiv" } };
        var incoming = new { Name = "After", Nickname = (string?)null, Limit = 0 };
        var result = Morph.Merge(first, incoming, new MorphMergeOptions { IgnoreNullValues = true });
        Assert.Equal("After", result.Name);
        Assert.Equal("Keep", result.Nickname);
        Assert.Equal(0, result.Limit);
        Assert.NotSame(first.Home, result.Home);
        Assert.Equal("Before", first.Name);
        Morph.MergeInto(first, new { Name = "Unused" }, new MorphMergeOptions { PreferExistingNonNull = true });
        Assert.Equal("Before", first.Name);
    }

    [Fact]
    public void KeyedMergeRespectsOrderRemovalOptionsAndCompositeKeys()
    {
        Item[] before = [new(10, "UA", "old"), new(10, "US", "retained")];
        Item[] incoming = [new(10, "UA", "change"), new(20, "UA", "new")];
        var result = Morph.MergeCollections(before, incoming, x => (x.Id, x.Region));
        Assert.Equal(["change", "retained", "new"], result.Select(x => x.Name));
        var removed = Morph.MergeCollections(before, incoming, x => (x.Id, x.Region),
            new CollectionMergeOptions { RemoveMissing = true }, merge: (a, b) => b with { Name = a.Name + "+" + b.Name });
        Assert.Equal(["old+change", "new"], removed.Select(x => x.Name));
        Assert.False(ReferenceEquals(incoming[1], removed[1]));
        Assert.Throws<MorphException>(() => Morph.MergeCollections(before, incoming, x => x.Id));
    }

    [Fact]
    public async Task AsyncStreamingMapsItemsAndHonorsCancellation()
    {
        var mapped = new List<ExampleView>();
        await foreach (var item in Morph.MapManyAsync<Example, ExampleView>(Read()))
            mapped.Add(item);
        Assert.Equal(["one", "two"], mapped.Select(x => x.Name));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in Morph.MapManyAsync<Example, ExampleView>(Read(), cancellationToken: cancelled.Token)) { }
        });
    }

    [Fact]
    public void LimitsAndUnsupportedResourcesReturnSanitizedErrors()
    {
        using var stream = new MemoryStream();
        Assert.Equal("MORPH_UNSUPPORTED", Assert.Single(Morph.TryMap<object>(stream).Errors).Code);
        Assert.Throws<MorphException>(() => Morph.MapMany<int>(Enumerable.Range(0, 10), new MorphOptions { MaxCollectionSize = 2 }));
        Assert.Throws<MorphException>(() => Morph.MapJson<Example>("{\"Name\":\"too long\"}", new MorphOptions { MaxInputSize = 2 }));
        Assert.Throws<MorphException>(() => Morph.DeepClone(new Branch { Parent = new Branch { Parent = new Branch() } },
            new MorphOptions { MaxDepth = 1 }));
        var result = Morph.TryMap<int>("secret-fixture", new MorphOptions { Culture = CultureInfo.GetCultureInfo("uk-UA") });
        Assert.Contains("Перевірку не пройдено", result.ToText(), StringComparison.Ordinal);
        Assert.DoesNotContain("secret-fixture", result.ToMarkdown(), StringComparison.Ordinal);
    }

    private static async IAsyncEnumerable<Example> Read([EnumeratorCancellation] CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        yield return new Example("one");
        await Task.Yield();
        token.ThrowIfCancellationRequested();
        yield return new Example("two");
    }

    public sealed class Branch
    {
        public string Name { get; set; } = "";
        [MorphIgnore] public string Password { get; set; } = "";
        public Branch? Parent { get; set; }
        public List<Branch> Children { get; set; } = [];
        public Dictionary<string, Branch> Relatives { get; set; } = [];
    }
    public sealed class PublicView
    {
        public string Name { get; set; } = "";
        public string Password { get; set; } = "";
        [MorphIgnore] public string Excluded { get; set; } = "";
    }

    public abstract class Animal { public string Name { get; set; } = ""; }
    public sealed class Cat : Animal { public int Lives { get; set; } }
    public sealed class Kennel { public Animal? Pet { get; set; } }
    public sealed class ConstructorNode(ConstructorNode? next) { public ConstructorNode? Next { get; set; } = next; }
    public sealed class Address { public string City { get; set; } = ""; }
    public sealed class Entity
    {
        public string Name { get; set; } = "";
        public string? Nickname { get; set; }
        public int Limit { get; set; }
        public bool IsAdmin { get; set; }
        public string Code { get; init; } = "";
        public Address Home { get; set; } = new();
    }
    public sealed class EntityPatch
    {
        public Optional<string> Name { get; init; }
        public Optional<string?> Nickname { get; init; }
        public Optional<int> Limit { get; init; }
    }
    public sealed record Item(int Id, string Region, string Name);
    public sealed record Example(string Name);
    public sealed record ExampleView(string Name);
}
