# Benchmarks

`benchmarks/Lamina.Benchmarks` measures Lamina against Scrutor and the two source generators with the closest scope, ServiceScan.SourceGenerator and ZeroAlloc.Inject, using BenchmarkDotNet. The projects build with the solution, and CI does not run them.

```
cd benchmarks/Lamina.Benchmarks
dotnet run -c Release -- --filter '*'
```

`--filter '*Registration*'` and similar run one class, and `--job Dry` runs each benchmark once to check the setup.

## What is measured

The fixture assembly `Lamina.Benchmarks.Handlers` holds 100 classes, each implementing one closed `IHandler<MessageNNN>`. Every library registers all 100 as their interfaces with a transient lifetime. In the decorated scenarios each is wrapped in `WrappingHandler<TMessage>`, which lives outside the scanned assembly so that neither Lamina nor Scrutor registers it as an open generic handler.

Before any class is measured, its setup builds a provider from every library's registrations and resolves all 100 handlers, checking the count, the lifetime, the value each returns and whether it is wrapped. A library that registers less fails the run.

| Scenario | Scrutor | Lamina | ServiceScan | ZeroAlloc |
|---|---|---|---|---|
| `Registration`: scan 100 handlers into a new collection | yes | yes | yes | yes |
| `DecoratedRegistration`: the same plus an open generic decorator | yes | yes | no | no |
| `Resolution`: resolve one handler from a built provider | yes | yes | yes | yes |
| `Resolution`, decorated | yes | yes | no | no |
| `Startup`: register, build and resolve once in a fresh process | yes | yes | yes | yes |
| `Startup`, decorated | yes | yes | no | no |

ServiceScan.SourceGenerator has no decoration. ZeroAlloc.Inject applies an open generic `[Decorator]` only to an open generic registration such as `Repository<T> : IRepository<T>`, so it cannot wrap closed handlers like these; it reports ZAI012 instead. ZeroAlloc is measured through its generated `IServiceCollection` method, not its standalone container. It registers each handler as its interface and as its concrete class, both through `TryAdd`, so its collection holds 200 descriptors where the others hold 100.

`Startup` uses BenchmarkDotNet's cold start strategy: 30 processes, each running the benchmark once with no warmup, so assembly loading, reflection and JIT compilation are inside the measurement. Each process also pays the runtime's own startup, which is the same for every library.

## Results

Measured on 2026-11-27 with BenchmarkDotNet 0.15.8, .NET 10.0.15 (SDK 10.0.404), Windows 11 25H2, Intel Core i5-9500 at 3.00 GHz. Package versions: Scrutor 7.0.0, ServiceScan.SourceGenerator 3.2.2, ZeroAlloc.Inject 1.12.0, Microsoft.Extensions.DependencyInjection 10.0.13.

Registration of 100 handlers:

| Library | Mean | Ratio | Allocated |
|---|---:|---:|---:|
| Scrutor | 125.8 µs | 1.00 | 112.9 KB |
| Lamina | 1.11 µs | 0.009 | 8.4 KB |
| ServiceScan | 1.33 µs | 0.011 | 8.4 KB |
| ZeroAlloc | 42.9 µs | 0.34 | 16.7 KB |

Registration of 100 handlers with an open generic decorator:

| Library | Mean | Ratio | Allocated |
|---|---:|---:|---:|
| Scrutor | 206.3 µs | 1.00 | 196.3 KB |
| Lamina | 12.7 µs | 0.06 | 45.0 KB |

Resolving `IHandler<Message050>`:

| Library | Plain | Allocated | Decorated | Allocated |
|---|---:|---:|---:|---:|
| Scrutor | 13.9 ns | 24 B | 141.3 ns | 80 B |
| Lamina | 13.6 ns | 24 B | 36.2 ns | 48 B |
| ServiceScan | 13.9 ns | 24 B | | |
| ZeroAlloc | 18.5 ns | 24 B | | |

Cold start, register and build and resolve once:

| Library | Plain | Allocated | Decorated | Allocated |
|---|---:|---:|---:|---:|
| Scrutor | 42.8 ms | 234.0 KB | 50.5 ms | 329.6 KB |
| Lamina | 29.0 ms | 29.7 KB | 38.8 ms | 102.4 KB |
| ServiceScan | 27.8 ms | 29.7 KB | | |
| ZeroAlloc | 34.2 ms | 56.5 KB | | |

## Reading the numbers

Registration is where scanning at compile time shows. Lamina and ServiceScan emit the same 100 `Add` calls and cost about a microsecond; Scrutor enumerates the assembly's types and tests each against the filter by reflection. ZeroAlloc registers through `TryAdd`, which searches the collection before each of its 200 additions; that is the likely source of its 43 µs, though it has not been profiled.

With decoration, Lamina's registration rises from 1 µs to 13 µs. Both Lamina and Scrutor decorate at run time by rewriting the collection: each of the 100 descriptors moves to a private key and a factory takes its place. Those two descriptors, the key and the factory account for most of Lamina's 45 KB per call.

Once the provider is built, a plain resolve costs the same for every library, because all of them hand the container an ordinary descriptor. ZeroAlloc's factory delegate costs about 5 ns more than a type registration. A decorated resolve is where Lamina's generated constructor calls show: Scrutor creates each decorator through `ActivatorUtilities`, at 141 ns against Lamina's 36 ns.

