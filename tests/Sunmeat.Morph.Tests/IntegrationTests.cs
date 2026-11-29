using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Sunmeat.Morph.Tests;

public sealed class IntegrationTests
{
    [Fact]
    public async Task MinimalApiReturnsADtoAndRejectsUnlistedEntityUpdates()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var web = builder.Build();
        web.MapPatch("/profile", (JsonElement patch) =>
        {
            var profile = new Member { Name = "Example", Label = "Before" };
            try
            {
                Morph.Update(profile, patch, fields =>
                {
                    fields.Allow(x => x.Name).Allow(x => x.Label);
                    fields.RejectUnlisted = true;
                });
                return Results.Ok(Morph.Map<View>(profile));
            }
            catch (MorphException error)
            {
                return Results.BadRequest(error.Diagnostic);
            }
        });

        await web.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(web.Urls.Single()) };
        using var changed = await client.PatchAsJsonAsync("/profile", new { Name = "After", Label = (string?)null });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(new View("After", null), await changed.Content.ReadFromJsonAsync<View>());
        using var denied = await client.PatchAsJsonAsync("/profile", new { IsAdmin = true, Name = "not-applied" });
        Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
        var diagnostic = await denied.Content.ReadAsStringAsync();
        Assert.Contains("MORPH_ALLOWLIST", diagnostic, StringComparison.Ordinal);
        Assert.DoesNotContain("not-applied", diagnostic, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MappingPlanCanBeWrittenAsIndependentJsonAndOfflineHtml()
    {
        var temp = Directory.CreateTempSubdirectory("morph-report-");
        try
        {
            var plan = Morph.GetPlan<Member, View>();
            plan.SaveHtml(Path.Combine(temp.FullName, "map.html"));
            plan.SaveJson(Path.Combine(temp.FullName, "map.json"));
            var html = await File.ReadAllTextAsync(Path.Combine(temp.FullName, "map.html"));
            Assert.Contains("<!doctype html>", html, StringComparison.Ordinal);
            Assert.Contains("Mapping plan", html, StringComparison.Ordinal);
            using var json = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(temp.FullName, "map.json")));
            Assert.True(json.RootElement.GetProperty("IsValid").GetBoolean());
            Assert.NotEmpty(json.RootElement.GetProperty("Bindings").EnumerateArray());
        }
        finally { temp.Delete(recursive: true); }
    }

    public sealed class Member
    {
        public string Name { get; set; } = "";
        public string? Label { get; set; }
        public bool IsAdmin { get; set; }
    }

    public sealed record View(string Name, string? Label);
}
