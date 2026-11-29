# Mapping options

[Українська](uk/mapping-options.md) · [README](../README.md)

Options are immutable and a mapper captures read-only culture settings at construction. Defaults use case-insensitive ordinal matching, checked conversions, nullability metadata, convention-based flattening and reference preservation. Use `RequireAllDestinationMembers` to require explicit bindings for all public construction destinations. Set `MaxDepth`, `MaxCollectionSize`, `MaxNodes` and `MaxInputSize` to fit the workload. `Engine` chooses reflection or runtime-compiled accessors. Use `NullHandling` to preserve, skip or reject nulls.
