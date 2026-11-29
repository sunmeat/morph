using System.Collections.Immutable;
using System.Dynamic;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Sunmeat.Morph.Extensions;

namespace Sunmeat.Morph.Tests;

public sealed class MappingTests
{
    [Theory]
    [InlineData(MorphEngine.Reflection)]
    [InlineData(MorphEngine.Compiled)]
    [InlineData(MorphEngine.Auto)]
    public void MapsNestedMembersFieldsAndParameterizedRecords(MorphEngine engine)
    {
        var source = new Customer { Id = 42, Name = "Example", Address = new Home { City = "Kyiv" }, Tags = ["source"] };
        var view = Morph.Map<Customer, CustomerView>(source, new MorphOptions { Engine = engine });
        Assert.Equal(new CustomerView(42, "Example", new HomeView("Kyiv")), view);
        var copy = Morph.Map<Customer>(source, new MorphOptions { Engine = engine });
        Assert.Equal(42, copy.Id);
        Assert.NotSame(source.Address, copy.Address);
        Assert.NotSame(source.Tags, copy.Tags);
        Assert.Equal("Example", source.MapTo<CustomerView>().Name);
    }

    [Fact]
    public void RequiredAndInitOnlyMembersUseConstructorOrConstructionAssignments()
    {
        var result = Morph.Map<RequiredView>(new { Title = "Ready", Year = 2026 });
        Assert.Equal("Ready", result.Title);
        Assert.Equal(2026, result.Year);
        Assert.False(Morph.Validate<Blank, RequiredView>().IsValid);
        var failure = Morph.TryMap<RequiredView>(new { Title = (string?)null, Year = 2026 });
        Assert.False(failure.IsSuccess);
        Assert.Equal("MORPH_NULL", Assert.Single(failure.Errors).Code);
        Assert.False(Morph.TryMap<RequiredView>(new { Title = "present" }, out _));
        Assert.Equal(new Point(3, 4), Morph.Map<Point>(new { X = 3, Y = 4 }));
    }

    [Fact]
    public void FlatBindingUsesAnUniquePathAndPrefersADirectMember()
    {
        var source = new { Address = new { City = "Kyiv" }, Other = "Example" };
        Assert.Equal("Kyiv", Morph.Map<FlatView>(source).AddressCity);
        Assert.Equal("Lviv", Morph.Map<FlatView>(new { Address = source.Address, AddressCity = "Lviv" }).AddressCity);
        Assert.Equal("", Morph.Map<MutableFlat>(source, new MorphOptions { Flatten = false }).AddressCity);
        var ambiguous = Morph.TryMap<FlatView>(new { Address = new { City = "A" }, address = new { City = "B" } });
        Assert.False(ambiguous.IsSuccess);
    }

    [Fact]
    public void SeparatorsCaseAndAmbiguityRespectTheSelectedConvention()
    {
        var input = new Dictionary<string, object?> { ["address_city"] = "Lviv" };
        Assert.Equal("Lviv", Morph.Map<FlatView>(input, new MorphOptions { Naming = MorphNaming.Separated }).AddressCity);
        Assert.Equal("", Morph.Map<MutableFlat>(new { addressCity = "Case" }, new MorphOptions { Naming = MorphNaming.Exact }).AddressCity);
        var duplicate = new Dictionary<string, object?> { ["address_city"] = "A", ["address-city"] = "B" };
        Assert.Equal("MORPH_AMBIGUOUS_MEMBER", Assert.Single(Morph.TryMap<MutableFlat>(duplicate,
            new MorphOptions { Naming = MorphNaming.Separated }).Errors).Code);
    }

