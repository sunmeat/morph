![Sunmeat.Morph logo](https://raw.githubusercontent.com/sunmeat/morph/main/docs/morph.png)

# Sunmeat.Morph

**Change the shape. Keep the essence.**

**Transform anything. Configure only what matters.**

Morph maps public .NET models, converts types, clones supported graphs and applies protected updates.

[![NuGet](https://img.shields.io/nuget/v/Sunmeat.Morph?label=NuGet)](https://www.nuget.org/packages/Sunmeat.Morph)
[![CI](https://github.com/sunmeat/morph/actions/workflows/ci.yml/badge.svg)](https://github.com/sunmeat/morph/actions/workflows/ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/sunmeat/morph/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Support development](https://img.shields.io/badge/Support_development-EA4AAA?logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[Українська](https://github.com/sunmeat/morph/blob/main/README.uk.md)

## Install

Current release: **1.0.0**. Install from NuGet or build and install locally. [Packaging and publication](https://github.com/sunmeat/morph/blob/main/docs/publishing.md)

Install this version using the .NET CLI:

```shell
dotnet add package Sunmeat.Morph --version 1.0.0
```

Morph targets .NET 8, 9, 10 and 11. The CI matrix shows the verified runtime and OS combinations. [Compatibility](https://github.com/sunmeat/morph/blob/main/docs/compatibility.md)

## Quick start

### Map an immutable DTO

```csharp
using Sunmeat.Morph;

var source = new { Id = 12, Name = "Example", Address = new { City = "Kyiv" } };
var dto = Morph.Map<MemberView>(source);
Console.WriteLine(dto.AddressCity);

record MemberView(int Id, string Name, string AddressCity);
```

### Clone a public graph

```csharp
using Sunmeat.Morph;

var original = new Project { Tags = ["draft"] };
var copy = Morph.DeepClone(original);
copy.Tags.Add("reviewed");
Console.WriteLine(original.Tags.Count);

sealed class Project
{
    public List<string> Tags { get; set; } = [];
}
```

### Allow only selected updates

```csharp
using Sunmeat.Morph;

var member = new Member { Name = "Before" };
Morph.Update(member, new { Name = "After", IsAdmin = true },
    options => options.Allow(x => x.Name));

Console.WriteLine(member.Name);

sealed class Member
{
    public string Name { get; set; } = "";
    public bool IsAdmin { get; set; }
}
```

### Inspect a plan

```csharp
using Sunmeat.Morph;

var plan = Morph.GetPlan<Source, Destination>();
plan.ThrowIfInvalid();
Console.WriteLine(plan.ToText());

record Source(int Id, string Name);
record Destination(long Id, string Name);
```

## Supported operations

| Operation | What it covers |
| --- | --- |
| Object mapping | Public fields, properties, nested objects, constructors, records, init-only and required members |
| Collections and data | Arrays, lists, dictionaries, common immutable containers, JSON, dotted paths, streams of items |
| Conversion and configuration | Checked numerics, culture, converters, naming and conditional member rules |
| Object updates | Deep and shallow cloning, copy, merge by key, and allowlisted updates with explicit nulls |
| Diagnostics | Structural plans, validation results, and text, JSON, Markdown and HTML views |

## Documentation and examples

[Getting started](https://github.com/sunmeat/morph/blob/main/docs/getting-started.md) · [Constructors](https://github.com/sunmeat/morph/blob/main/docs/constructors.md) · [Cloning](https://github.com/sunmeat/morph/blob/main/docs/deep-cloning.md) · [Protected updates](https://github.com/sunmeat/morph/blob/main/docs/partial-updates.md) · [Security](https://github.com/sunmeat/morph/blob/main/docs/security.md) · [Benchmarks](https://github.com/sunmeat/morph/blob/main/docs/benchmarks.md)

## Sunmeat ecosystem

Independent .NET libraries with a shared philosophy: simple APIs, modularity and open source.

| Library | Purpose | NuGet / Status |
| --- | --- | --- |
| [Sunmeat.Prism](https://github.com/sunmeat/prism) | Serialization and format conversion | [NuGet](https://www.nuget.org/packages/Sunmeat.Prism) |
| [Sunmeat.Pulse](https://github.com/sunmeat/pulse) | Structured logging | [NuGet](https://www.nuget.org/packages/Sunmeat.Pulse) |
| [Sunmeat.Nexus](https://github.com/sunmeat/nexus) | HTTP requests and API communication | [NuGet](https://www.nuget.org/packages/Sunmeat.Nexus) |
| [Sunmeat.Lens](https://github.com/sunmeat/lens) | Code analysis and architecture visualization | [NuGet](https://www.nuget.org/packages/Sunmeat.Lens) · [Roslyn](https://www.nuget.org/packages/Sunmeat.Lens.Roslyn) · [Raster](https://www.nuget.org/packages/Sunmeat.Lens.Raster) |
| [Sunmeat.Guard](https://github.com/sunmeat/guard) | Validation and argument checks | [NuGet](https://www.nuget.org/packages/Sunmeat.Guard) |
| [Sunmeat.Diff](https://github.com/sunmeat/diff) | Data comparison and patches | [NuGet](https://www.nuget.org/packages/Sunmeat.Diff) |
| [Sunmeat.Morph](https://github.com/sunmeat/morph) **(this project)** | Object mapping and transformation | [NuGet](https://www.nuget.org/packages/Sunmeat.Morph) |
| [Sunmeat.Forge](https://github.com/sunmeat/forge) | Synthetic data and test fixtures | [NuGet](https://www.nuget.org/packages/Sunmeat.Forge) |
| [Sunmeat.Signal](https://github.com/sunmeat/signal) | Multichannel notifications | [NuGet](https://www.nuget.org/packages/Sunmeat.Signal) · [Extensions.DependencyInjection](https://www.nuget.org/packages/Sunmeat.Signal.Extensions.DependencyInjection) |
| [Sunmeat.Vault](https://github.com/sunmeat/vault) | Cryptography and secret storage | [NuGet](https://www.nuget.org/packages/Sunmeat.Vault) |
| [Sunmeat.Portal](https://github.com/sunmeat/portal) | File systems, storage and backups | [NuGet](https://www.nuget.org/packages/Sunmeat.Portal/) |
| [Sunmeat.Scribe](https://github.com/sunmeat/scribe) | Document generation and processing | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Scribe/1.0.0) |
| [Sunmeat.Flux](https://github.com/sunmeat/flux) | In-process Mediator, CQRS and Event Bus | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Flux/) |
| [Sunmeat.Synapse](https://github.com/sunmeat/synapse) | Unified API for cloud and local AI models, routing and cost control | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Synapse/) |

[All published packages](https://www.nuget.org/profiles/sunmeat) · [Ecosystem website](https://sunmeat.dev/dotnet)


---

## ❤️ Support the project

Sunmeat.Morph is free, open-source software created and
maintained by an independent developer.

If Morph saves you time, reduces repetitive mapping code,
or becomes a valuable part of your projects, consider
supporting its continued development.

Building and maintaining free developer tools takes
time, effort, and resources.

Your support helps fund:

- New mapping and transformation capabilities.
- Performance improvements and optimizations.
- Source generators and Native AOT compatibility.
- Documentation, examples, and automated tests.
- Long-term maintenance and platform compatibility.
- Development tools, infrastructure, and AI-assisted
  development subscriptions.
- New open-source .NET libraries for the community.

Every contribution, regardless of its size, makes a difference.

Even a small donation can help turn the next idea
into another free tool for developers.

[![Support development](https://img.shields.io/badge/Support_development-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)
[![Patreon](https://img.shields.io/badge/Patreon-000000?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/sunmeat)
[![Monobank](https://img.shields.io/badge/Monobank-181717?style=for-the-badge&logoColor=white)](https://send.monobank.ua/2YRyvEGWAn)
[![Star on GitHub](https://img.shields.io/badge/Star_on_GitHub-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/sunmeat/morph)
[![Developer website](https://img.shields.io/badge/sunmeat.dev-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://sunmeat.dev/)


Financial support is entirely optional.
All library features remain free and open source.

You can also support the project by starring the repository,
reporting issues, contributing code, or sharing Morph with
other developers.


---

**Built with curiosity. Shared with the community.**

Copyright © 2026 Oleksandr Zahoruiko · [sunmeat.dev](https://sunmeat.dev/)
