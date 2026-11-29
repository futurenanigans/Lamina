# Lamina usage guide

Each section is one task and the attributes or calls that do it. The examples share one application, `Shop`, and each type is declared once, where it first appears. [diagnostics.md](diagnostics.md) explains each build error.

Every attribute goes on a registration method: a `partial` extension method on `IServiceCollection` in a `static partial` class, returning `void` or `IServiceCollection`. Scans run first, then decorations, whatever order the attributes are written in. The examples assume `using Microsoft.Extensions.DependencyInjection;` and `using Lamina;`, plus `using Microsoft.Extensions.Logging;` where a logger appears.

## Register every implementation of an interface

```csharp
public sealed record Order(int Id);

public interface IOrderHandler
{
    Task HandleAsync(Order order);
}

public sealed class PlaceOrderHandler : IOrderHandler
{
    public Task HandleAsync(Order order) => Task.CompletedTask;
}

public sealed class CancelOrderHandler : IOrderHandler
{
    public Task HandleAsync(Order order) => Task.CompletedTask;
}

public static partial class OrderServices
{
    [Scan(AssignableTo = typeof(IOrderHandler), Lifetime = ServiceLifetime.Scoped)]
    public static partial IServiceCollection AddOrderHandlers(this IServiceCollection services);
}
```

