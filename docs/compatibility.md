# Compatibility

[Українська](uk/compatibility.md) · [README](../README.md)

The core targets net8.0, net9.0, net10.0 and net11.0. The repository builds with SDK 11.0.100 or a compatible later 11.0 feature band. CI tests each runtime and package installation on Windows, Linux and macOS. `Auto` uses compiled public-member accessors when available. The reflection engine uses runtime metadata. Native AOT and trimming remain separate verification goals. [CI matrix](https://github.com/sunmeat/morph/actions/workflows/ci.yml)
