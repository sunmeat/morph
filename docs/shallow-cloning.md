# Shallow cloning

[Українська](uk/shallow-cloning.md) · [README](../README.md)

`ShallowClone` creates an outer shell from the public contract and shares compatible nested references. It honors ignored members on the outer object. Mutating a shared child is visible to both inputs, including children whose internal data was never inspected during cloning. Use deep cloning when the result needs independent mutable descendants.
