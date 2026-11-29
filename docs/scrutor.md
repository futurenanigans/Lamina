# Moving from Scrutor

A Scrutor setup such as this:

```csharp
services.Scan(scan => scan
    .FromAssemblyOf<PlaceOrderHandler>()
    .AddClasses(classes => classes.AssignableTo<IOrderHandler>())
    .AsImplementedInterfaces()
    .WithScopedLifetime());
services.Decorate<IOrderHandler, LoggingOrderHandler>();
```

becomes a registration method:

```csharp
public static partial class MigratedServices
{
    [Scan(FromAssemblyOf = typeof(PlaceOrderHandler), AssignableTo = typeof(IOrderHandler), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped, PublicOnly = true)]
    [Decorate(typeof(IOrderHandler), typeof(LoggingOrderHandler))]
    public static partial IServiceCollection AddMigratedHandlers(this IServiceCollection services);
}
```

`PublicOnly = true` keeps Scrutor's default of public classes only. The [guide](guide.md) explains each attribute.

## Scan equivalents

| `[Scan]` property | Scrutor |
| --- | --- |
| `FromAssemblyOf`, `AssemblyNameFilter` (`*` wildcards, `,` separated) | `FromAssemblyOf`, `FromAssemblies` |
| `AssemblyNameFilter` over the compilation's references | `FromApplicationDependencies`, `FromDependencyContext` |
| `FromAssemblyDependenciesOf` | `FromAssemblyDependencies` |
| `FromTypes` | `FromTypes`, `FromType<T>` |
| `PublicOnly` | `AddClasses(publicOnly)` |
| `AssignableTo`, `AssignableToAny`, `NotAssignableTo` | `AssignableTo`, `AssignableToAny` |
| `WithAttribute`, `WithoutAttribute` | `WithAttribute`, `WithoutAttribute` |
| `InNamespaces`, `InNamespacesOf`, `InExactNamespaces`, `InExactNamespacesOf`, `NotInNamespaces`, `NotInNamespacesOf` | `InNamespaces`, `InNamespaceOf`, `InExactNamespaces`, `InExactNamespaceOf`, `NotInNamespaces`, `NotInNamespaceOf` |
| `TypeNameFilter`, `NotTypeNameFilter` | `Where` on the type name |
| `As` = `Self`, `ImplementedInterfaces`, `SelfWithInterfaces`, `MatchingInterface`, `Attributes` | `AsSelf`, `AsImplementedInterfaces`, `AsSelfWithInterfaces`, `AsMatchingInterface`, `UsingAttributes` |
| `AsTypes` | `As(types)` |
| `NotAsInterfaces` | the predicate of `AsImplementedInterfaces`, `AsSelfWithInterfaces` and `AsMatchingInterface` |
| `Lifetime` | `WithLifetime` |
| `ServiceKey` | `WithServiceKey` |
| `Strategy` = `Append`, `Skip`, `Throw`, `ReplaceServiceType`, `ReplaceImplementationType`, `ReplaceAll` | `UsingRegistrationStrategy` |
| `Handler` | `Where` and `As(Func<...>)`, written as a generic method |

## Where scanning differs

- `PublicOnly` defaults to false. Scrutor's `AddClasses()` takes public classes only.
- `ImplementedInterfaces` leaves out `IDisposable` and `IAsyncDisposable` as well as `IEnumerable`.
- A scan does not register a class that decorates the service it would be registered as. Scrutor's scan registers it as one more implementation.
- Registrations are emitted one scanned assembly after another, each in order of full type name, so `IEnumerable<T>` order is stable across builds.
- Predicates (`Where`, `WithLifetime(Func<Type, ...>)`, `As(Func<...>)`, `WithAttribute<T>(predicate)`) have no compile-time form. Use the name, namespace and attribute filters, `NotAsInterfaces`, `[Service]` on the classes, or a `Handler`.
- `FromAssemblyDependenciesOf` reads an assembly's references from its metadata. For the project declaring the method, that is every reference passed to the compiler, including references its code never uses.
- Scrutor's `[ServiceDescriptor]` is not read. A class that carries one takes a `[Service]` with the same service type, lifetime and key.
- When a class and one of its base classes declare the same service type and key, the class's own `[Service]` replaces the inherited one. Scrutor registers both.

## Where decoration differs

Decoration rewrites the collection as Scrutor does: each matching descriptor moves to a private key with its lifetime unchanged, and the original slot resolves the decorator around it. A decorator added by a later call wraps outermost in both.

- `Decorate(Type, Type)` and `Decorate<TService, TDecorator>()` are attributes, not runtime calls. The lambda overloads exist in both libraries with the same signatures. Lamina's are in the `Lamina` namespace and Scrutor's in `Microsoft.Extensions.DependencyInjection`, so in a project that references both, a file with `using Lamina;` calls one through its class, as in `LaminaServiceCollectionExtensions.Decorate(services, ...)`. A file without that using directive keeps calling Scrutor's.
- Custom `DecorationStrategy` subclasses have no equivalent. Use a lambda.
- An attribute on an open generic service throws when a registered closed form was not visible at compile time. Scrutor decorates whatever is registered when the call runs.
- Scrutor returns a `DecoratedService<T>` handle from each `Decorate` call, which resolves what was registered before that one decoration. Lamina's `GetRequiredUndecoratedService<T>()` resolves the registration beneath every decorator and needs no handle.
- A keyed implementation that takes `[ServiceKey]`, and a type or factory registration under `KeyedService.AnyKey`, throw a `DecorationException` when decorated. With Scrutor the implementation receives the rewritten key.
- Neither library decorates an open generic registration such as `AddScoped(typeof(IRepository<>), typeof(Repository<>))`.
