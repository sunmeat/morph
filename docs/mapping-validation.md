# Mapping validation

[Українська](uk/mapping-validation.md) · [README](../README.md)

`Morph.Validate<TSource, TDestination>()` returns a structural plan with diagnostic codes and destination paths. It checks known constructor choices, required members, ambiguous names and detectable incompatible bindings. Dynamic dictionary input can defer checks to the actual keys. `TryMap` represents failures from Morph while application callbacks retain their exception behavior. Validation never reads the input to decide whether a particular number or date will convert.
