# Lamina

Assembly scanning and decoration for `Microsoft.Extensions.DependencyInjection`, written out at compile time by a source generator. Attributes on a partial method say which classes to register and which decorators to wrap them in, and the generator writes the method. No assembly is scanned at startup, the registrations and decorator chains are readable in a generated file, and a decorator that cannot be built is a build error.

```csharp
public static partial class ApplicationServices
{
    [Scan(AssignableTo = typeof(IQueryHandler<,>), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
    [DecorateChain(typeof(IQueryHandler<,>), typeof(ValidationQueryDecorator<,>), typeof(CachingQueryDecorator<,>))]
    public static partial IServiceCollection AddHandlers(this IServiceCollection services);
}
```

`services.AddHandlers()` registers every query handler in the assembly, then wraps each one in the order listed: validation outermost, caching inside it, the handler last.

## Install

```
dotnet add package Lamina
```

Add the package to every project that declares a registration method; the generator does not flow through a project reference. The runtime library targets .NET 8 and is tested on .NET 8, 9, 10 and 11. Building needs the .NET 9 SDK (9.0.100) or Visual Studio 17.12, or anything newer. An older compiler cannot load the generator (warning CS8032) and leaves the registration method without an implementation (error CS8795).

## Use

Declare a registration method: a `partial` extension method on `IServiceCollection` in a `static partial` class, with attributes from the `Lamina` namespace.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Lamina;

namespace Shop;

public interface IOrderHandler
{
    Task HandleAsync(Order order, CancellationToken cancellationToken);
}

public sealed class PlaceOrderHandler : IOrderHandler { /* ... */ }

public sealed class LoggingOrderHandler(IOrderHandler inner, ILogger<LoggingOrderHandler> logger) : IOrderHandler { /* ... */ }

public static partial class ShopServices
{
    [Scan(AssignableTo = typeof(IOrderHandler), Lifetime = ServiceLifetime.Scoped)]
    [Decorate(typeof(IOrderHandler), typeof(LoggingOrderHandler))]
    public static partial IServiceCollection AddShop(this IServiceCollection services);
}
```

Call it where the container is built:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShop();
```

`AddShop` registers `PlaceOrderHandler` as a scoped `IOrderHandler` and puts `LoggingOrderHandler` around it. Nothing changes where the service is used: a class that takes `IOrderHandler` in its constructor, or a call to `GetRequiredService<IOrderHandler>()`, receives the `LoggingOrderHandler` with the `PlaceOrderHandler` inside it. The scan does not register `LoggingOrderHandler` as a second handler, because its constructor takes the service it implements; `[Decorate]` is what puts it in the container.

The generated method is ordinary C#. Visual Studio and Rider show it under the project's analyzers node, at Lamina.Generator. To keep a copy on disk, set `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` in the project; the file lands under `obj/<configuration>/<framework>/generated/Lamina.Generator/Lamina.Generator.LaminaGenerator/`, named after the method, as in `Shop.ShopServices.AddShop.g.cs`.

## What it covers

| Task | Use |
| --- | --- |
| Register classes chosen by interface, base class, assembly, namespace, name or attribute | `[Scan]` |
| Let each class declare its own service type, lifetime and key | `[Service]` and `[NotService]`, with `[Scan(As = RegisterAs.Attributes)]` |
| Register each selected class with code of your own | `[Scan(Handler = ...)]` |
| Wrap a service in a decorator | `[Decorate]`, `[TryDecorate]` |
| Wrap a service in several decorators in a fixed order | `[DecorateChain]`, `[TryDecorateChain]` |
| Share a set of rules between projects | `[Include]` |
| Decorate with a lambda at run time | `services.Decorate(...)`, `services.TryDecorate(...)` and their `Keyed` forms |
| Resolve a service without its decorators | `provider.GetRequiredUndecoratedService<T>()`, `provider.GetUndecoratedServices<T>()` |

[docs/guide.md](https://github.com/futurenanigans/Lamina/blob/main/docs/guide.md) has an example and the rules for each task. [docs/diagnostics.md](https://github.com/futurenanigans/Lamina/blob/main/docs/diagnostics.md) gives the cause and the fix for each LAM build diagnostic. For a project moving from Scrutor, [docs/scrutor.md](https://github.com/futurenanigans/Lamina/blob/main/docs/scrutor.md) maps each call to its attribute and lists the differences.

## Limits

The generator registers only what the compiler can see:

- A scan cannot run a predicate over types. Filters work on names, namespaces and attributes, and a `Handler` covers the rest.
- A scan reads the compiling project and its references. Assemblies loaded at run time, such as plugins, are out of reach.
- Decorating an open generic service with an attribute needs its closed forms at compile time. The runtime `Decorate(Type, ...)` lambda decorates a closed form registered from code the generator never saw.

## Building

The SDK version is pinned in `global.json`.

```
dotnet build Lamina.slnx
dotnet test --solution Lamina.slnx
dotnet pack src/Lamina/Lamina.csproj
```

`benchmarks/` measures registration, resolution and cold start against other scanning libraries; [docs/benchmarks.md](https://github.com/futurenanigans/Lamina/blob/main/docs/benchmarks.md) has the results. `samples/Lamina.AotSmoke` is published with NativeAOT and run in CI.

Lamina is released under the MIT licence. The constraint checker is adapted from ServiceScan.SourceGenerator (MIT); `THIRD-PARTY-NOTICES.md` carries its notice.
