# Fluent configuration

[Українська](uk/fluent-configuration.md) · [README](../README.md)

`Morph.Configure<TSource, TDestination>()` configures the root pair with `Map`, `Ignore`, `Constant`, `When` and `ConstructUsing`. Destination selectors must directly name public members. Source expressions can compute values and cannot directly access a member marked `MorphIgnore`. `Build` snapshots the rule set. Delegates and custom factories run as trusted application code.
