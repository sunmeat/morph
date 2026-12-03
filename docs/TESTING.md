# Testing

Test projects: Sunmeat.Morph.Tests. Run `dotnet test -c Release` from the solution root. Review [CI](../.github/workflows/ci.yml) for the actual matrix. Regression priorities: nulls, nested graphs, reference preservation, conversion and protected updates. Use deterministic fixtures, isolated temporary resources and sanitized data. Record environment, commands and failures; keep performance tests separate in `Sunmeat.Morph.Benchmarks`.
