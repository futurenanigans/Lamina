using Microsoft.Extensions.DependencyInjection;
using Lamina.Tests.Scanning.Clocks;
using Lamina.Tests.Scanning.Couriers;
using Lamina.Tests.Scanning.Generic;
using Lamina.Tests.Scanning.Greeting;
using Lamina.Tests.Scanning.Handlers;
using Lamina.Tests.Scanning.Mail;
using Lamina.Tests.Scanning.Mailbox;
using Lamina.Tests.Scanning.Plugins;
using Lamina.Tests.Scanning.Reports;
using Xunit;
using AnnotatedAlarm = Lamina.Tests.Scanning.Annotated.IAlarm;
using AnnotatedClock = Lamina.Tests.Scanning.Annotated.AnnotatedClock;
using AnnotatedStore = Lamina.Tests.Scanning.Annotated.AnnotatedStore;
using CachedStore = Lamina.Tests.Scanning.Annotated.CachedStore<int>;
using EntityStore = Lamina.Tests.Scanning.Annotated.EntityStore<int>;
using IAnnotatedClock = Lamina.Tests.Scanning.Annotated.IClock;
using PlatformClock = Lamina.Tests.Platform.Clock;
using StoreBase = Lamina.Tests.Scanning.Annotated.StoreBase;

namespace Lamina.Tests.Scanning;

