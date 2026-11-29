using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Tests.Platform;

/// <summary>The handler registrations and pipeline order an application takes with <c>[Include]</c>.</summary>
/// <remarks>Scans run in the including assembly, not this one. Each chain lists its decorators outermost first.</remarks>
[Scan(AssignableTo = typeof(IQueryHandler<,>), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
[Scan(AssignableTo = typeof(ICommandHandler<,>), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
[Scan(AssignableTo = typeof(ICommandHandler<>), As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
[TryDecorateChain(
    typeof(IQueryHandler<,>),
    typeof(ValidationQueryDecorator<,>),
    typeof(AuthorizationQueryDecorator<,>),
    typeof(CachingQueryDecorator<,>))]
[TryDecorateChain(
    typeof(ICommandHandler<,>),
    typeof(ValidationCommandDecorator<,>),
    typeof(TransactionalCommandDecorator<,>))]
[TryDecorateChain(typeof(ICommandHandler<>), typeof(ValidationCommandDecorator<>))]
public static class HandlerPipeline;
