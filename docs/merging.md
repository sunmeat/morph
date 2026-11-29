# Object merging

[Українська](uk/merging.md) · [README](../README.md)

`Merge(first, incoming)` deep-clones the supported public graph of the first model and applies matching writable incoming members. Default precedence uses supplied incoming values including zero and false. `IgnoreNullValues` keeps old values for explicit null. `PreferExistingNonNull` preserves any readable existing non-null value. Nested values and sequences are replaced as a unit. `MergeInto` makes the mutation explicit.
