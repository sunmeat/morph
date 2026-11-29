using System.Text.Json;
using Sunmeat.Morph;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 64 * 1024);
var app = builder.Build();
app.MapGet("/profile", () => Morph.Map<ProfileView>(Sample()));
app.MapPatch("/profile/preview", (JsonElement request) =>
{
    var profile = Sample();
    try
    {
        Morph.Update(profile, request, fields =>
        {
            fields.Allow(x => x.Name).Allow(x => x.Nickname);
            fields.RejectUnlisted = true;
        });
        return Results.Ok(Morph.Map<ProfileView>(profile));
    }
    catch (MorphException error)
    {
        return Results.BadRequest(new { error.Diagnostic.Code, error.Diagnostic.Path, error.Diagnostic.Message });
    }
});
app.Run();

static Profile Sample() => new() { Id = 21, Name = "Example", Nickname = "Demo", Location = new Location("Kyiv") };

file sealed class Profile
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string? Nickname { get; set; }
    public bool IsAdmin { get; set; }
    public Location Location { get; init; } = new("");
}
file sealed record Location(string City);
file sealed record ProfileView(int Id, string Name, string? Nickname, string LocationCity);
