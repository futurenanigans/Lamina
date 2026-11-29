using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>The keys each decorated service's own registrations were moved to, in registration order, kept in the
/// collection as a singleton instance.</summary>
/// <remarks>Recording replaces the instance instead of changing it, so a provider built before a later decoration keeps
/// the keys its own descriptors hold. The keys sit in one array of a reference type, so recording instantiates no
/// generic code over value types for the JIT to compile at startup; a lookup scans the array.</remarks>
internal sealed class UndecoratedServices
{
    private readonly DecoratedServiceKey[] _keys;

    private UndecoratedServices(DecoratedServiceKey[] keys) => _keys = keys;

    public static void Record(IServiceCollection services, List<DecoratedServiceKey> moved)
    {
        if (moved.Count == 0)
        {
            return;
        }

        int index = IndexIn(services);
        DecoratedServiceKey[] existing = index >= 0 && services[index].ImplementationInstance is UndecoratedServices recorded
            ? recorded._keys
            : [];

        var all = new DecoratedServiceKey[existing.Length + moved.Count];
        existing.CopyTo(all, 0);
        moved.CopyTo(all, existing.Length);

        var descriptor = new ServiceDescriptor(typeof(UndecoratedServices), new UndecoratedServices(all));
        if (index >= 0)
        {
            services[index] = descriptor;
        }
        else
        {
            services.Add(descriptor);
        }
    }

    public List<DecoratedServiceKey> KeysFor(Type serviceType, object? serviceKey)
    {
        var keys = new List<DecoratedServiceKey>();
        foreach (DecoratedServiceKey key in _keys)
        {
            if (key.ServiceType == serviceType && Equals(key.OriginalKey, serviceKey))
            {
                keys.Add(key);
            }
        }

        return keys;
    }

    private static int IndexIn(IServiceCollection services)
    {
        for (int i = 0; i < services.Count; i++)
        {
            if (services[i] is { ServiceType: var type, IsKeyedService: false } && type == typeof(UndecoratedServices))
            {
                return i;
            }
        }

        return -1;
    }
}
