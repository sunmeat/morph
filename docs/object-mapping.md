# Object mapping

[Українська](uk/object-mapping.md) · [README](../README.md)

Morph reads public instance fields and readable properties. It matches public writable destination members and constructor parameters. Static members, indexers and nonpublic members are outside the contract. `MorphIgnore` excludes a source or destination member from discovery and explicit member rules. The engine can read a public getter and execute the ordinary public constructor and setters.

Import `Sunmeat.Morph.Extensions` for `MapTo<T>()`, `DeepClone()` and `ToMorphDictionary()`. `Morph.CreateMapper()` caches structural metadata per mapper. A built typed profile targets the root pair. A normal map reads values and constructs a destination graph in one run.
