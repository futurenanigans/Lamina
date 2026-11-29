using Microsoft.Extensions.DependencyInjection;
using ServiceScan.SourceGenerator;
using Lamina.Benchmarks.Handlers;

namespace Lamina.Benchmarks;

/// <summary>Each library's way of registering the 100 handlers of the fixture assembly as their closed
/// <c>IHandler&lt;TMessage&gt;</c> interfaces, transient, and of wrapping each in <c>WrappingHandler&lt;TMessage&gt;</c>.
/// ServiceScan has no decoration, and ZeroAlloc applies an open generic decorator only to open generic registrations,
/// so only Lamina and Scrutor decorate.</summary>
public static partial class Registrations
{
    [Scan(FromAssemblyOf = typeof(Handler001), AssignableTo = typeof(IHandler<>), As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddPlainWithLamina(this IServiceCollection services);

    [Scan(FromAssemblyOf = typeof(Handler001), AssignableTo = typeof(IHandler<>), As = RegisterAs.ImplementedInterfaces)]
    [Decorate(typeof(IHandler<>), typeof(WrappingHandler<>))]
    public static partial IServiceCollection AddDecoratedWithLamina(this IServiceCollection services);

    [GenerateServiceRegistrations(FromAssemblyOf = typeof(Handler001), AssignableTo = typeof(IHandler<>), AsImplementedInterfaces = true)]
    public static partial IServiceCollection AddPlainWithServiceScan(this IServiceCollection services);

    public static IServiceCollection AddPlainWithScrutor(this IServiceCollection services) =>
        services.Scan(scan => scan
            .FromAssemblyOf<Handler001>()
            .AddClasses(classes => classes.AssignableTo(typeof(IHandler<>)))
            .AsImplementedInterfaces()
            .WithTransientLifetime());

    public static IServiceCollection AddDecoratedWithScrutor(this IServiceCollection services) =>
        services
            .Scan(scan => scan
                .FromAssemblyOf<Handler001>()
                .AddClasses(classes => classes.AssignableTo(typeof(IHandler<>)))
                .AsImplementedInterfaces()
                .WithTransientLifetime())
            .Decorate(typeof(IHandler<>), typeof(WrappingHandler<>));

    public static IServiceCollection AddPlainWithZeroAlloc(this IServiceCollection services) =>
        services.AddLaminaBenchmarksHandlersServices();
}
