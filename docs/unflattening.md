# Unflattening

[Українська](uk/unflattening.md) · [README](../README.md)

`Morph.Unflatten<T>()` transforms explicit dotted keys such as `Address.City` into nested dictionaries and maps them to T. Duplicate paths, empty segments and branch-versus-leaf conflicts fail. Flat concatenated names require a typed profile or dotted paths.
