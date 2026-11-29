# Changelog

Versions follow [Semantic Versioning](https://semver.org). Before 1.0.0 a minor version may change the public API.

## 0.1.0

First release.

- `[Scan]` registers the classes of the compiling assembly and its references that pass its filters, with the lifetime, service types, key and strategy it names, or hands each class to a `Handler`.
- `[Decorate]`, `[TryDecorate]`, `[DecorateChain]` and `[TryDecorateChain]` wrap closed and open generic services in decorators whose constructor calls are written out in the generated file.
- `[Service]` and `[NotService]` on a class decide how a scan with `RegisterAs.Attributes` registers it and the classes derived from it.
- `[Include]` reads the attributes of another class, in the same assembly or a referenced one.
- Runtime `Decorate` and `TryDecorate` lambdas, `IsDecoratedInner`, and lookup of the undecorated service.
- Diagnostics LAM001 to LAM022, described in [docs/diagnostics.md](https://github.com/futurenanigans/Lamina/blob/main/docs/diagnostics.md).
- The runtime library targets .NET 8 and is tested on .NET 8, 9, 10 and 11, including NativeAOT. The generator needs the .NET 9 SDK (9.0.100), Visual Studio 17.12, or newer.
