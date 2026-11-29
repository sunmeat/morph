# Offline mapping plan reports

[Українська](uk/html-reports.md) · [README](../README.md)

`MorphPlan.ToHtml()` and `SaveHtml(path)` render a self-contained HTML document. The renderer escapes plan text and uses no network assets. `SaveJson(path)` preserves a structured plan for tooling. The plan describes metadata and does not include source field contents.

## Playground captures

The screenshots use the sample application's actual output. Run `dotnet run --project samples/Morph.Playground -- --examples reports` to generate the files, or choose option 7 in the interactive menu to print the plan.

![Object mapped to an immutable DTO](screenshots/object-mapping.png)

![Deep and shallow clones after editing the copied address](screenshots/deep-cloning.png)

![Mapping plan printed by the Playground](screenshots/mapping-plan.png)

![Self-contained mapping-plan HTML report](screenshots/html-report.png)

![Collection mapped to immutable DTOs](screenshots/collection-mapping.png)
