namespace Sunmeat.Morph.Tests;

public sealed class BoundaryTests
{
    [Fact]
    public void CheckedNarrowingAgreesWithIntegerRangeAcrossSeededInputs()
    {
        var random = new Random(17051);
        var inputs = new[] { -1, 0, 255, 256, int.MinValue, int.MaxValue }
            .Concat(Enumerable.Range(0, 100).Select(_ => random.Next(-256, 512)));
        foreach (var input in inputs)
        {
            var success = Morph.TryMap<byte>(input, out var mapped);
            Assert.Equal(input is >= byte.MinValue and <= byte.MaxValue, success);
            if (success)
                Assert.Equal(input, mapped);
        }
    }

    [Theory]
    [InlineData(MorphEngine.Compiled)]
    [InlineData(MorphEngine.Reflection)]
    public void ApplicationMemberFailuresAreReportedWithoutRawValues(MorphEngine engine)
    {
        var mapper = Morph.CreateMapper(new MorphOptions { Engine = engine });
        var read = Assert.Throws<MorphException>(() => mapper.Map<Text>(new FailingRead()));
        var write = Assert.Throws<MorphException>(() => mapper.Map<FailingWrite>(new Text()));
        Assert.Equal("MORPH_GETTER", read.Diagnostic.Code);
        Assert.Equal("MORPH_SETTER", write.Diagnostic.Code);
        Assert.DoesNotContain("private-fixture", read.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("private-fixture", write.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void StaticValidationReportsNestedIncompatibleMembersAndAcceptsOptionalArguments()
    {
        var plan = Morph.Validate<Wrapped<Text>, Wrapped<Count>>();
        Assert.False(plan.IsValid);
        Assert.Contains(plan.Diagnostics, issue => issue.Code == "MORPH_CONVERSION" && issue.Path == "Item.Value");
        Assert.True(Morph.GetPlan<int, long>().IsValid);
        Assert.False(Morph.GetPlan<Stream, DateTime>().IsValid);
        Assert.Equal(new Defaults("Example", 4), Morph.Map<Defaults>(new { Name = "Example" }));
    }

    [Theory]
    [InlineData("A..B", "MORPH_PATH")]
    [InlineData("a.b", "MORPH_DUPLICATE")]
    [InlineData("Z", "MORPH_LIMIT")]
    public void UnflattenRejectsInvalidAmbiguousAndOverBudgetPaths(string path, string code)
    {
        var entries = new Dictionary<string, object?> { ["A.B"] = 1, [path] = 2 };
        var limits = new MorphOptions { MaxNodes = path == "Z" ? 2 : 10 };
        Assert.Equal(code, Assert.Throws<MorphException>(() => Morph.Unflatten<Dictionary<string, object?>>(entries, limits)).Diagnostic.Code);
    }

    [Fact]
    public async Task StreamingStopsAtBudgetBeforeReturningAnExcessItem()
    {
        var streamed = new List<int>();
        var error = await Assert.ThrowsAsync<MorphException>(async () =>
        {
            await foreach (var item in Morph.MapManyAsync<string, int>(Inputs(), new MorphOptions { MaxCollectionSize = 2 }))
                streamed.Add(item);
        });
        Assert.Equal("MORPH_COLLECTION_LIMIT", error.Diagnostic.Code);
        Assert.Equal([1, 2], streamed);

        static async IAsyncEnumerable<string> Inputs()
        {
            yield return "1";
            await Task.Yield();
            yield return "2";
            yield return "3";
        }
    }

    [Fact]
    public void OptionalRootDistinguishesAbsenceFromAnExplicitNull()
    {
        Assert.False(Morph.Map<Optional<int>>(default(Optional<int>)).HasValue);
        Assert.False(Morph.TryMap<int>(default(Optional<int>)).IsSuccess);
        var present = Morph.Map<Optional<string?>>(null);
        Assert.True(present.HasValue);
        Assert.Null(present.Value);
        Assert.Equal(8, Morph.Map<int>(Optional<string>.Some("8")));
    }

    [Fact]
    public void JsonCollectionsAndDuplicateKeysUseTheSameLimitsAsOtherInputs()
    {
        Assert.Equal([1, 2], Morph.MapJson<int[]>("[1,2]"));
        Assert.Equal("MORPH_DUPLICATE", Assert.Throws<MorphException>(() =>
            Morph.MapJson<Dictionary<string, int>>("{\"key\":1,\"key\":2}")).Diagnostic.Code);
        Assert.Equal("MORPH_INPUT_LIMIT", Assert.Throws<MorphException>(() =>
            Morph.Map<int>("1234", new MorphOptions { MaxInputSize = 3 })).Diagnostic.Code);
    }

    public sealed class FailingRead { public string Value => throw new InvalidOperationException("private-fixture"); }
    public sealed class FailingWrite { public string Value { set => throw new InvalidOperationException("private-fixture"); } }
    public sealed class Text { public string Value { get; set; } = "Example"; }
    public sealed class Count { public Stream Value { get; set; } = Stream.Null; }
    public sealed class Wrapped<T> { public T? Item { get; set; } }
    public sealed record Defaults(string Name, int Attempts = 4);
}
