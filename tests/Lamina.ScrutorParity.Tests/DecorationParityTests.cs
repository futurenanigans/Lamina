using Microsoft.Extensions.DependencyInjection;
using Scrutor;
using Lamina.ScrutorParity.Tests.HandlerDecorators;
using Lamina.ScrutorParity.Tests.Handlers;
using Xunit;

namespace Lamina.ScrutorParity.Tests;

public class DecorationParityTests
{
    public static TheoryData<ServiceLifetime, RegistrationKind, int> RegistrationShapes
    {
        get
        {
            var data = new TheoryData<ServiceLifetime, RegistrationKind, int>();
            foreach (ServiceLifetime lifetime in Enum.GetValues<ServiceLifetime>())
            {
                foreach (RegistrationKind kind in Enum.GetValues<RegistrationKind>())
                {
                    if (kind == RegistrationKind.ByInstance && lifetime != ServiceLifetime.Singleton)
                    {
                        continue;
                    }

                    data.Add(lifetime, kind, 1);
                    data.Add(lifetime, kind, 3);
                }
            }

            return data;
        }
    }

    public static TheoryData<ServiceLifetime> Lifetimes => new(Enum.GetValues<ServiceLifetime>());

    public static TheoryData<bool, bool> UnmatchedDecorations => new()
    {
        { false, false },
        { false, true },
        { true, false },
        { true, true },
    };

    [Theory]
    [MemberData(nameof(RegistrationShapes))]
    public void DecoratorResolvesLikeScrutor(ServiceLifetime lifetime, RegistrationKind kind, int entries)
    {
        string? serviceKey = kind == RegistrationKind.KeyedByType ? WidgetKeys.Blue : null;

        IServiceCollection scrutor = WidgetRegistrations.Create(lifetime, kind, entries);
        ScrutorDecorate<OuterWidget>(scrutor, serviceKey);
        IServiceCollection lamina = WidgetRegistrations.Create(lifetime, kind, entries);
        if (serviceKey is null)
        {
            lamina.AddOuter();
        }
        else
        {
            lamina.AddKeyedOuter();
        }

        Observation expected = Observation.Of(scrutor, typeof(IWidget), serviceKey, WidgetProbes.For(serviceKey));
        Observation actual = Observation.Of(lamina, typeof(IWidget), serviceKey, WidgetProbes.For(serviceKey));

        Observation.AssertParity(expected, actual);
        Assert.All(
            actual.Links.Where(link => link.Depth == 0 && !link.Probe.StartsWith("unkeyed", StringComparison.Ordinal)),
            link => Assert.Equal(typeof(OuterWidget), link.Type));
    }

    [Theory]
    [MemberData(nameof(Lifetimes))]
    public void DecoratorAddedByALaterCallWrapsOutermostLikeScrutor(ServiceLifetime lifetime)
    {
        IServiceCollection scrutor = WidgetRegistrations.Create(lifetime, RegistrationKind.ByType, 3);
        scrutor.Decorate<IWidget, MiddleWidget>();
        scrutor.Decorate<IWidget, OuterWidget>();
        IServiceCollection lamina = WidgetRegistrations.Create(lifetime, RegistrationKind.ByType, 3);
        lamina.AddMiddle().AddOuter();

        Observation expected = Observation.Of(scrutor, typeof(IWidget), null, WidgetProbes.For(null));
        Observation actual = Observation.Of(lamina, typeof(IWidget), null, WidgetProbes.For(null));

        Observation.AssertParity(expected, actual);
        Assert.Equal(
            [typeof(OuterWidget), typeof(MiddleWidget), typeof(WidgetA)],
            actual.Links.Where(link => link.Probe == "all" && link.Entry == 0).Select(link => link.Type));
    }

    [Theory]
    [MemberData(nameof(UnmatchedDecorations))]
    public void DecorateThrowsLikeScrutorWhenNoRegistrationMatches(bool keyed, bool otherRegistration)
    {
        IServiceCollection scrutor = Unmatched(keyed, otherRegistration);
        IServiceCollection lamina = Unmatched(keyed, otherRegistration);

        Exception? scrutorFailure = Record.Exception(() => ScrutorDecorate<OuterWidget>(scrutor, keyed ? WidgetKeys.Blue : null));
        Exception? laminaFailure = Record.Exception(() => _ = keyed ? lamina.AddKeyedOuter() : lamina.AddOuter());

        Assert.IsType<Scrutor.DecorationException>(scrutorFailure);
        Assert.IsType<Lamina.DecorationException>(laminaFailure);
    }

