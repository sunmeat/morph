# Reference preservation

[Українська](uk/reference-preservation.md) · [README](../README.md)

Morph tracks a source reference and effective destination type for each run. With `PreserveReferences`, shared graph nodes map to the same target for that pair. Mutable object, list, array and dictionary shells can close cycles. A constructor that needs an unresolved self-reference fails with `MORPH_CYCLE`. Select Throw to reject cycles or Skip to write null where permitted. Disabling reference preservation maps repeated acyclic nodes independently.
