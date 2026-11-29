# Keyed collection merging

[Українська](uk/collection-merging.md) · [README](../README.md)

`MergeCollections` indexes both inputs by unique keys, then preserves existing order and appends new keys in incoming order. Composite tuple keys and caller-provided equality comparers are supported. Missing keys are kept unless `RemoveMissing` is enabled. Matched items normally use the incoming model. Supply a trusted merge delegate to combine two items. The result is cloned in one graph pass.