In a fresh process, Lamina saves about a third of Scrutor's startup with or without decoration. Most of the remaining cost is the JIT compiling code on first use: Microsoft DI's own provider and resolution code, which every library pays, and for Lamina the generated registration method, whose size grows with the number of closed forms a decorator covers. An application that publishes with `PublishReadyToRun` has the generated method compiled ahead of time; on the same fixture, decorated registration then took 3.3 ms in a fresh process with no methods left for the JIT.

These numbers come from one machine and one fixture shape. Rerun them on the hardware that matters before quoting a ratio.

## The generator in the editor

`benchmarks/Lamina.Generator.Benchmarks` measures what the generator costs while a project is being edited. It builds a synthetic application as a Roslyn compilation, runs the generator once on a driver, then times one more run of the same driver after one edit, which is how an IDE drives a generator. CI does not run it.

```
cd benchmarks/Lamina.Generator.Benchmarks
dotnet run -c Release -- --filter '*'
dotnet run -c Release -- steps
dotnet run -c Release -- memory
```

The full matrix takes several minutes. `steps` prints, for each kind of edit, what Roslyn reports for the generator's output step and whether the generated text changed.

The application is a set of groups, each with a message class, its `IHandler<TMessage>` implementation, a service interface and its service, in one file per handler and one per service across ten namespaces. The class counts below are the classes in those groups. The `Scan` shape has one `[Scan(AssignableTo = typeof(IHandler<>))]`. The `Combined` shape adds an open generic `[Decorate]` and a scan of a referenced library with 150 classes.

Measured on 2026-11-28 with BenchmarkDotNet 0.15.8, .NET 10.0.15 (SDK 10.0.404), Windows 11 25H2, Intel Core i5-9500 at 3.00 GHz. The benchmark process loads Microsoft.CodeAnalysis 4.14.0, the version BenchmarkDotNet brings in, where the generator is compiled against 4.12.0. Each case is 10 single runs after 2 warmup runs, with tiered compilation off.

The generator runs again only when an edit can change what it generates. It compares each compilation with the one it last generated for: the options, the references, and every file whose syntax tree was replaced. A replaced file counts as unchanged when Roslyn's top-level equivalence (`SyntaxFactory.AreEquivalent` with `topLevel: true`) holds, which ignores member bodies, and the generic names written in it are the same, because the closed forms for NativeAOT are read from those. A referenced project is compared the same way. A file that a Lamina diagnostic points into counts as changed on any edit, so the diagnostic keeps its position. Roslyn then reuses the generated files of the earlier run.

One run after an edit, with one registration method:

| Classes | Shape | A method body in an unrelated file | Allocated | A new class that a scan selects | Allocated |
|---:|---|---:|---:|---:|---:|
| 100 | Scan | 0.21 ms | 52 KB | 6.2 ms | 1.0 MB |
| 100 | Combined | 0.22 ms | 52 KB | 11.2 ms | 2.2 MB |
| 1,000 | Scan | 0.51 ms | 324 KB | 63.7 ms | 8.8 MB |
| 1,000 | Combined | 0.47 ms | 324 KB | 78.0 ms | 11.9 MB |
| 5,000 | Scan | 1.9 ms | 1.4 MB | 737 ms | 45.2 MB |
| 5,000 | Combined | 1.9 ms | 1.4 MB | 790 ms | 55.7 MB |

The kind of edit, at 1,000 classes with the `Combined` shape:

| Edit | 1 method | 10 methods |
|---|---:|---:|
| A method body in an unrelated file | 0.47 ms | 0.53 ms |
| A method body in the file of a registration method | 0.52 ms | 0.62 ms |
| A new class that a scan selects | 78.3 ms | 89.4 ms |

`steps` reports the output step as cached after the two method body edits and when nothing was edited, and as modified after the new class.

Reusing a run keeps the compilation it generated for reachable, with the symbols the generator read from it, until the next run that generates again. `memory` prints the managed memory reachable after a method body edit, with the `Combined` shape, once the edited compilation has had the same symbols read:

| Classes | A driver that generated for the edited compilation | Added by the compilation the reused run keeps |
|---:|---:|---:|
| 1,000 | 19.5 MB | 2.5 MB |
| 5,000 | 55.5 MB | 11.8 MB |

The first run of a new driver on a new compilation, `Combined` shape:

| Classes | Mean | Allocated |
|---:|---:|---:|
| 100 | 22.4 ms | 6.2 MB |
| 1,000 | 112 ms | 18.5 MB |
| 5,000 | 873 ms | 74.1 MB |

What the compiler charges for the symbols alone, with no generator, on the compilation that follows an edit to an unrelated method body:

| Read through the symbol API | 1,000 classes | 5,000 classes |
|---|---:|---:|
| Every type, through `GetTypeMembers` | 3.1 ms | 18.2 ms |
| Every type, through `GetMembers` on each type | 81.1 ms | 735 ms |
| Every type and its `AllInterfaces` | 24.2 ms | 309 ms |
| Every class's interfaces, and the constructor parameters of each `IHandler<>` implementer | 54.1 ms | 641 ms |
| A driver run when nothing was edited | 0.24 ms | 0.95 ms |

The fourth row is what the `Scan` shape has to read to select the handlers and to leave out a class that takes its own service. A run of the generator that generates again for that shape took 63.7 ms and 737 ms.

At 5,000 classes one `Combined` case that generates again measured 776 ms in one benchmark class and 918 ms in another during the same session, so a difference under about 150 ms at that size is within the noise of this setup.