public static partial class ScanRegistrations
{
    [Scan(InExactNamespacesOf = new[] { typeof(IClock) }, As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
    public static partial IServiceCollection AddClocks(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IClock) }, As = RegisterAs.ImplementedInterfaces, PublicOnly = true)]
    public static partial IServiceCollection AddPublicClocks(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IClock) }, NotAssignableTo = typeof(IAlarm), As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddClocksThatAreNotAlarms(this IServiceCollection services);

    [Scan(InExactNamespaces = new[] { "Lamina.Tests.Scanning.Mail" }, As = RegisterAs.SelfWithInterfaces, Lifetime = ServiceLifetime.Scoped)]
    public static partial IServiceCollection AddMailerWithInterfaces(this IServiceCollection services);

    [Scan(InExactNamespaces = new[] { "Lamina.Tests.Scanning.Mail" }, As = RegisterAs.SelfWithInterfaces, Lifetime = ServiceLifetime.Scoped, ServiceKey = "mail")]
    public static partial IServiceCollection AddKeyedMailerWithInterfaces(this IServiceCollection services);

    [Scan(InNamespaces = new[] { "Lamina.Tests.Scanning.Mail" })]
    public static partial IServiceCollection AddMailNamespace(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IClock), typeof(IMailer) }, As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddClocksAndMailerInExactNamespaces(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(IClock), typeof(IMailer) }, As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddClocksAndMailerInNamespaces(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(IMailer) }, As = RegisterAs.MatchingInterface)]
    public static partial IServiceCollection AddMatchingMailer(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(ICourier) }, As = RegisterAs.MatchingInterface)]
    public static partial IServiceCollection AddMatchingCouriers(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IGreeter) }, As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddGreeters(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IMailer) })]
    public static partial IServiceCollection AddMailerAsSelf(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer))]
    public static partial IServiceCollection AddMailerAsAssignableTo(this IServiceCollection services);

    [Scan(AssignableTo = typeof(HandlerBase))]
    public static partial IServiceCollection AddHandlersAsAssignableTo(this IServiceCollection services);

    [Scan(AssignableToAny = new[] { typeof(IMailer), typeof(IPlugin) }, As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddMailerAndPlugins(this IServiceCollection services);

    [Scan(AssignableToAny = new[] { typeof(IMailer), typeof(IPlugin) })]
    public static partial IServiceCollection AddMailerAndPluginsAsTheirTargets(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer), ServiceKey = "mail")]
    public static partial IServiceCollection AddKeyedMailer(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer), Strategy = RegistrationStrategy.Skip)]
    public static partial IServiceCollection AddMailerUnlessRegistered(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer), Strategy = RegistrationStrategy.Throw)]
    public static partial IServiceCollection AddMailerOrThrow(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer), Strategy = RegistrationStrategy.ReplaceServiceType)]
    public static partial IServiceCollection AddMailerReplacing(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer), Strategy = RegistrationStrategy.ReplaceImplementationType)]
    public static partial IServiceCollection AddMailerReplacingImplementation(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IMailer), Strategy = RegistrationStrategy.ReplaceAll)]
    public static partial IServiceCollection AddMailerReplacingAll(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IMailer) }, As = RegisterAs.SelfWithInterfaces, Strategy = RegistrationStrategy.ReplaceImplementationType)]
    public static partial IServiceCollection AddMailerWithInterfacesReplacingImplementation(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IMailer) }, As = RegisterAs.SelfWithInterfaces, Strategy = RegistrationStrategy.ReplaceAll)]
    public static partial IServiceCollection AddMailerWithInterfacesReplacingAll(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IPlugin), WithAttribute = typeof(PluginAttribute), NotTypeNameFilter = "*Shim")]
    public static partial IServiceCollection AddMarkedPlugins(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IPlugin), WithoutAttribute = typeof(PluginAttribute))]
    public static partial IServiceCollection AddUnmarkedPlugins(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IDocument), WithAttribute = typeof(DraftAttribute))]
    public static partial IServiceCollection AddDraftReports(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IDocument), WithoutAttribute = typeof(DraftAttribute))]
    public static partial IServiceCollection AddReportsThatAreNotDrafts(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IDocument), WithAttribute = typeof(ProvisionalAttribute))]
    public static partial IServiceCollection AddProvisionalReports(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IDocument), WithAttribute = typeof(AuditedAttribute))]
    public static partial IServiceCollection AddAuditedReports(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IDocument), WithoutAttribute = typeof(AuditedAttribute))]
    public static partial IServiceCollection AddUnauditedReports(this IServiceCollection services);

    [Scan(TypeNameFilter = "Lamina.Tests.Scanning.Plugins.*Plugin,*.LegacyPlugin*", AsTypes = new[] { typeof(IPlugin) })]
    public static partial IServiceCollection AddPluginsByName(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(IRepository<>) }, As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddRepositories(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IRepository<>))]
    public static partial IServiceCollection AddRepositoriesAsAssignableTo(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IRepository<Order>))]
    public static partial IServiceCollection AddOrderRepositories(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(AnnotatedClock) }, As = RegisterAs.Attributes)]
    public static partial IServiceCollection AddAnnotated(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(Inherited.JobBase) }, As = RegisterAs.Attributes)]
    public static partial IServiceCollection AddInheritedJobs(this IServiceCollection services);

    [Scan(FromAssemblyOf = typeof(PlatformClock), TypeNameFilter = "*Clock")]
    public static partial IServiceCollection AddClocksFromAssemblyOfPlatform(this IServiceCollection services);

    [Scan(AssemblyNameFilter = "Lamina.Tests.Plat*", TypeNameFilter = "*Clock")]
    public static partial IServiceCollection AddClocksFromAssembliesNamedLikePlatform(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IClock) }, Handler = nameof(AddAlarm))]
    public static partial IServiceCollection AddAlarmsThroughHandler(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(IRepository<>) }, Handler = nameof(AddRepository))]
    public static partial IServiceCollection AddRepositoriesThroughHandler(this IServiceCollection services);

    [Scan(InExactNamespacesOf = new[] { typeof(IClock) }, As = RegisterAs.ImplementedInterfaces, NotAsInterfaces = new[] { typeof(IAlarm) })]
    public static partial IServiceCollection AddClocksWithoutAlarms(this IServiceCollection services);

    [Scan(InNamespacesOf = new[] { typeof(IRepository<>) }, As = RegisterAs.SelfWithInterfaces, NotAsInterfaces = new[] { typeof(IRepository<>) })]
    public static partial IServiceCollection AddGenericClassesWithoutRepositories(this IServiceCollection services);

    [Scan(FromTypes = new[] { typeof(SystemClock), typeof(AbstractClock), typeof(Mailer) }, As = RegisterAs.ImplementedInterfaces)]
    public static partial IServiceCollection AddListedTypes(this IServiceCollection services);

    [Scan(FromAssemblyDependenciesOf = typeof(PlatformClock), TypeNameFilter = "*Clock,Lamina.DecorationException")]
    public static partial IServiceCollection AddFromPlatformAndItsDependencies(this IServiceCollection services);

    private static void AddAlarm<T>(IServiceCollection services)
        where T : class, IAlarm => services.AddSingleton<IAlarm, T>();

    private static void AddRepository<T>(IServiceCollection services)
        where T : class => services.AddScoped<T>();
}

