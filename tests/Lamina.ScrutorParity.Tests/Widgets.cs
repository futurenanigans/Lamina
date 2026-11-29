using Microsoft.Extensions.DependencyInjection;

namespace Lamina.ScrutorParity.Tests;

public interface ILink
{
    ILink? Inner { get; }
}

public interface IWidget : ILink;

public abstract class Widget : IWidget, IDisposable
{
    public virtual ILink? Inner => null;

    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
        GC.SuppressFinalize(this);
    }
}

public sealed class WidgetA : Widget;

public sealed class WidgetB : Widget;

public sealed class WidgetC : Widget;

public sealed class DecoyWidget : Widget;

public sealed class OuterWidget(IWidget inner) : Widget
{
    public override ILink? Inner => inner;
}

public sealed class MiddleWidget(IWidget inner) : Widget
{
    public override ILink? Inner => inner;
}

public static class WidgetKeys
{
    public const string Blue = "blue";

    public const string Red = "red";
}

public enum RegistrationKind
{
    ByType,
    ByFactory,
    ByInstance,
    KeyedByType,
}

public static partial class WidgetDecorations
{
    [Decorate(typeof(IWidget), typeof(OuterWidget))]
    public static partial IServiceCollection AddOuter(this IServiceCollection services);

    [Decorate(typeof(IWidget), typeof(OuterWidget), ServiceKey = WidgetKeys.Blue)]
    public static partial IServiceCollection AddKeyedOuter(this IServiceCollection services);

    [Decorate(typeof(IWidget), typeof(MiddleWidget))]
    public static partial IServiceCollection AddMiddle(this IServiceCollection services);

    [TryDecorate(typeof(IWidget), typeof(OuterWidget))]
    public static partial IServiceCollection TryAddOuter(this IServiceCollection services);

    [TryDecorate(typeof(IWidget), typeof(OuterWidget), ServiceKey = WidgetKeys.Blue)]
    public static partial IServiceCollection TryAddKeyedOuter(this IServiceCollection services);
}

internal static class WidgetRegistrations
{
    private static readonly Type[] s_types = [typeof(WidgetA), typeof(WidgetB), typeof(WidgetC)];

    private static readonly Func<IWidget>[] s_factories = [() => new WidgetA(), () => new WidgetB(), () => new WidgetC()];

    public static IServiceCollection Create(ServiceLifetime lifetime, RegistrationKind kind, int entries)
    {
        IServiceCollection services = new ServiceCollection();
        if (kind == RegistrationKind.KeyedByType)
        {
            services.AddTransient<IWidget, DecoyWidget>();
        }

        for (int i = 0; i < entries; i++)
        {
            Type type = s_types[i];
            Func<IWidget> factory = s_factories[i];
            services.Add(kind switch
            {
                RegistrationKind.ByType => new ServiceDescriptor(typeof(IWidget), type, lifetime),
                RegistrationKind.ByFactory => new ServiceDescriptor(typeof(IWidget), _ => factory(), lifetime),
                RegistrationKind.ByInstance => new ServiceDescriptor(typeof(IWidget), factory()),
                RegistrationKind.KeyedByType => new ServiceDescriptor(typeof(IWidget), WidgetKeys.Blue, type, lifetime),
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
            });
        }

        return services;
    }
}
