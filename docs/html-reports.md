# Offline mapping plan reports

[Українська](uk/html-reports.md) · [README](../README.md)

`MorphPlan.ToHtml()` and `SaveHtml(path)` render a self-contained HTML document. The renderer escapes plan text and uses no network assets. `SaveJson(path)` preserves a structured plan for tooling. The plan describes metadata and does not include source field contents.
