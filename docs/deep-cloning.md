# Deep cloning

[Українська](uk/deep-cloning.md) · [README](../README.md)

`DeepClone` creates independent mutable objects for supported public contracts and reuses immutable scalars. It honors `MorphIgnore` and normal constructor requirements. Models that rely on hidden state can need an application-defined copy method. Delegate, thread, task, stream and handle objects are outside the supported runtime contracts. [Reference behavior](reference-preservation.md)