public class ScanTests
{
    [Fact]
    public void ImplementedInterfacesRegistersConcreteClassesAndSkipsDisposable()
    {
        Assert.Equal(
            [
                (typeof(IClock), typeof(InternalClock), ServiceLifetime.Scoped),
                (typeof(IClock), typeof(SystemClock), ServiceLifetime.Scoped),
                (typeof(IAlarm), typeof(SystemClock), ServiceLifetime.Scoped),
            ],
            Registered(new ServiceCollection().AddClocks()));
    }

    [Fact]
    public void PublicOnlyLeavesInternalClassesOut()
    {
        Assert.Equal(
            [
                (typeof(IClock), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IAlarm), typeof(SystemClock), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddPublicClocks()));
    }

    [Fact]
    public void NotAssignableToLeavesAssignableClassesOut()
    {
        Assert.Equal(
            [(typeof(IClock), typeof(InternalClock), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddClocksThatAreNotAlarms()));
    }

    [Fact]
    public void SelfWithInterfacesSharesOneInstance()
    {
        using ServiceProvider provider = new ServiceCollection().AddMailerWithInterfaces().BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        Mailer mailer = scope.ServiceProvider.GetRequiredService<Mailer>();

        Assert.Same(mailer, scope.ServiceProvider.GetRequiredService<IMailer>());
        Assert.Same(mailer, scope.ServiceProvider.GetRequiredService<ITransport>());
    }

    [Fact]
    public void KeyedSelfWithInterfacesSharesOneKeyedInstance()
    {
        using ServiceProvider provider = new ServiceCollection().AddKeyedMailerWithInterfaces().BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();

        Mailer mailer = scope.ServiceProvider.GetRequiredKeyedService<Mailer>("mail");

        Assert.Same(mailer, scope.ServiceProvider.GetRequiredKeyedService<IMailer>("mail"));
        Assert.Same(mailer, scope.ServiceProvider.GetRequiredKeyedService<ITransport>("mail"));
        Assert.Null(scope.ServiceProvider.GetService<IMailer>());
    }

    [Fact]
    public void NamespaceFilterLeavesOutSiblingNamespacesSharingAPrefix()
    {
        Assert.Equal(
            [(typeof(Mailer), typeof(Mailer), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMailNamespace()));
    }

    [Fact]
    public void ExactNamespaceFilterAdmitsTypesFromAnyListedNamespace()
    {
        Assert.Equal(
            [
                (typeof(IClock), typeof(InternalClock), ServiceLifetime.Transient),
                (typeof(IClock), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IAlarm), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient),
                (typeof(ITransport), typeof(Mailer), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddClocksAndMailerInExactNamespaces()));
    }

    [Fact]
    public void NamespaceFilterAdmitsTypesFromAnyListedNamespace()
    {
        Assert.Equal(
            [
                (typeof(IClock), typeof(InternalClock), ServiceLifetime.Transient),
                (typeof(IClock), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IAlarm), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient),
                (typeof(ITransport), typeof(Mailer), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddClocksAndMailerInNamespaces()));
    }

    [Fact]
    public void MatchingInterfaceRegistersOnlyTheInterfaceNamedAfterTheClass()
    {
        Assert.Equal(
            [(typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMatchingMailer()));
    }

    [Fact]
    public void MatchingInterfaceIgnoresOtherInterfacesListedFirstAndClassesWithoutOne()
    {
        Assert.Equal(
            [(typeof(ICourier), typeof(Courier), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMatchingCouriers()));
    }

    [Fact]
    public void ImplementedInterfacesLeavesOutEnumerableAndDisposableInterfaces()
    {
        Assert.Equal(
            [(typeof(IGreeter), typeof(Roster), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddGreeters()));
    }

    [Fact]
    public void DefaultRegistersAsTheAssignableToType()
    {
        Assert.Equal(
            [(typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMailerAsAssignableTo()));
    }

    [Fact]
    public void AssignableToABaseClassRegistersDirectAndIndirectSubclassesAsTheBase()
    {
        Assert.Equal(
            [
                (typeof(HandlerBase), typeof(OrderHandler), ServiceLifetime.Transient),
                (typeof(HandlerBase), typeof(RushOrderHandler), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddHandlersAsAssignableTo()));
    }

    [Fact]
    public void DefaultWithoutAssignableToRegistersEachClassAsItself()
    {
        Assert.Equal(
            [(typeof(Mailer), typeof(Mailer), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMailerAsSelf()));
    }

    [Fact]
    public void AssignableToAnyRegistersClassesMatchingAnyOneTarget()
    {
        using ServiceProvider provider = new ServiceCollection().AddMailerAndPlugins().BuildServiceProvider();

        Assert.IsType<Mailer>(provider.GetRequiredService<IMailer>());
        Assert.Equal(
            [typeof(AuditPlugin), typeof(LegacyPluginShim), typeof(TracePlugin)],
            provider.GetServices<IPlugin>().Select(plugin => plugin.GetType()));
    }

    [Fact]
    public void DefaultWithAssignableToAnyRegistersEachClassAsOnlyTheTargetsItImplements()
    {
        List<(Type, Type?, ServiceLifetime)> registered = Registered(new ServiceCollection().AddMailerAndPluginsAsTheirTargets());

        Assert.Equal(
            [
                (typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient),
                (typeof(IPlugin), typeof(AuditPlugin), ServiceLifetime.Transient),
                (typeof(IPlugin), typeof(LegacyPluginShim), ServiceLifetime.Transient),
                (typeof(IPlugin), typeof(TracePlugin), ServiceLifetime.Transient),
            ],
            registered);
    }

    [Fact]
    public void ServiceKeyRegistersKeyedServices()
    {
        using ServiceProvider provider = new ServiceCollection().AddKeyedMailer().BuildServiceProvider();

        Assert.Null(provider.GetService<IMailer>());
        Assert.IsType<Mailer>(provider.GetRequiredKeyedService<IMailer>("mail"));
    }

    [Fact]
    public void SkipStrategyKeepsAnExistingRegistration()
    {
        var existing = new Mailer();
        var services = new ServiceCollection();
        services.AddSingleton<IMailer>(existing);

        services.AddMailerUnlessRegistered();

        Assert.Same(existing, Assert.Single(services).ImplementationInstance);
    }

    [Fact]
    public void SkipStrategyRegistersIntoAnEmptyCollection()
    {
        Assert.Equal(
            [(typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMailerUnlessRegistered()));
    }

    [Fact]
    public void ThrowStrategyRejectsADuplicate()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMailer>(new Mailer());

        Assert.Throws<DuplicateServiceRegistrationException>(() => services.AddMailerOrThrow());
    }

    [Fact]
    public void ThrowStrategyRegistersIntoAnEmptyCollection()
    {
        Assert.Equal(
            [(typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddMailerOrThrow()));
    }

    [Fact]
    public void ThrowStrategyIgnoresAnotherServiceType()
    {
        var transport = new Mailer();
        var services = new ServiceCollection();
        services.AddSingleton<ITransport>(transport);

        services.AddMailerOrThrow();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Same(transport, provider.GetRequiredService<ITransport>());
        Assert.IsType<Mailer>(provider.GetRequiredService<IMailer>());
    }

    [Fact]
    public void ThrowStrategyIgnoresTheSameServiceTypeUnderAnotherKey()
    {
        var keyed = new Mailer();
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IMailer>("other", keyed);

        services.AddMailerOrThrow();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Same(keyed, provider.GetRequiredKeyedService<IMailer>("other"));
        Assert.NotSame(keyed, Assert.IsType<Mailer>(provider.GetRequiredService<IMailer>()));
    }

    [Fact]
    public void ReplaceStrategyRemovesTheExistingRegistration()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMailer>(new Mailer());

        services.AddMailerReplacing();

        Assert.Equal(typeof(Mailer), Assert.Single(services).ImplementationType);
    }

    [Fact]
    public void DerivedClassAddsToTheServicesItsBaseClassesDeclareAndReplacesTheOnesItRepeats()
    {
        IServiceCollection services = new ServiceCollection().AddInheritedJobs();

        Assert.Equal(
            [
                (typeof(Inherited.AuditedJob), typeof(Inherited.IAudit), ServiceLifetime.Transient),
                (typeof(Inherited.AuditedJob), typeof(Inherited.IJob), ServiceLifetime.Singleton),
                (typeof(Inherited.DerivedScopedJob), typeof(Inherited.IJob), ServiceLifetime.Scoped),
                (typeof(Inherited.PlainJob), typeof(Inherited.IJob), ServiceLifetime.Singleton),
                (typeof(Inherited.ScopedJob), typeof(Inherited.IJob), ServiceLifetime.Scoped),
            ],
            RegisteredJobs(services).Where(registered => registered.Implementation != typeof(Inherited.RestoredJob)));
    }

    [Fact]
    public void NotServiceLeavesAClassOutAndHidesItsBaseClassesFromTheClassesDerivedFromIt()
    {
        IServiceCollection services = new ServiceCollection().AddInheritedJobs();

        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(Inherited.ManualJob));
        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(Inherited.DerivedManualJob));
        Assert.Equal(
            [(typeof(Inherited.RestoredJob), typeof(Inherited.IAudit), ServiceLifetime.Transient)],
            RegisteredJobs(services).Where(registered => registered.Implementation == typeof(Inherited.RestoredJob)));
    }

    [Fact]
    public void ReplaceServiceTypeKeepsARegistrationOfTheSameTypeUnderAnotherKey()
    {
        var keyed = new Mailer();
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IMailer>("other", keyed);
        services.AddSingleton<IMailer>(new Mailer());

        services.AddMailerReplacing();

        Assert.Equal(
            [(typeof(IMailer), (object?)"other", (Type?)null, (object?)keyed), (typeof(IMailer), null, typeof(Mailer), null)],
            Described(services));
    }

    [Fact]
    public void ReplaceServiceTypeRemovesADecoratedRegistrationWithItsDecorator()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMailer>(new Mailer());
        services.Decorate<IMailer>(inner => inner);

        services.AddMailerReplacing();

        Assert.Equal(
            [(typeof(IMailer), (object?)null, (Type?)typeof(Mailer), (object?)null)],
            Described(services).Where(described => described.Service == typeof(IMailer)));
    }

    [Fact]
    public void ReplaceImplementationTypeRemovesKeyedAndUnkeyedRegistrationsOfTheSameClass()
    {
        var instance = new Mailer();
        IServiceCollection services = WithMailerNeighbours(instance);

        services.AddMailerReplacingImplementation();

        Assert.Equal(
            [
                (typeof(IMailer), (object?)null, (Type?)null, (object?)instance),
                (typeof(IClock), null, typeof(SystemClock), null),
                (typeof(IMailer), null, typeof(Mailer), null),
            ],
            Described(services));
    }

    [Fact]
    public void ReplaceAllRemovesRegistrationsSharingTheServiceOrTheClass()
    {
        IServiceCollection services = WithMailerNeighbours(new Mailer());

        services.AddMailerReplacingAll();

        Assert.Equal(
            [
                (typeof(IClock), (object?)null, (Type?)typeof(SystemClock), (object?)null),
                (typeof(IMailer), null, typeof(Mailer), null),
            ],
            Described(services));
    }

    [Fact]
    public void ReplaceImplementationTypeKeepsFactoryAndInstanceRegistrationsWhenForwardingInterfaces()
    {
        IServiceCollection services = WithFactoryAndInstanceNeighbours();

        services.AddMailerWithInterfacesReplacingImplementation();

        Assert.Equal(
            [typeof(Inbox), typeof(IClock), typeof(Mailer), typeof(IMailer), typeof(ITransport)],
            services.Select(descriptor => descriptor.ServiceType));
    }

    [Fact]
    public void ReplaceAllKeepsFactoryAndInstanceRegistrationsWhenForwardingInterfaces()
    {
        IServiceCollection services = WithFactoryAndInstanceNeighbours();

        services.AddMailerWithInterfacesReplacingAll();

        Assert.Equal(
            [typeof(Inbox), typeof(IClock), typeof(Mailer), typeof(IMailer), typeof(ITransport)],
            services.Select(descriptor => descriptor.ServiceType));
    }

    [Fact]
    public void AttributeAndNameFiltersSelectTheirTypes()
    {
        Assert.Equal([typeof(AuditPlugin)], Implementations(new ServiceCollection().AddMarkedPlugins()));
        Assert.Equal([typeof(TracePlugin)], Implementations(new ServiceCollection().AddUnmarkedPlugins()));
        Assert.Equal(
            [typeof(AuditPlugin), typeof(LegacyPluginShim), typeof(TracePlugin)],
            Implementations(new ServiceCollection().AddPluginsByName()));
    }

    [Fact]
    public void AttributeDeclaredNotInheritedOnABaseClassDoesNotApplyToADerivedClass()
    {
        Assert.Equal([typeof(Report)], Implementations(new ServiceCollection().AddDraftReports()));
        Assert.Equal([typeof(Memo), typeof(QuarterlyReport)], Implementations(new ServiceCollection().AddReportsThatAreNotDrafts()));
    }

    [Fact]
    public void AttributeTakingNotInheritedFromItsBaseAttributeDoesNotApplyToADerivedClass()
    {
        Assert.Equal([typeof(Report)], Implementations(new ServiceCollection().AddProvisionalReports()));
    }

    [Fact]
    public void InheritedAttributeOnABaseClassAppliesToADerivedClass()
    {
        Assert.Equal([typeof(QuarterlyReport), typeof(Report)], Implementations(new ServiceCollection().AddAuditedReports()));
        Assert.Equal([typeof(Memo)], Implementations(new ServiceCollection().AddUnauditedReports()));
    }

    [Fact]
    public void OpenGenericClassRegistersAsOpenGenericService()
    {
        IServiceCollection services = new ServiceCollection().AddRepositories();

        Assert.Equal(
            [
                (typeof(IRepository<Invoice>), typeof(InvoiceRepository), ServiceLifetime.Transient),
                (typeof(IRepository<Order>), typeof(OrderRepository), ServiceLifetime.Transient),
                (typeof(IRepository<>), typeof(Repository<>), ServiceLifetime.Transient),
            ],
            Registered(services));

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        Assert.IsType<Repository<int>>(provider.GetRequiredService<IRepository<int>>());
    }

    [Fact]
    public void OpenGenericClassAssignableToOpenGenericServiceRegistersAsThatService()
    {
        using ServiceProvider provider = new ServiceCollection().AddRepositoriesAsAssignableTo().BuildServiceProvider();

        Assert.IsType<Repository<int>>(provider.GetRequiredService<IRepository<int>>());
    }

    [Fact]
    public void AssignableToAClosedGenericServiceRegistersOnlyThatConstruction()
    {
        Assert.Equal(
            [(typeof(IRepository<Order>), typeof(OrderRepository), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddOrderRepositories()));
    }

    [Fact]
    public void ServiceAttributesSetServiceTypeLifetimeAndKey()
    {
        var services = new ServiceCollection().AddAnnotated();

        Assert.Equal(
            [
                (typeof(IAnnotatedClock), typeof(AnnotatedClock), ServiceLifetime.Singleton, (object?)null),
                (typeof(AnnotatedAlarm), typeof(AnnotatedClock), ServiceLifetime.Scoped, "alarm"),
            ],
            services
                .Select(descriptor => (
                    descriptor.ServiceType,
                    Implementation: descriptor.IsKeyedService ? descriptor.KeyedImplementationType : descriptor.ImplementationType,
                    descriptor.Lifetime,
                    descriptor.ServiceKey))
                .Where(registration => registration.Implementation == typeof(AnnotatedClock)));
    }

    [Fact]
    public void ServiceAttributeWithoutServiceTypeRegistersClassAndBaseClassesExceptObject()
    {
        var services = new ServiceCollection().AddAnnotated();

        Assert.Equal(
            [
                (typeof(AnnotatedStore), typeof(AnnotatedStore), ServiceLifetime.Transient),
                (typeof(StoreBase), typeof(AnnotatedStore), ServiceLifetime.Transient),
            ],
            Registered(services).Where(registration => registration.Implementation == typeof(AnnotatedStore)));
    }

    [Fact]
    public void ServiceAttributeWithoutServiceTypeOnOpenGenericRegistersOnlyTheBasesItCanClose()
    {
        var services = new ServiceCollection().AddAnnotated();
        Type cachedStore = typeof(CachedStore).GetGenericTypeDefinition();

        Assert.Equal(
            [
                (cachedStore, cachedStore, ServiceLifetime.Transient),
                (typeof(EntityStore).GetGenericTypeDefinition(), cachedStore, ServiceLifetime.Transient),
            ],
            Registered(services).Where(registration => registration.Implementation == cachedStore));

        Assert.IsType<CachedStore>(services.BuildServiceProvider().GetRequiredService<EntityStore>());
    }

    [Fact]
    public void FromAssemblyOfScansThatAssemblyInsteadOfTheDeclaringOne()
    {
        Assert.Equal(
            [(typeof(PlatformClock), typeof(PlatformClock), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddClocksFromAssemblyOfPlatform()));
    }

    [Fact]
    public void AssemblyNameFilterScansMatchingReferencedAssembliesOnly()
    {
        Assert.Equal(
            [(typeof(PlatformClock), typeof(PlatformClock), ServiceLifetime.Transient)],
            Registered(new ServiceCollection().AddClocksFromAssembliesNamedLikePlatform()));
    }

    [Fact]
    public void HandlerReceivesOnlyClassesWithinItsConstraints()
    {
        Assert.Equal(
            [(typeof(IAlarm), typeof(SystemClock), ServiceLifetime.Singleton)],
            Registered(new ServiceCollection().AddAlarmsThroughHandler()));
    }

    [Fact]
    public void HandlerIsNotGivenOpenGenericClasses()
    {
        Assert.Equal(
            [typeof(Invoice), typeof(InvoiceRepository), typeof(Order), typeof(OrderRepository)],
            Implementations(new ServiceCollection().AddRepositoriesThroughHandler()));
    }

    [Fact]
    public void NotAsInterfacesLeavesThatInterfaceOut()
    {
        Assert.Equal(
            [
                (typeof(IClock), typeof(InternalClock), ServiceLifetime.Transient),
                (typeof(IClock), typeof(SystemClock), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddClocksWithoutAlarms()));
    }

    [Fact]
    public void ExcludingAnOpenGenericInterfaceLeavesOutEveryFormOfIt()
    {
        List<(Type Service, Type? Implementation, ServiceLifetime Lifetime)> registered =
            Registered(new ServiceCollection().AddGenericClassesWithoutRepositories());

        Assert.DoesNotContain(registered, registration => registration.Service.IsGenericType
            && registration.Service.GetGenericTypeDefinition() == typeof(IRepository<>));
        Assert.Contains((typeof(OrderRepository), typeof(OrderRepository), ServiceLifetime.Transient), registered);
        Assert.Contains((typeof(Repository<>), typeof(Repository<>), ServiceLifetime.Transient), registered);
    }

    [Fact]
    public void FromTypesScansOnlyTheListedClasses()
    {
        Assert.Equal(
            [
                (typeof(IClock), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IAlarm), typeof(SystemClock), ServiceLifetime.Transient),
                (typeof(IMailer), typeof(Mailer), ServiceLifetime.Transient),
                (typeof(ITransport), typeof(Mailer), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddListedTypes()));
    }

    [Fact]
    public void FromAssemblyDependenciesOfScansThatAssemblyAndTheAssembliesItReferences()
    {
        Assert.Equal(
            [
                (typeof(PlatformClock), typeof(PlatformClock), ServiceLifetime.Transient),
                (typeof(DecorationException), typeof(DecorationException), ServiceLifetime.Transient),
            ],
            Registered(new ServiceCollection().AddFromPlatformAndItsDependencies()));
    }

    private static List<(Type Service, Type? Implementation, ServiceLifetime Lifetime)> Registered(IServiceCollection services) =>
        [.. services.Select(descriptor => (descriptor.ServiceType, descriptor.ImplementationType, descriptor.Lifetime))];

    private static ServiceCollection WithMailerNeighbours(Mailer instance)
    {
        var services = new ServiceCollection();
        services.AddTransient<ITransport, Mailer>();
        services.AddSingleton<IMailer>(instance);
        services.AddKeyedTransient<IMailer, Mailer>("k");
        services.AddTransient<IClock, SystemClock>();
        return services;
    }

    private static ServiceCollection WithFactoryAndInstanceNeighbours()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new Inbox());
        services.AddSingleton<IClock>(static _ => new SystemClock());
        return services;
    }

    private static List<(Type Service, object? Key, Type? Implementation, object? Instance)> Described(IServiceCollection services) =>
        [.. services.Select(descriptor => descriptor.IsKeyedService
            ? (descriptor.ServiceType, descriptor.ServiceKey, descriptor.KeyedImplementationType, descriptor.KeyedImplementationInstance)
            : (descriptor.ServiceType, descriptor.ServiceKey, descriptor.ImplementationType, descriptor.ImplementationInstance))];

    private static IEnumerable<(Type Implementation, Type Service, ServiceLifetime Lifetime)> RegisteredJobs(IServiceCollection services) =>
        services
            .Select(descriptor => (descriptor.ImplementationType!, descriptor.ServiceType, descriptor.Lifetime))
            .OrderBy(registered => registered.Item1.Name, StringComparer.Ordinal)
            .ThenBy(registered => registered.ServiceType.Name, StringComparer.Ordinal);

    private static List<Type?> Implementations(IServiceCollection services) =>
        [.. services.Select(descriptor => descriptor.ImplementationType)];
}
