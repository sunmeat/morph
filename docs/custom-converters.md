# Custom converters

[Українська](uk/custom-converters.md) · [README](../README.md)

Register an `IMorphConverter` in `MorphOptions.Converters`. Morph selects the first converter declaring the runtime source and requested destination pair. Converters receive the selected culture. A returned value must satisfy the destination type and nullability. Trusted converter exceptions propagate to the caller. Deep and shallow cloning use public contracts and built-in conversions.