    [Fact]
    public void DictionaryDynamicAndJsonInputsUseTrustedDestinationTypes()
    {
        IDictionary<string, object?> expando = new ExpandoObject();
        expando["id"] = "9";
        expando["name"] = "Example";
        expando["address"] = new Dictionary<string, object?> { ["City"] = "Kyiv" };
        var expected = new CustomerView(9, "Example", new HomeView("Kyiv"));
        Assert.Equal(expected, Morph.Map<CustomerView>(expando));
        Assert.Equal(expected, Morph.MapJson<CustomerView>("""{"id":9,"name":"Example","address":{"city":"Kyiv"}}"""));
        using var parsed = JsonDocument.Parse("""{"id":9,"name":"Example","address":{"city":"Kyiv"}}""");
        Assert.Equal(expected, Morph.Map<CustomerView>(parsed.RootElement));
        var exported = new Customer { Id = 9, Name = "Example", Address = new Home { City = "Kyiv" } }.ToMorphDictionary();
        Assert.Equal(9, exported["Id"]);
        Assert.Equal("Kyiv", Assert.IsType<Home>(exported["Address"]).City);
        Assert.Throws<MorphException>(() => Morph.MapJson<CustomerView>("""{"id":1,"id":2}"""));
        Assert.Throws<MorphException>(() => Morph.MapJson<CustomerView>("{"));
    }

    [Fact]
    public void DottedPathsCreateNestedModelsAndRejectOverlappingSources()
    {
        var fields = new Dictionary<string, object?> { ["name"] = "Example", ["id"] = "9", ["address.city"] = "Kyiv" };
        Assert.Equal(new CustomerView(9, "Example", new HomeView("Kyiv")), Morph.Unflatten<CustomerView>(fields));
        fields.Add("address", "conflicting");
        Assert.Equal("MORPH_DUPLICATE", Assert.Throws<MorphException>(() => Morph.Unflatten<CustomerView>(fields)).Diagnostic.Code);
    }

    [Theory]
    [InlineData("2147483647", 2147483647)]
    [InlineData("-2147483648", -2147483648)]
    [InlineData("0", 0)]
    public void NumericStringsUseCheckedConversion(string source, int target) => Assert.Equal(target, Morph.Map<int>(source));

    [Fact]
    public void CheckedConversionsRejectOverflowAndPrecisionLoss()
    {
        Assert.Equal((byte)255, Morph.Map<byte>(255));
        Assert.Equal(BigInteger.CreateChecked(Int128.MaxValue), Morph.Map<BigInteger>(Int128.MaxValue));
        Assert.Equal(9007199254740992d, Morph.Map<double>(9007199254740992L));
        Assert.Equal(15m, Morph.Map<decimal>(15));
        Assert.False(Morph.TryMap<int>("2147483648").IsSuccess);
        Assert.False(Morph.TryMap<byte>(256).IsSuccess);
        Assert.False(Morph.TryMap<uint>(-1).IsSuccess);
        Assert.False(Morph.TryMap<int>(3.75).IsSuccess);
        Assert.False(Morph.TryMap<double>(9007199254740993L).IsSuccess);
        Assert.False(Morph.TryMap<float>(double.MaxValue).IsSuccess);
        Assert.False(Morph.TryMap<int>(double.NaN).IsSuccess);
        Assert.False(Morph.TryMap<double>(BigInteger.One << 2048).IsSuccess);
        Assert.Equal(3, Morph.Map<int>(3.75, new MorphOptions { ConversionPolicy = MorphConversionPolicy.Permissive }));
        Assert.False(Morph.TryMap<byte>(256, new MorphOptions { ConversionPolicy = MorphConversionPolicy.Permissive }).IsSuccess);
        Assert.False(Morph.TryMap<long>(3, new MorphOptions { ConversionPolicy = MorphConversionPolicy.Strict }).IsSuccess);
    }

