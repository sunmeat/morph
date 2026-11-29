# Collections

[Українська](uk/collections.md) · [README](../README.md)

Sequence inputs can map to one-dimensional arrays, List, HashSet, Queue, Stack, LinkedList, ImmutableArray, ImmutableList and ImmutableHashSet. Common sequence interfaces materialize suitable mutable containers, and immutable interfaces get their corresponding immutable types. Stack output preserves source enumeration order. Hash sets follow set semantics. A default ImmutableArray input is read as empty. Each enumeration is bounded by `MaxCollectionSize` and the session node budget.
