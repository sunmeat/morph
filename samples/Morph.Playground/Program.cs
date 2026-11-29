using System.Globalization;
using System.Text.Json;
using Sunmeat.Morph;
using Sunmeat.Morph.Extensions;

var settings = new MorphOptions { Culture = CultureInfo.GetCultureInfo(args.Contains("--uk") ? "uk-UA" : "en-US") };
var mapper = Morph.CreateMapper(settings);
if (args is ["--examples", var folder, ..])
{
    Directory.CreateDirectory(folder);
    mapper.GetPlan<Member, MemberView>().SaveHtml(Path.Combine(folder, "mapping-plan.html"));
    await File.WriteAllTextAsync(Path.Combine(folder, "objects.json"), JsonSerializer.Serialize(mapper.Map<MemberView>(Fixture())));
    await File.WriteAllTextAsync(Path.Combine(folder, "collection.json"), JsonSerializer.Serialize(Morph.MapMany<MemberView>(new[] { Fixture(), Fixture() })));
    await File.WriteAllTextAsync(Path.Combine(folder, "clone.txt"), CloneReport());
    return;
}

Console.WriteLine("Sunmeat.Morph Playground");
Console.WriteLine("Change the shape. Keep the essence.");
while (true)
{
    Console.WriteLine("""
        1. Map an object to an immutable DTO
        2. Map a JSON object to a DTO
        3. Convert a numeric string
        4. Compare deep and shallow clones
        5. Map a JSON array
        6. Preview an allowlisted partial update
        7. Inspect the mapping plan
        8. Save a mapping-plan HTML report
        9. Export public members to a dictionary
        0. Exit
        """);

    var action = Read("Select");
    if (action is null or "0")
        break;
    try
    {
        switch (action)
        {
            case "1": Print(mapper.Map<MemberView>(Fixture())); break;
            case "2": Print(mapper.MapJson<MemberView>(Require("JSON object"))); break;
            case "3": Print(mapper.Map<decimal>(Require("Numeric text"))); break;
            case "4": Console.WriteLine(CloneReport()); break;
            case "5": Print(mapper.MapJson<List<MemberView>>(Require("JSON array"))); break;
            case "6":
                var member = Fixture();
                Morph.UpdateJson(member, Require("JSON patch"), fields => fields.Allow(x => x.Name));
                Print(mapper.Map<MemberView>(member));
                break;
            case "7": Console.WriteLine(mapper.GetPlan<Member, MemberView>().ToText()); break;
            case "8": mapper.GetPlan<Member, MemberView>().SaveHtml(Require("Report path")); break;
            case "9": Print(Fixture().ToMorphDictionary()); break;
            default: Console.WriteLine("Choose an option from the menu."); break;
        }
    }
    catch (MorphException error)
    {
        Console.WriteLine($"[{error.Diagnostic.Code}] {error.Diagnostic.Message}");
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
        Console.WriteLine("The report could not be saved.");
    }
}

static string CloneReport()
{
    var source = Fixture();
    var shallow = Morph.ShallowClone(source);
    var deep = Morph.DeepClone(source);
    deep.Home.City = "Lviv";
    return $"Source city    {source.Home.City}\nShallow city   {shallow.Home.City}\nDeep copy city {deep.Home.City}\n" +
        $"Shallow shares the address   {ReferenceEquals(source.Home, shallow.Home)}\nDeep shares the address      {ReferenceEquals(source.Home, deep.Home)}";
}

static Member Fixture() => new() { Id = 21, Name = "Example", Home = new Home { City = "Kyiv" }, Active = true };
static string? Read(string label)
{
    Console.Write(label + ": ");
    return Console.ReadLine();
}
static string Require(string label) => Read(label) ?? throw new IOException("No input is available.");
static void Print<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));

internal sealed class Member
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Home Home { get; set; } = new();
    public bool Active { get; set; }
}
internal sealed class Home { public string City { get; set; } = ""; }
internal sealed record MemberView(int Id, string Name, string HomeCity);
