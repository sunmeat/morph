# Pack, install and publish on NuGet

[Українська](uk/publishing.md) · [README](../README.md)

The packable project is `src/Sunmeat.Morph/Sunmeat.Morph.csproj`. It sets the package ID, description and XML documentation. MSBuild imports `Directory.Build.props` for the target frameworks and `Directory.Build.targets` for release metadata and package files. Edit the version, notes, author and URLs in `Directory.Build.targets`.

Run the release checks from the repository root.

```shell
dotnet restore
dotnet format --verify-no-changes --no-restore
dotnet build -c Release
dotnet test -c Release
dotnet pack -c Release -o artifacts
bash scripts/check-readme.sh
bash scripts/check-package.sh artifacts
```

On Windows run `./scripts/check-readme.ps1` and `./scripts/check-package.ps1 artifacts`. To produce just the core package, run the following.

```shell
dotnet pack src/Sunmeat.Morph/Sunmeat.Morph.csproj -c Release -o artifacts
```

The outputs are `artifacts/Sunmeat.Morph.1.0.0.nupkg` and `artifacts/Sunmeat.Morph.1.0.0.snupkg`. To install locally, run `dotnet add package Sunmeat.Morph --version 1.0.0 --source /absolute/path/to/morph/artifacts` in an independent project.

After approval, configure the NuGet.org trusted publishing policy for `sunmeat/morph`, `publish.yml`, and environment `nuget`. Allow creation of the package ID for the first release. Set `NUGET_USER` to the NuGet.org username. Dispatch **Publish NuGet** on `main` and enter `Sunmeat.Morph`. Check both archive assets and the rendered NuGet README after indexing. [Trusted publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)

The automated README checks validate Markdown, links and executable examples. The official NuGet.org rendering preview requires access to the NuGet.org upload portal. Inspect it there when preparing the approved release.
