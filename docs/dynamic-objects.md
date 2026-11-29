# Dynamic and JSON input

[Українська](uk/dynamic-objects.md) · [README](../README.md)

`Morph.Map<T>(expando)` reads ExpandoObject and other string-keyed dictionaries. `Morph.MapJson<T>(text)` parses one bounded JSON document. You can also pass a JsonElement. Input tokens and fields are mapped through the same policies as CLR values. Independent JsonElement outputs are cloned. The application selects the target type. Input properties never load arbitrary CLR types.
