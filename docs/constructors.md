# Constructor selection

[Українська](uk/constructors.md) · [README](../README.md)

A trusted configured factory takes priority. Otherwise Morph ranks compatible public constructors by count of bound parameters, then exact types, then fewer parameters. An unresolved tie produces a diagnostic. Optional parameters can use declared defaults. Compatible constructor bindings take precedence over a corresponding member assignment. Morph uses runtime nullability metadata where present and does not allocate uninitialized instances.
