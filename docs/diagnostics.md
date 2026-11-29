# Diagnostics

Every diagnostic is reported at the attribute that caused it, or at the method name when the method itself is at fault. LAM001 and LAM019 leave the method without an implementation. After any other error the rest of the method is still generated, in most cases without the rule the error is reported on; the build fails either way. Warnings leave the method generated. With `TreatWarningsAsErrors` on, the warnings fail the build as well.

## LAM001: invalid registration method

The generator can only implement a `partial` method definition that has no body, is not generic, returns `void` or `IServiceCollection`, takes exactly one `IServiceCollection` parameter and has no `out` parameter. The message names the first of these the method breaks. A method with Lamina attributes but no `partial` keyword is reported too, because otherwise its attributes would do nothing.

Fix the signature as the message says. Extra parameters other than `out` are allowed and passed through unused.

## LAM002: decorator does not implement the service

A decorator is returned in place of the service, so it has to implement it. For an open generic service, the decorator has to implement the same open generic.

Implement the service on the decorator, or name the service it does implement.

## LAM003: decorator takes no decorated service

No accessible constructor takes the service exactly once, so there is nothing to pass the inner instance to. A constructor taking it twice is as unusable as one taking it never.

Add a constructor parameter of the service type. When any constructor is marked `[ActivatorUtilitiesConstructor]`, only the marked ones are considered.

## LAM004: ambiguous decorator constructor

Two constructors that take the service tie for the most parameters, or more than one is marked `[ActivatorUtilitiesConstructor]`. `ActivatorUtilities` would fail the same way at run time.

Mark exactly one constructor with `[ActivatorUtilitiesConstructor]`.

## LAM005: decorator type parameters cannot be inferred

An open generic decorator is closed by reading its type parameters off the closed service. That works only when each type parameter appears on its own as a type argument of the service it implements, as in `Logging<T> : IHandler<T>`. `Logging<T> : IHandler<List<T>>` or a type parameter missing from the service cannot be closed.

Give the decorator exactly the service's type parameters.

## LAM006: closed decorator for an open generic service

`[Decorate(typeof(IHandler<>), typeof(Logging<int>))]` cannot decorate every closed `IHandler<T>`.

Pass the open definition, `typeof(Logging<>)`, or decorate the closed service `typeof(IHandler<int>)`.

## LAM007: type not accessible to generated code

The generated code lives in the method's type and has to name every service, decorator and `WhenRegistered` type. An `internal` type from another assembly, usually a decorator in an `[Include]`d profile, cannot be named there.

Make the type public, or declare the registration method in the assembly that owns it.

## LAM008: include cycle

A profile includes itself, directly or through other profiles.

Remove one `[Include]` from the cycle.

## LAM009: no closed service type to decorate

`[Decorate]` or `[DecorateChain]` on an open generic service needs the closed forms at compile time. No type in the compilation or a scanned assembly implements one, so the method throws `DecorationException` when it runs.

Scan the assembly that holds the implementations, decorate the closed service explicitly in a registration method of its own, or use `[TryDecorate]` or `[TryDecorateChain]` if there may be nothing to decorate.

## LAM010: unsupported decorator constructor parameter

Generated code cannot supply a `ref`, `in` or `out` parameter, gives decorators no `[ServiceKey]`, and needs `[FromKeyedServices]` to name its key.

Remove the modifier or the attribute, or give `[FromKeyedServices]` a key.

## LAM011: implementation cannot be registered as the service type

A class named by `AsTypes` or `[Service]` does not implement that service type, or it is an open generic class the container cannot close as that service, such as `Repository<T> : IRepository<string>`.

Register the class as a type it implements, or narrow the scan so the class is not selected.

## LAM012: unsupported attribute value

Service keys are written into generated code as constants, so an array cannot be one.

Use a constant of a primitive type, string, enum or `Type`.

## LAM013: decoration order is not explicit