Both handlers become scoped `IOrderHandler` registrations, and `GetServices<IOrderHandler>()` returns them in order of full type name. A class that implements `IOrderHandler` and also takes one in its constructor is a decorator, and the scan does not register it as a third handler. [Decorate a service](#decorate-a-service) shows how it is applied.

A scan selects concrete, non-static classes that generated code in the method's type can name. A class nested in a generic type is left out, and so is a class marked `[Obsolete(..., error: true)]` or nested in one. The generated file lists the obsolete classes and the decorators it left out.

The decorator check looks at every public constructor. A class with any public constructor that takes the service it would be registered as is left out as that service, even when it has other constructors. A composite that takes one `IOrderHandler` is an example, and so is a class with a public copy constructor in a scan that registers classes as themselves. Leaving a class out never decorates anything with it, and the build warns (LAM022) when no decoration attribute in the project names the class. Register such a class with an ordinary call such as `services.AddScoped<IOrderHandler, CompositeOrderHandler>()`.

Every `[Scan]` property is optional. One that leaves something out starts with `Not` or `Without`, a singular name takes one value, and a plural name takes an array.

`AssignableTo` also takes a base class, and then registers direct and indirect subclasses as that base. `AssignableToAny` takes several types and registers each class as the ones it implements:

```csharp
public interface IRefundHandler
{
    Task RefundAsync(Order order);
}

public sealed class RefundHandler : IRefundHandler
{
    public Task RefundAsync(Order order) => Task.CompletedTask;
}

public static partial class OrderServices
{
    [Scan(AssignableToAny = new[] { typeof(IOrderHandler), typeof(IRefundHandler) }, Lifetime = ServiceLifetime.Scoped)]
    public static partial IServiceCollection AddAllHandlers(this IServiceCollection services);
}
```

## Register a class under its interfaces

`As` picks the service types a class registers as. Without it, a scan with `AssignableTo` registers the `AssignableTo` types and any other scan registers the class itself.

```csharp
public interface IMailer
{
    void Send(string to);
}

public interface IMailQueue
{
    int Pending { get; }
}

public sealed class Mailer : IMailer, IMailQueue, IDisposable
{
    public int Pending => 0;

    public void Send(string to)
    {
    }

    public void Dispose()
    {
    }
}

public static partial class MailServices
{
    // IMailer and IMailQueue. IDisposable, IAsyncDisposable and IEnumerable are never registered this way.
    [Scan(AssignableTo = typeof(IMailer), As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddMailInterfaces(this IServiceCollection services);

    // Mailer, IMailer and IMailQueue, all resolving to the same instance.
    [Scan(AssignableTo = typeof(IMailer), As = RegisterAs.SelfWithInterfaces, Lifetime = ServiceLifetime.Singleton)]
    public static partial IServiceCollection AddSharedMailer(this IServiceCollection services);

    // Only the interface named after the class: IMailer for Mailer.
    [Scan(AssignableTo = typeof(IMailer), As = RegisterAs.MatchingInterface)]
    public static partial IServiceCollection AddMatchingMailer(this IServiceCollection services);

    // IMailer only.
    [Scan(AssignableTo = typeof(IMailer), As = RegisterAs.ImplementedInterfaces, NotAsInterfaces = new[] { typeof(IMailQueue) })]
    public static partial IServiceCollection AddMailerWithoutQueue(this IServiceCollection services);
}
```

`NotAsInterfaces` applies to `ImplementedInterfaces`, `SelfWithInterfaces` and `MatchingInterface`. An open generic such as `typeof(IRepository<>)` excludes every form of that interface.

`AsTypes` names the service types outright. A class that does not implement one of them is a build error (LAM011):

```csharp
public static partial class MailServices
{
    [Scan(AssignableTo = typeof(IMailer), AsTypes = new[] { typeof(IMailQueue) })]
    public static partial IServiceCollection AddMailQueues(this IServiceCollection services);
}
```

## Choose where to scan

A scan reads the assembly that declares the method unless it names a source. The sources combine, so a scan can read an assembly and a few listed types together.

```csharp
public sealed class PaymentModule;

public static partial class SourceExamples
{
    // The assembly that holds PaymentModule, typically another project.
    [Scan(FromAssemblyOf = typeof(PaymentModule), AssignableTo = typeof(IOrderHandler))]
    public static partial IServiceCollection AddHandlersFromPayments(this IServiceCollection services);

    // Every referenced assembly whose name matches, and the declaring one if it matches.
    [Scan(AssemblyNameFilter = "Shop.*", AssignableTo = typeof(IOrderHandler))]
    public static partial IServiceCollection AddHandlersFromShopAssemblies(this IServiceCollection services);

    // PaymentModule's assembly and every assembly it references.
    [Scan(FromAssemblyDependenciesOf = typeof(PaymentModule), AssignableTo = typeof(IOrderHandler))]
    public static partial IServiceCollection AddHandlersFromPaymentsAndDependencies(this IServiceCollection services);

    // Only these classes. The other filters still apply to them.
    [Scan(FromTypes = new[] { typeof(PlaceOrderHandler), typeof(CancelOrderHandler) }, AssignableTo = typeof(IOrderHandler))]
    public static partial IServiceCollection AddListedHandlers(this IServiceCollection services);
}
```

A scan covers the declaring project and what it references at compile time. Assemblies loaded at run time, such as plugins, are out of reach. For the declaring project, `FromAssemblyDependenciesOf` reads every reference passed to the compiler, including ones the code never uses.

## Narrow the classes a scan selects

```csharp
namespace Shop.Orders.Legacy
{
    public sealed class LegacyOrderHandler : IOrderHandler
    {
        public Task HandleAsync(Order order) => Task.CompletedTask;
    }
}

namespace Shop
{
    public sealed class FakeOrderHandler : IOrderHandler
    {
        public Task HandleAsync(Order order) => Task.CompletedTask;
    }

    public static partial class FilterExamples
    {
        [Scan(
            AssignableTo = typeof(IOrderHandler),
            InNamespacesOf = new[] { typeof(PlaceOrderHandler) },
            NotInNamespaces = new[] { "Shop.Orders.Legacy" },
            NotTypeNameFilter = "*.Fake*,*.Stub*",
            WithoutAttribute = typeof(ObsoleteAttribute),
            PublicOnly = true)]
        public static partial IServiceCollection AddCurrentHandlers(this IServiceCollection services);
    }
}
```

- `InNamespaces` and `InNamespacesOf` include child namespaces. `InExactNamespaces` and `InExactNamespacesOf` do not. `NotInNamespaces` and `NotInNamespacesOf` exclude a namespace and its children.
- `TypeNameFilter` and `NotTypeNameFilter` match the namespace-qualified name without type arguments, such as `Shop.FakeOrderHandler`. `*` matches any run of characters, and `,` separates alternatives.
- `WithAttribute` and `WithoutAttribute` look at the class, and at its base classes unless the attribute is declared with `AttributeUsage(Inherited = false)`.
- `NotAssignableTo` leaves out classes assignable to a type.
- `PublicOnly` leaves out classes that are not public. It defaults to false.

A scan that selects nothing is a build warning (LAM015), so a filter that excludes everything does not go unnoticed.

## Set the lifetime and the service key

```csharp
public interface IPaymentProvider
{
    Task ChargeAsync(Order order);
}

public sealed class CardPaymentProvider : IPaymentProvider
{
    public Task ChargeAsync(Order order) => Task.CompletedTask;
}

public enum PaymentChannel
{
    Card,
    Invoice,
}

public static partial class PaymentServices
{
    [Scan(AssignableTo = typeof(IPaymentProvider), Lifetime = ServiceLifetime.Singleton, ServiceKey = PaymentChannel.Card)]
    public static partial IServiceCollection AddCardPayments(this IServiceCollection services);
}

public sealed class Checkout([FromKeyedServices(PaymentChannel.Card)] IPaymentProvider payments)
{
    public Task PayAsync(Order order) => payments.ChargeAsync(order);
}
```

A key is any attribute constant: a string, a number, an enum value or a `typeof`. An array is a build error (LAM012).

## Decide what happens to existing registrations

`Strategy` says what a scan does when a registration for the same service already exists.

```csharp
public interface IClock
{
    DateTimeOffset Now { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}

public static partial class ClockServices
{
    [Scan(AssignableTo = typeof(IClock), Strategy = RegistrationStrategy.Skip)]
    public static partial IServiceCollection AddClocks(this IServiceCollection services);
}
```

```csharp
// In a test project
public sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset Now => now;
}
```

```csharp
services.AddSingleton<IClock>(new FixedClock(DateTimeOffset.UnixEpoch));
services.AddClocks();
```

The fixed clock a test registered first stays, and `SystemClock` is not added. The strategies are:

- `Append`, the default, adds every registration.
- `Skip` adds nothing for a service type and key that are already registered.
- `Throw` throws a `DuplicateServiceRegistrationException` for one.
- `ReplaceServiceType` removes earlier registrations of the same service type and key first.
- `ReplaceImplementationType` removes earlier registrations with the same implementation type, whatever their service type and key.
- `ReplaceAll` removes earlier registrations matching either.

## Let each class declare its registration

With `As = RegisterAs.Attributes`, each class says how it is registered:

```csharp
public interface IAuditLog
{
    void Write(string entry);
}

[Service<IClock>(Lifetime = ServiceLifetime.Singleton)]
[Service<IAuditLog>(Lifetime = ServiceLifetime.Scoped, ServiceKey = "audit")]
public sealed class AuditingClock : IClock, IAuditLog
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;

    public void Write(string entry)
    {
    }
}

[Service]
public sealed class InvoiceNumberer : IDisposable
{
    public void Dispose()
    {
    }
}

public static partial class InfrastructureServices
{
    [Scan(InNamespacesOf = new[] { typeof(AuditingClock) }, As = RegisterAs.Attributes)]
    public static partial IServiceCollection AddInfrastructure(this IServiceCollection services);
}
```

`[Service<T>]` and `[Service(typeof(T))]` register the class as `T`. `[Service]` with no service type registers the class, every interface it implements and every base class other than `object`, so `InvoiceNumberer` is also registered as `IDisposable`. A class without an attribute is not registered.

A class also takes the attributes of its base classes, so a `[Service]` on an abstract base registers every class derived from it, and a derived class adds services with attributes of its own. When a class declares a service type and key that a base class also declares, its own declaration replaces the inherited one. `[NotService]` keeps a class out. A class derived from it takes nothing from it or from the classes above it, and is registered only by its own `[Service]`.

## Write the registration yourself

A `Handler` takes over registration. The scan calls a generic method once per selected class, with that class as the type argument, so the method can register it however it needs. It takes the place of a predicate over the scanned types:

```csharp
public interface IJob
{
    static abstract string Schedule { get; }

    Task RunAsync(CancellationToken cancellationToken);
}

public sealed class NightlyReport : IJob
{
    public static string Schedule => "0 2 * * *";

    public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed record JobSchedule(Type Job, string Cron);

public static partial class JobServices
{
    [Scan(AssignableTo = typeof(IJob), Handler = nameof(AddJob))]
    public static partial IServiceCollection AddJobs(this IServiceCollection services);

    private static void AddJob<T>(IServiceCollection services)
        where T : class, IJob
    {
        services.AddScoped<T>();
        services.AddSingleton(new JobSchedule(typeof(T), T.Schedule));
    }
}
```

The handler is a static void method on the type that declares the scan, with one type parameter and one `IServiceCollection` parameter. Its generic constraints filter the scan: a class outside them is not passed, and neither is an open generic class. The generated file lists both. Because the handler decides the registration, setting `As`, `AsTypes`, `NotAsInterfaces`, `Lifetime`, `ServiceKey` or `Strategy` on the same scan is a build error (LAM020).

## Register open generic classes

```csharp
public interface IRepository<T>
{
    T? Find(int id);
}

public sealed class Repository<T> : IRepository<T>
{
    public T? Find(int id) => default;
}

public sealed class OrderRepository : IRepository<Order>
{
    public Order? Find(int id) => new(id);
}

public static partial class DataServices
{
    [Scan(AssignableTo = typeof(IRepository<>), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
    public static partial IServiceCollection AddRepositories(this IServiceCollection services);
}
```

`Repository<T>` registers as the open generic `IRepository<>`, and `OrderRepository` as `IRepository<Order>`. Resolving `IRepository<Order>` returns `OrderRepository`, and any other `IRepository<T>` returns `Repository<T>`.

Under NativeAOT the container cannot close an open generic over a value type. For each value-type form that the project's source names, such as `IRepository<int>` in a constructor parameter or a `GetRequiredService` call, the method adds a closed registration that is used only when dynamic code is unavailable. A form named only at run time, or only in another assembly, is not covered, and `IEnumerable<IRepository<int>>` still throws under NativeAOT because the container tries to close the open registration for it.

## Decorate a service

```csharp
public sealed class LoggingOrderHandler(IOrderHandler inner, ILogger<LoggingOrderHandler> logger) : IOrderHandler
{
    public Task HandleAsync(Order order)
    {
        logger.LogInformation("Handling order {OrderId}", order.Id);
        return inner.HandleAsync(order);
    }
}

public sealed class RetryingPaymentProvider(IPaymentProvider inner) : IPaymentProvider
{
    public Task ChargeAsync(Order order) => inner.ChargeAsync(order);
}

public static partial class DecoratedServices
{
    [Scan(AssignableTo = typeof(IOrderHandler), Lifetime = ServiceLifetime.Scoped)]
    [Decorate(typeof(IOrderHandler), typeof(LoggingOrderHandler))]
    [TryDecorate(typeof(IPaymentProvider), typeof(RetryingPaymentProvider), ServiceKey = PaymentChannel.Card)]
    public static partial IServiceCollection AddDecoratedHandlers(this IServiceCollection services);
}
```

Code that uses `IOrderHandler` does not change. A constructor parameter of that type, `GetRequiredService<IOrderHandler>()` and each entry of `GetServices<IOrderHandler>()` receive a `LoggingOrderHandler` with the scanned handler inside it. The decorator is not registered on its own and is never asked for by its own type.

`[Decorate]` wraps every registration of the service, however it was added, and throws a `DecorationException` when there is none. `[TryDecorate]` does nothing when there is none. `ServiceKey` decorates only the registrations under that key. The decorated registration keeps its lifetime, and the container still disposes it.

Two kinds of keyed registration cannot be decorated. Decoration moves the original registration to a private key, so its implementation would stop receiving the key it was registered under. The first is a keyed service whose implementation has a constructor parameter marked `[ServiceKey]`. The second is a registration made under `KeyedService.AnyKey` by type or by factory, which would also be created once for all keys instead of once per requested key. `[Decorate]`, `[TryDecorate]` and the runtime lambda methods all throw a `DecorationException` for either one and leave the collection unchanged. An instance registered under `KeyedService.AnyKey` is decorated like any other registration.

`WhenRegistered` applies a decorator only when another service is registered by the time the method runs, which turns a decorator on with a feature:

```csharp
public sealed class TracingOptions;

public sealed class TracingPaymentProvider(IPaymentProvider inner) : IPaymentProvider
{
    public Task ChargeAsync(Order order) => inner.ChargeAsync(order);
}

public static partial class TracingServices
{
    [TryDecorate(typeof(IPaymentProvider), typeof(TracingPaymentProvider), WhenRegistered = typeof(TracingOptions))]
    public static partial IServiceCollection AddPaymentTracing(this IServiceCollection services);
}
```

Calling a second method that decorates the same service wraps the result of the first, so its decorator is outermost.

## Apply several decorators in a fixed order

```csharp
public sealed class ValidatingOrderHandler(IOrderHandler inner) : IOrderHandler
{
    public Task HandleAsync(Order order) => order.Id > 0 ? inner.HandleAsync(order) : throw new ArgumentException("Unknown order.");
}

public sealed class TransactionalOrderHandler(IOrderHandler inner) : IOrderHandler
{
    public Task HandleAsync(Order order) => inner.HandleAsync(order);
}

public static partial class PipelineServices
{
    [Scan(AssignableTo = typeof(IOrderHandler), Lifetime = ServiceLifetime.Scoped)]
    [DecorateChain(typeof(IOrderHandler), typeof(LoggingOrderHandler), typeof(ValidatingOrderHandler), typeof(TransactionalOrderHandler))]
    public static partial IServiceCollection AddOrderPipeline(this IServiceCollection services);
}
```

Decorators are listed outermost first, as a resolved handler reads: logging, then validation, then the transaction, then the handler. `[TryDecorateChain]` takes the same arguments and does nothing when the service is not registered, as `[TryDecorate]` does. Only one attribute in a method may decorate a given service and key, and an open generic service counts as each of its closed forms (LAM013), so the order is always the one written in a single chain.

## Decorate an open generic service

```csharp
public sealed class CachingRepository<T>(IRepository<T> inner) : IRepository<T>
    where T : class
{
    public T? Find(int id) => inner.Find(id);
}

public static partial class CachedDataServices
{
    [Scan(AssignableTo = typeof(IRepository<>), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
    [Decorate(typeof(IRepository<>), typeof(CachingRepository<>))]
    public static partial IServiceCollection AddCachedRepositories(this IServiceCollection services);
}
```

Every closed registration, such as `IRepository<Order>`, is wrapped in `CachingRepository<Order>`. A closed form that breaks the decorator's constraints, here a value type, is left undecorated. The generator writes one constructor call per closed form, so it needs to see each form: one implemented by a class in the project or a scanned assembly, or registered by a scan in the same method. A closed form registered from code it never saw makes the registration method throw when it is called. Scan the assembly that holds the implementation, decorate that closed form in a registration method of its own, or decorate it with a runtime lambda, as shown below.

An open generic registration such as `AddScoped(typeof(IRepository<>), typeof(Repository<>))` is not decorated.

## Give a decorator its own dependencies

```csharp
public sealed class AuditedPaymentProvider(
    IPaymentProvider inner,
    [FromKeyedServices("audit")] IAuditLog audit,
    TimeProvider? time = null) : IPaymentProvider
{
    public Task ChargeAsync(Order order)
    {
        audit.Write($"Charged order {order.Id} at {(time ?? TimeProvider.System).GetUtcNow()}");
        return inner.ChargeAsync(order);
    }
}

public static partial class AuditedPaymentServices
{
    [Decorate(typeof(IPaymentProvider), typeof(AuditedPaymentProvider), ServiceKey = PaymentChannel.Card)]
    public static partial IServiceCollection AddPaymentAuditing(this IServiceCollection services);
}
```

The generator picks the constructor `ActivatorUtilities` would: the one marked `[ActivatorUtilitiesConstructor]`, otherwise the longest one that takes the decorated service once. Other parameters resolve from the container, `[FromKeyedServices]` resolves by key, and a parameter with a default value receives the default when nothing is registered. A parameter that is a string, number, enum or `CancellationToken` without a default is a build warning (LAM018), since the container rarely holds one.

## Share registrations between applications

A profile is a type that carries the attributes, and `[Include]` copies them into a registration method. The profile can live in a library, so one pipeline order serves every application:

```csharp
[Scan(AssignableTo = typeof(IOrderHandler), Lifetime = ServiceLifetime.Scoped)]
[TryDecorateChain(typeof(IOrderHandler), typeof(LoggingOrderHandler), typeof(ValidatingOrderHandler))]
public static class OrderPipelineProfile;

public static partial class ApplicationServices
{
    [Include(typeof(OrderPipelineProfile))]
    public static partial IServiceCollection AddOrderProfile(this IServiceCollection services);
}
```

The profile's scans read the assembly that includes it, not the profile's own. A scan in a profile may find nothing without a warning, since an application may not use every part of a shared profile. Every project that declares a registration method references the Lamina package itself; the generator does not flow through a project reference.

## Decorate at run time with a lambda

The runtime API decorates without generated code. It suits a decorator built from configuration, or a closed form the generator cannot see:

```csharp
services.Decorate<IOrderHandler>(inner => new TransactionalOrderHandler(inner));
services.Decorate<IOrderHandler>((inner, provider) =>
    new LoggingOrderHandler(inner, provider.GetRequiredService<ILogger<LoggingOrderHandler>>()));
services.DecorateKeyed<IPaymentProvider>(PaymentChannel.Card, (inner, _) => new RetryingPaymentProvider(inner));
bool decorated = services.TryDecorate<IClock>(inner => inner);
```

Overloads taking a `Type` decorate a service known only as a type. Given an open generic type, they decorate every closed registration of it:

```csharp
services.Decorate(typeof(IRepository<>), inner => inner switch
{
    IRepository<Order> orders => new CachingRepository<Order>(orders),
    _ => inner,
});
services.TryDecorateKeyed(typeof(IPaymentProvider), PaymentChannel.Card, (inner, _) => new RetryingPaymentProvider((IPaymentProvider)inner));
```

`Decorate` and `DecorateKeyed` throw a `DecorationException` when nothing is registered; the `Try` forms return false. These methods are in the `Lamina` namespace.

## Resolve a service without its decorators

A health check or an administrative path sometimes needs the service as registered, without caching or authorization around it:

```csharp
IOrderHandler plain = provider.GetRequiredUndecoratedService<IOrderHandler>();
IEnumerable<IOrderHandler> handlers = provider.GetUndecoratedServices<IOrderHandler>();
IPaymentProvider card = provider.GetRequiredUndecoratedKeyedService<IPaymentProvider>(PaymentChannel.Card);
```

Each returns the instance beneath every decorator, the same one the innermost decorator wraps, with its own lifetime. The list keeps registration order, and the required form returns the last registration, as `GetRequiredService` does. It works for attribute and lambda decoration alike. A service that was never decorated has no undecorated registrations, so the list is empty and the required form throws a `DecorationException`.

The lookup reads the registrations that decoration moved, and those stay in the collection when the service is removed afterwards. After `services.RemoveAll<IOrderHandler>()` on a decorated `IOrderHandler`, these methods still return the handlers that were removed. Remove or replace a service before decorating it.

## Inspect a decorated collection

Decoration moves each original registration to a private key. `IsDecoratedInner` marks those moved descriptors, which helps a test or a diagnostic dump of the collection tell them from the registrations that resolve:

```csharp
ServiceDescriptor[] moved = [.. services.Where(descriptor => descriptor.IsDecoratedInner())];
```

A moved registration is still a keyed registration in the container. Enumerating every key with `provider.GetKeyedServices<T>(KeyedService.AnyKey)` therefore returns the undecorated instance next to the decorated one, and returns it for a decorated service that was never keyed.
