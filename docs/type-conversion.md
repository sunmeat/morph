# Type conversion

[Українська](uk/type-conversion.md) · [README](../README.md)

Strict accepts compatible types and configured converters. Safe supports checked conversions among built-in integral, decimal and floating-point types including Half, Int128, UInt128 and BigInteger. It round-trips numeric results and rejects loss of the original representation. Permissive can round or truncate within the destination range. A conversion that would overflow or produce a non-finite result fails. An already compatible scalar retains its value.

String parsing uses the selected culture, invariant by default. It covers numeric values, booleans, characters, Rune, Guid, Uri, Version, standard date/time types and declared enum values. Enum conversion requires a declared target value. The default DateTime-to-DateOnly conversion requires midnight. String parsing interprets text in the target representation, including ordinary floating-point rounding.
