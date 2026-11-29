# Dictionaries

[Українська](uk/dictionaries.md) · [README](../README.md)

Morph maps generic dictionaries, `IReadOnlyDictionary` inputs and JSON objects. Destination types include Dictionary, ImmutableDictionary and their common interfaces. Keys and values use the conversion policy, and duplicate keys after conversion fail. Mapping into an object consumes string keys. Object-to-dictionary mapping uses public members and applies `MorphIgnore` before reading them.