    [Theory]
    [MemberData(nameof(UnmatchedDecorations))]
    public void TryDecorateLeavesTheCollectionAloneLikeScrutorWhenNoRegistrationMatches(bool keyed, bool otherRegistration)
    {
        IServiceCollection scrutor = Unmatched(keyed, otherRegistration);
        ServiceDescriptor[] scrutorBefore = [.. scrutor];
        IServiceCollection lamina = Unmatched(keyed, otherRegistration);
        ServiceDescriptor[] laminaBefore = [.. lamina];

        bool scrutorDecorated = keyed
            ? scrutor.TryDecorate(new KeyedTypeDecoration(typeof(IWidget), WidgetKeys.Blue, typeof(OuterWidget)))
            : scrutor.TryDecorate<IWidget, OuterWidget>();
        _ = keyed ? lamina.TryAddKeyedOuter() : lamina.TryAddOuter();

        Assert.False(scrutorDecorated);
        Assert.Equal(scrutorBefore, scrutor);
        Assert.Equal(laminaBefore, lamina);
        Observation.AssertParity(
            Observation.Of(scrutor, typeof(IWidget), null, WidgetProbes.Enumerations),
            Observation.Of(lamina, typeof(IWidget), null, WidgetProbes.Enumerations));
    }

    [Fact]
    public void OpenGenericDecoratorsWrapScannedClosedFormsAndSkipConstraintViolationsLikeScrutor()
    {
        IServiceCollection scrutor = new ServiceCollection();
        scrutor.Scan(scan => scan
            .FromAssemblyOf<OrderHandler>()
            .AddClasses(classes => classes.AssignableTo(typeof(IHandler<>)).InExactNamespaceOf<OrderHandler>())
            .AsImplementedInterfaces()
            .WithScopedLifetime());
        scrutor.Decorate(typeof(IHandler<>), typeof(LoggingHandler<>));
        scrutor.Decorate(typeof(IHandler<>), typeof(StructHandler<>));
        IServiceCollection lamina = new ServiceCollection();
        lamina.AddLoggedHandlers().AddStructHandling();

        Probe[] probes =
        [
            new Probe("orders", provider => provider.GetServices<IHandler<Order>>()),
            new Probe("prices", provider => provider.GetServices<IHandler<int>>()),
        ];
        Observation expected = Observation.Of(scrutor, typeof(IHandler<int>), null, probes);
        Observation actual = Observation.Of(lamina, typeof(IHandler<int>), null, probes);

        Observation.AssertParity(expected, actual);
        Assert.Equal(
            [typeof(LoggingHandler<Order>), typeof(OrderHandler)],
            actual.Links.Where(link => link.Probe == "orders").Select(link => link.Type));
        Assert.Equal(
            [typeof(StructHandler<int>), typeof(LoggingHandler<int>), typeof(PriceHandler)],
            actual.Links.Where(link => link.Probe == "prices").Select(link => link.Type));
    }

    [Theory]
    [MemberData(nameof(Lifetimes))]
    public void TypeLambdaDecoratesEachClosedFormOfAnOpenGenericLikeScrutor(ServiceLifetime lifetime)
    {
        IServiceCollection scrutor = Handlers(lifetime);
        ServiceCollectionExtensions.Decorate(scrutor, typeof(IHandler<>), (inner, _) => WithLogging(inner));
        IServiceCollection lamina = Handlers(lifetime);
        LaminaServiceCollectionExtensions.Decorate(lamina, typeof(IHandler<>), (inner, _) => WithLogging(inner));

        Probe[] probes =
        [
            new Probe("orders", provider => provider.GetServices<IHandler<Order>>()),
            new Probe("prices", provider => provider.GetServices<IHandler<int>>()),
        ];
        Observation expected = Observation.Of(scrutor, typeof(IHandler<int>), null, probes);
        Observation actual = Observation.Of(lamina, typeof(IHandler<int>), null, probes);

        Observation.AssertParity(expected, actual);
        Assert.Equal(
            [typeof(LoggingHandler<Order>), typeof(OrderHandler), typeof(LoggingHandler<int>), typeof(PriceHandler)],
            actual.Links.Select(link => link.Type));
    }

    private static IServiceCollection Handlers(ServiceLifetime lifetime)
    {
        IServiceCollection services = new ServiceCollection();
        services.Add(new ServiceDescriptor(typeof(IHandler<Order>), typeof(OrderHandler), lifetime));
        services.Add(new ServiceDescriptor(typeof(IHandler<int>), typeof(PriceHandler), lifetime));
        return services;
    }

    private static object WithLogging(object inner) => inner switch
    {
        IHandler<Order> orders => new LoggingHandler<Order>(orders),
        IHandler<int> prices => new LoggingHandler<int>(prices),
        _ => inner,
    };

    private static void ScrutorDecorate<TDecorator>(IServiceCollection services, string? serviceKey)
        where TDecorator : IWidget
    {
        if (serviceKey is null)
        {
            services.Decorate<IWidget, TDecorator>();
        }
        else
        {
            services.Decorate(new KeyedTypeDecoration(typeof(IWidget), serviceKey, typeof(TDecorator)));
        }
    }

    private static IServiceCollection Unmatched(bool keyed, bool otherRegistration)
    {
        IServiceCollection services = new ServiceCollection();
        if (otherRegistration)
        {
            services.Add(new ServiceDescriptor(typeof(IWidget), keyed ? null : WidgetKeys.Red, typeof(WidgetA), ServiceLifetime.Transient));
        }

        return services;
    }
}
