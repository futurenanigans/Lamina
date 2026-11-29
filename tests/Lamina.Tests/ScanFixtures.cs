using System.Collections;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Tests.Scanning.Clocks
{
    public interface IClock;

    public interface IAlarm;

    public class SystemClock : IClock, IAlarm, IDisposable
    {
        public void Dispose() => GC.SuppressFinalize(this);
    }

    internal sealed class InternalClock : IClock;

    public sealed class FrozenClock(IClock inner) : IClock
    {
        public IClock Inner { get; } = inner;
    }

    public abstract class AbstractClock : IClock;
}

namespace Lamina.Tests.Scanning.Mail
{
    public interface IMailer;

    public interface ITransport;

    public sealed class Mailer : IMailer, ITransport;
}

namespace Lamina.Tests.Scanning.Mailbox
{
    public sealed class Inbox;
}

namespace Lamina.Tests.Scanning.Couriers
{
    public interface IParcel;

    public interface ICourier;

    public sealed class Courier : IParcel, ICourier;

    public sealed class Van : IParcel;
}

namespace Lamina.Tests.Scanning.Greeting
{
    public interface IGreeter;

    public sealed class Roster : IGreeter, IEnumerable<string>, IAsyncDisposable
    {
        public IEnumerator<string> GetEnumerator() => Enumerable.Empty<string>().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public ValueTask DisposeAsync() => default;
    }
}

namespace Lamina.Tests.Scanning.Plugins
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PluginAttribute : Attribute;

    public interface IPlugin;

    [Plugin]
    public sealed class AuditPlugin : IPlugin;

    [Plugin]
    public sealed class LegacyPluginShim : IPlugin;

    public sealed class TracePlugin : IPlugin;
}

namespace Lamina.Tests.Scanning.Reports
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class DraftAttribute : Attribute;

    public sealed class ProvisionalAttribute : DraftAttribute;

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AuditedAttribute : Attribute;

    public interface IDocument;

    [Draft]
    [Provisional]
    [Audited]
    public class Report : IDocument;

    public sealed class QuarterlyReport : Report;

    public sealed class Memo : IDocument;
}

namespace Lamina.Tests.Scanning.Generic
{
    public interface IRepository<T>;

    public interface IMarker;

    public interface IMap<TKey, TValue>;

    public sealed class Repository<T> : IRepository<T>, IMarker;

    public sealed class Pair<TFirst, TSecond> : IRepository<TFirst>;

    public sealed class Half<TKey, TValue> : IMap<TKey, int>;

    public sealed class Order;

    public sealed class Invoice;

    public sealed class OrderRepository : IRepository<Order>;

    public sealed class InvoiceRepository : IRepository<Invoice>;
}

namespace Lamina.Tests.Scanning.Annotated
{
    public interface IClock;

    public interface IAlarm;

    [Service(typeof(IClock), Lifetime = ServiceLifetime.Singleton)]
    [Service<IAlarm>(Lifetime = ServiceLifetime.Scoped, ServiceKey = "alarm")]
    public sealed class AnnotatedClock : IClock, IAlarm;

    public sealed class UnannotatedClock : IClock;

    public abstract class StoreBase;

    [Service]
    public sealed class AnnotatedStore : StoreBase;

    public abstract class EntityStore;

    public abstract class EntityStore<T> : EntityStore;

    [Service]
    public sealed class CachedStore<T> : EntityStore<T>;
}

namespace Lamina.Tests.Scanning.Inherited
{
    public interface IJob;

    public interface IAudit;

    [Service<IJob>(Lifetime = ServiceLifetime.Singleton)]
    public abstract class JobBase : IJob;

    public sealed class PlainJob : JobBase;

    [Service<IAudit>]
    public sealed class AuditedJob : JobBase, IAudit;

    [Service<IJob>(Lifetime = ServiceLifetime.Scoped)]
    public class ScopedJob : JobBase;

    public sealed class DerivedScopedJob : ScopedJob;

    [NotService]
    public class ManualJob : JobBase;

    public sealed class DerivedManualJob : ManualJob;

    [Service<IAudit>]
    public sealed class RestoredJob : ManualJob, IAudit;
}

namespace Lamina.Tests.Scanning.Handlers
{
    public abstract class HandlerBase;

    public class OrderHandler : HandlerBase;

    public sealed class RushOrderHandler : OrderHandler;
}
