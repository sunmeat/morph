# Naming conventions

[Українська](uk/naming-conventions.md) · [README](../README.md)

`Exact` compares member names ordinally. `IgnoreCase` is the default. `Separated` additionally strips underscores, spaces, and hyphens so `first_name` maps to `FirstName`. The planner prefers a unique direct binding, then an unambiguous flattened path. Ambiguous bindings fail explicitly. JSON dictionary keys pass through the same destination lookup rules.