Two attributes decorate the same service under the same key, or an open generic service and one of its closed forms. Attribute order is not specified for attributes read from another assembly, so their relative order would be an accident.

List the decorators in one `[DecorateChain]`, outermost first.

## LAM014: decorator chain is empty or has a null decorator

`[DecorateChain]` or `[TryDecorateChain]` lists no decorators, or one of them is `null`.

List at least one decorator type.

## LAM015: scan registers nothing

A `[Scan]` declared on the method registered no service and passed no class to a handler. Usually no class passes its filters, because of a mistyped filter or a missing `FromAssemblyOf`. It is also reported when every class that passes is left out, for example as a decorator of the service, as obsolete as an error, or for carrying no `[Service]` under `RegisterAs.Attributes`. A scan read from an `[Include]`d profile is exempt, because a shared profile can apply to applications without the classes it looks for.

Check the filters and the scanned assembly, or remove the scan.

## LAM016: decorator resolves itself

A decorator constructor takes the decorated service as `IEnumerable<T>`, `Lazy<T>` or `Func<T>`. Resolving that returns the decorated registrations, which are the decorator itself, so construction recurses or the decorator calls itself.

Take the inner service as a plain parameter. A decorator that needs the other implementations should depend on a different service type.

## LAM017: scanned class resolves itself

A scanned class is registered as a service that its constructor takes as `IEnumerable<T>`, `Lazy<T>` or `Func<T>`, which is the shape of a composite. The container then resolves the class while constructing it and reports a circular dependency.

Exclude the composite from the scan with `NotTypeNameFilter` or `NotAssignableTo` and register it under its own service type, or register it as itself only.

## LAM022: scanned class left out as a decorator

A scan does not register a class as a service that one of its public constructors takes. Registered that way, the container would pass the class itself to that constructor and report a circular dependency, or pass it another implementation and decorate that one by accident. For a decorator that is the intended result. This class is named by no decoration attribute that a registration method of the project reads, so it may be a composite, or a class with a copy constructor, that was meant to be registered.

If it is a decorator, apply it with `[Decorate]`, `[TryDecorate]` or a chain. Otherwise exclude it from the scan with `NotTypeNameFilter` or `NotAssignableTo` and register it with an ordinary call such as `services.AddScoped<IService, Composite>()`. A decorator applied only by a runtime lambda, or by a registration method in another project, is reported as well; exclude it from the scan the same way.

## LAM018: decorator parameter is unlikely to be a registered service

Generated code resolves every decorator parameter from the container. A primitive, string, enum or `CancellationToken` with no default value is rarely registered, so resolution fails at run time.

Give the parameter a default value, resolve it by key with `[FromKeyedServices]`, or wrap the value in an options type.

## LAM019: IServiceCollection cannot be resolved

`Microsoft.Extensions.DependencyInjection.IServiceCollection` is missing from the references, or two referenced assemblies define it, so the method's signature cannot be checked.

Reference `Microsoft.Extensions.DependencyInjection.Abstractions` once, and remove the assembly that defines a second copy of the type.

## LAM020: invalid scan handler

A scan's `Handler` must name a static void method on the type that declares the scan, with one type parameter and one `IServiceCollection` parameter, accessible from the registration method's type. The handler replaces registration, so it cannot be combined with `As`, `AsTypes`, `NotAsInterfaces`, `Lifetime`, `ServiceKey` or `Strategy`. The message says which of these requirements the handler breaks.

Give the method that shape, or remove the registration options and decide them in the handler.

## LAM021: open generic nested in a generic type

`[Decorate(typeof(Outer<>.IService), typeof(Outer<>.Deco))]` names types whose type parameter belongs to the containing `Outer<T>`. An open generic decorator is closed from the service's own type arguments, and a type nested in a generic type has none of its own to read.

Declare the service and the decorator as top-level generic types, such as `IService<T>` and `Deco<T>`, or decorate a closed form: `typeof(Outer<int>.IService)` with `typeof(Outer<int>.Deco)`.
