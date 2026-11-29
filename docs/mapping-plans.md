# Mapping plans

[Українська](uk/mapping-plans.md) · [README](../README.md)

`GetPlan<TSource, TDestination>()` can be called before a mapping instance exists. It lists matched, unmapped and ignored destination members, binding strategies, constructor selection, and diagnostics. `ToText()`, `ToJson()`, and `ToMarkdown()` describe the plan. A plan's headings follow the report culture. Programmatic bindings and error codes stay stable.
