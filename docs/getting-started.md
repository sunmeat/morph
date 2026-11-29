# Getting started

[Українська](uk/getting-started.md) · [README](../README.md)

Install Morph from the [local feed](publishing.md). Import `Sunmeat.Morph` and call `Morph.Map<Destination>(source)` to match public members. The [README](../README.md) demonstrates immutable DTOs, clones, restricted updates, and plan inspection.

Run `dotnet run --project samples/Morph.Playground` for the console examples. Choose a sample or supply your own JSON and numeric input. Run `dotnet run --project samples/Morph.Playground -- --examples reports --uk` to write example results using synthetic data.

The `samples/Morph.Web` project demonstrates ASP.NET Core DTO mapping and rejects patch members outside the explicit allowlist. Run `dotnet run --project samples/Morph.Web -- --urls http://localhost:5094` and inspect `GET /profile` or `PATCH /profile/preview`. The patch preview uses a new sample object for every request.

[API rules](object-mapping.md) · [Protected updates](partial-updates.md) · [Reports](html-reports.md)