    [Fact]
    public void ScalarConversionsUseCultureAndRejectUnknownEnumValues()
    {
        var fr = new MorphOptions { Culture = CultureInfo.GetCultureInfo("fr-FR") };
        Assert.Equal(12.5m, Morph.Map<decimal>("12,5", fr));
        Assert.Equal("12,5", Morph.Map<string>(12.5m, fr));
        Assert.Equal(Mode.Published, Morph.Map<Mode>("published"));
        Assert.Equal(Mode.Published, Morph.Map<Mode>(1));
        Assert.Equal(1, Morph.Map<int>(Mode.Published));
        Assert.False(Morph.TryMap<Mode>("outside").IsSuccess);
        Assert.False(Morph.TryMap<Mode>(7).IsSuccess);
        Assert.Equal(new DateOnly(2026, 4, 5), Morph.Map<DateOnly>("2026-04-05"));
        Assert.Equal(new DateOnly(2026, 4, 5), Morph.Map<DateOnly>(new DateTime(2026, 4, 5)));
        Assert.False(Morph.TryMap<DateOnly>(new DateTime(2026, 4, 5, 12, 5, 0)).IsSuccess);
        Assert.Equal(new TimeOnly(10, 45), Morph.Map<TimeOnly>("10:45"));
        Assert.Equal(TimeSpan.FromHours(3), Morph.Map<TimeSpan>("03:00:00"));
        Assert.Equal(new Rune(0x1F338), Morph.Map<Rune>("🌸"));
        Assert.Equal(new Version(1, 2, 3), Morph.Map<Version>("1.2.3"));
        Assert.True(Morph.Map<bool>("true"));
    }

    [Fact]
    public void CustomConversionsAndProfileConditionsApplyOnlyToConfiguredMembers()
    {
        var config = Morph.Configure<Customer, LabeledView>(new MorphOptions { Converters = [new IntToTicket()] })
            .Map(x => x.Caption, x => x.Name.ToUpperInvariant()).When(x => x.Id > 0)
            .Map(x => x.Ticket, x => x.Id)
            .Constant(x => x.Mode, Mode.Published)
            .Ignore(x => x.Excluded);
        var mapper = config.Build();
        var result = mapper.Map(new Customer { Id = 4, Name = "Example" });
        Assert.Equal("EXAMPLE", result.Caption);
        Assert.Equal(new Ticket("T-4"), result.Ticket);
        Assert.Equal(Mode.Published, result.Mode);
        Assert.Equal("initial", mapper.Map(new Customer()).Caption);
        Assert.Contains(mapper.GetPlan().Bindings, item => item.Strategy == "Conditional");
        mapper.ValidateConfiguration().ThrowIfInvalid();
        config.Constant(x => x.Mode, Mode.Draft);
        Assert.Equal(Mode.Published, mapper.Map(new Customer()).Mode);
    }

    [Fact]
    public void PublicConstructorSelectionIsDeterministicAndOverrideable()
    {
        Assert.Equal("Int", Morph.Map<Choice>(new { Value = 9 }).Selected);
        Assert.Equal("String", Morph.Map<Choice>(new { Value = "9" }).Selected);
        Assert.False(Morph.TryMap<Choice>(new { Value = (short)9 }).IsSuccess);
        var ambiguous = Morph.TryMap<AmbiguousCtor>(new { Value = (byte)9 });
        Assert.Equal("MORPH_AMBIGUOUS_CONSTRUCTOR", Assert.Single(ambiguous.Errors).Code);
        var factory = Morph.Configure<Customer, Choice>().ConstructUsing(x => new Choice(x.Name)).Build();
        Assert.Equal("String", factory.Map(new Customer { Name = "Example" }).Selected);
    }

    [Fact]
    public async Task CompiledAndReflectionPlansCanBeReusedConcurrently()
    {
        var compiled = Morph.CreateMapper(new MorphOptions { Engine = MorphEngine.Compiled });
        var reflected = Morph.CreateMapper(new MorphOptions { Engine = MorphEngine.Reflection });
        var calls = Enumerable.Range(1, 64).Select(index => Task.Run(() =>
        {
            var source = new Customer { Id = index, Name = "Example", Address = new Home { City = "Kyiv" } };
            return compiled.Map<CustomerView>(source) == reflected.Map<CustomerView>(source);
        }));
        Assert.All(await Task.WhenAll(calls), equal => Assert.True(equal));
    }

