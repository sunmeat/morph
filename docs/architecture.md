# Architecture

[Українська](uk/architecture.md) · [README](../README.md)

Weak type caches retain public contracts and a reused mapper retains immutable layouts. Reflection and compiled accessors run the same plan. Collection and conversion policies use .NET primitives. Per-run state tracks references and budgets. The core has no third-party runtime dependencies. [Further work](roadmap.md)

## Library comparison and licenses

| Library | Approach reviewed | License for the reviewed version |
| --- | --- | --- |
| AutoMapper 17.0.0 | Configured mapping profiles, runtime execution plans and query projection | [RPL-1.5 or a separate License Agreement](https://github.com/LuckyPennySoftware/AutoMapper/blob/main/LICENSE.md) |
| Mapster 10.0.14 | Convention-based runtime mapping, configuration and code generation tooling | [MIT](https://github.com/MapsterMapper/Mapster/blob/master/LICENSE) |
| Mapperly 4.3.1 | Compile-time mapper implementation from annotated partial methods | [Apache-2.0](https://github.com/riok/mapperly/blob/main/LICENSE) |
| AgileMapper 1.8.1 | Runtime convention mapping with reusable rule configuration | [MIT](https://github.com/agileobjects/AgileMapper/blob/master/LICENCE.md) |
| ExpressMapper 1.9.1 | Convention mapping with registered mappings and LINQ projection | [Apache-2.0](https://github.com/fluentsprings/ExpressMapper/blob/master/LICENSE) |
| FastDeepCloner 1.3.6 | Reflection-based deep cloning | [MIT](https://github.com/AlenToma/FastDeepCloner/blob/master/LICENSE) |
| DeepCloner 0.10.4 | Deep and shallow cloning with compiled and reflection strategies | [MIT](https://github.com/force-net/DeepCloner/blob/develop/LICENSE) |

The benchmark project pins Mapster, Mapperly, AgileMapper and DeepCloner. AutoMapper 17.0.0 is reviewed from its published license terms and excluded from the runs. The core has its own mapping and cloning implementation. [Benchmark results](benchmarks.md)
