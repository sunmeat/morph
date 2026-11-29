# Streaming

[Українська](uk/streaming.md) · [README](../README.md)

`MapManyAsync<TSource, TDestination>` consumes an `IAsyncEnumerable`, observes cancellation, and yields converted items. No background thread is required for ordinary conversion. Each enumeration has per-run limits. Enabled reference preservation can retain graph entries across the sequence until the enumeration is disposed. Disable it for independent items when shared identity is unnecessary.
