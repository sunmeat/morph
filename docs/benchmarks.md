# Benchmarks

[Українська](uk/benchmarks.md) · [README](../README.md)

GitHub Actions measured commit `86db3a4` on Ubuntu 26.04.1 LTS x64, Intel Xeon Platinum 8573C (4 logical cores), 15 GiB reported RAM, .NET runtime 10.0.15, SDK 11.0.100 and BenchmarkDotNet 0.15.8. The warm job used one launch, two warmups and three 120 ms target iterations. Setup prepares fixtures and primes equivalent operations outside the timed loop. The cold job used one launch and one measured call. [Run logs](https://github.com/sunmeat/morph/actions/runs/46300893999) · [Raw reports](https://github.com/sunmeat/morph/actions/runs/46300893999/artifacts/15326310710)

These short hosted-run measurements vary with runner load. Several Morph cases had short observed iterations and wide confidence intervals. Morph's general-purpose traversal used more time and memory than the specialized baselines in these fixtures. AutoMapper was excluded under the reviewed licensing terms. [Library comparison](architecture.md)

## Collection mapping

The manual and Morph methods materialize lists of immutable DTOs from the same records.

| Method | Items | Mean | Allocated |
| --- | ---: | ---: | ---: |
| Manual | 100 | 1.396 us | 4.01 KB |
| MorphCollection | 100 | 795.906 us | 168.31 KB |
| Manual | 10000 | 147.160 us | 390.73 KB |
| MorphCollection | 10000 | 46,511.766 us | 16446.74 KB |
| Manual | 100000 | 2,612.018 us | 3906.43 KB |
| MorphCollection | 100000 | 221,314.996 us | 162354.73 KB |

## Deep nesting

Each method maps a 32-node chain to an independent destination chain.

| Method | Mean | Allocated |
| --- | ---: | ---: |
| ManualTree | 325.7 ns | 1 KB |
| MorphTree | 155,448.5 ns | 55.67 KB |

## Field count

The direct baseline compiles explicit assignments during setup for two runtime-generated shapes with the same integer fields.

| Method | Fields | Mean | Allocated |
| --- | ---: | ---: | ---: |
| DirectAssignments | 10 | 14.91 ns | 56 B |
| MorphMap | 10 | 10,329.82 ns | 2200 B |
| DirectAssignments | 50 | 41.05 ns | 216 B |
| MorphMap | 50 | 12,127.12 ns | 4280 B |
| DirectAssignments | 100 | 75.44 ns | 416 B |
| MorphMap | 100 | 36,708.95 ns | 6880 B |

## Nested DTO

The fixture compares public values produced by each mapper.

| Method | Mean | Allocated |
| --- | ---: | ---: |
| Manual | 30.78 ns | 88 B |
| MorphCompiled | 3,070.00 ns | 2952 B |
| MorphReflection | 4,736.65 ns | 3080 B |
| Mapster | 41.24 ns | 88 B |
| Mapperly | 30.62 ns | 88 B |
| AgileMapper | 340.91 ns | 328 B |

## Plans, conversion and concurrency

The plan row creates a fresh mapper and a structural plan. The concurrency row includes scheduling and four mappings. The dictionary row converts a numeric string and creates a record.

| Method | Mean | Allocated |
| --- | ---: | ---: |
| ConstructPlan | 10.689 us | 6.43 KB |
| MapImmutable | 6.672 us | 1.86 KB |
| ConvertStringDictionary | 12.220 us | 4.17 KB |
| FourConcurrentMappings | 26.094 us | 9.69 KB |

## Deep cloning

Each method creates independent copies of both mutable objects in the fixture.

| Method | Mean | Allocated |
| --- | ---: | ---: |
| ManualDeepClone | 31.49 ns | 88 B |
| MorphClone | 7,177.22 ns | 3080 B |
| DeepCloner | 186.58 ns | 224 B |

## Fresh-process first mapping

The dry job records one first call, including JIT and lazy accessor compilation. Accessor compilation was measured as part of that call.

| Method | Mean | Allocated |
| --- | ---: | ---: |
| FirstCompiledMapping | 41.56 ms | 3.01 KB |

## Reproduce

Run the [Benchmarks workflow](https://github.com/sunmeat/morph/actions/workflows/benchmarks.yml) or execute both commands from the root.

```shell
dotnet run -c Release --project benchmarks/Sunmeat.Morph.Benchmarks -- --filter '*MappingBenchmarks*' '*CloneBenchmarks*' '*CollectionBenchmarks*' '*PlanAndConversionBenchmarks*' --job short --warmupCount 2 --iterationCount 3 --iterationTime 120 --launchCount 1
dotnet run -c Release --project benchmarks/Sunmeat.Morph.Benchmarks -- --filter '*ColdStart*' --job dry --artifacts ColdStart.Artifacts
```