    [Fact]
    public void CollectionInterfacesAndImmutableCollectionsAreMaterialized()
    {
        var input = new[] { "1", "2", "3" };
        Assert.Equal([1, 2, 3], Morph.Map<int[]>(input));
        Assert.Equal([1, 2, 3], Morph.Map<IReadOnlyList<int>>(input));
        Assert.Equal<int>([1, 2, 3], Morph.Map<ImmutableArray<int>>(input));
        Assert.Equal([1, 2, 3], Morph.Map<ImmutableList<int>>(input));
        Assert.Equal([1, 2, 3], Morph.Map<Queue<int>>(input));
        Assert.Equal([1, 2, 3], Morph.Map<Stack<int>>(input));
        Assert.Equal([1, 2, 3], Morph.Map<LinkedList<int>>(input));
        Assert.Equal(2, Morph.Map<ISet<int>>(new[] { "1", "2", "2" }).Count);
        var keys = new Dictionary<string, string> { ["1"] = "2" };
        Assert.Equal(2, Morph.Map<IImmutableDictionary<int, int>>(keys)[1]);
        Assert.Equal(2, Morph.Map<IReadOnlyDictionary<int, int>>(keys)[1]);
        Assert.False(Morph.TryMap<Dictionary<int, int>>(new Dictionary<string, int> { ["01"] = 1, ["1"] = 2 }).IsSuccess);
        Assert.Empty(Morph.Map<List<int>>(default(ImmutableArray<int>)));
    }

    [Fact]
    public void ValidationAndDiagnosticsDoNotExecuteGettersOrKeepInputValues()
    {
        var plan = Morph.GetPlan<ThrowingSource, TextView>();
        Assert.True(plan.IsValid);
        Assert.Contains(plan.Bindings, item => item.Destination == "Name");
        Assert.Contains("Mapping plan", plan.ToText(), StringComparison.Ordinal);
        Assert.Contains("Source", plan.ToJson(), StringComparison.Ordinal);
        Assert.Contains("<!doctype html>", plan.ToHtml(), StringComparison.Ordinal);
        var error = Morph.TryMap<TextView>(new ThrowingSource());
        Assert.Equal("MORPH_GETTER", Assert.Single(error.Errors).Code);
        Assert.DoesNotContain("hidden-data", error.ToJson(), StringComparison.Ordinal);

        var invalid = Morph.GetPlan<Blank, CustomerView>();
        Assert.False(invalid.IsValid);
        Assert.Throws<MorphException>(invalid.ThrowIfInvalid);
    }

    public sealed class Customer
    {
        public int Id;
        public string Name { get; set; } = "";
        public Home Address { get; set; } = new();
        public List<string> Tags { get; set; } = [];
    }

    public sealed class Home { public string City { get; set; } = ""; }
    public sealed record HomeView(string City);
    public sealed record CustomerView(int Id, string Name, HomeView Address);
    public sealed record FlatView(string AddressCity);
    public sealed class MutableFlat { public string AddressCity { get; set; } = ""; }
    public sealed record TextView(string Name);
    public readonly record struct Point(int X, int Y);
    public sealed class Blank;
    public sealed class RequiredView
    {
        public required string Title { get; init; }
        public required int Year;
    }

    public sealed class Choice
    {
        public Choice(int value) => Selected = "Int";
        public Choice(string value) => Selected = "String";
        public string Selected { get; }
    }
    public sealed class AmbiguousCtor
    {
        public AmbiguousCtor(int value) { }
        public AmbiguousCtor(long value) { }
    }

    public enum Mode { Draft, Published }

    public sealed record Ticket(string Code);

    public sealed class LabeledView
    {
        public string Caption { get; set; } = "initial";
        public Ticket? Ticket { get; set; }
        public Mode Mode { get; set; }
        public string Excluded { get; set; } = "";
    }

    public sealed class ThrowingSource
    {
        public string Name => throw new InvalidOperationException("hidden-data");
    }

    private sealed class IntToTicket : IMorphConverter
    {
        public bool CanConvert(Type sourceType, Type destinationType) => sourceType == typeof(int) && destinationType == typeof(Ticket);
        public object Convert(object source, Type destinationType, CultureInfo culture) =>
            new Ticket("T-" + ((int)source).ToString(CultureInfo.InvariantCulture));
    }
}
