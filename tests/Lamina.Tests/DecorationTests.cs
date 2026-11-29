using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Lamina.Tests.Decoration;

public interface IGreeter
{
    string Greet();
}

public sealed class EnglishGreeter : IGreeter
{
    public string Greet() => "Hello";
}

public sealed class NorwegianGreeter : IGreeter
{
    public string Greet() => "Hei";
}

public sealed class KeyGreeter(string key) : IGreeter
{
    public string Greet() => key;
}

public sealed class StringKeyAwareGreeter([ServiceKey] string registeredKey) : IGreeter
{
    public string Greet() => registeredKey;
}

public sealed class ObjectKeyAwareGreeter([ServiceKey] object registeredKey) : IGreeter
{
    public string Greet() => $"{registeredKey}";
}

public sealed class DisposalLog
{
    public int Disposals { get; set; }
}

public sealed class DisposableGreeter(DisposalLog log) : IGreeter, IDisposable
{
    public string Greet() => "Bye";

    public void Dispose() => log.Disposals++;
}

public sealed class ExclaimingGreeter(IGreeter inner) : IGreeter
{
    public string Greet() => inner.Greet() + "!";
}

public sealed class Suffix(string text)
{
    public string Text { get; } = text;
}

/// <summary>Needs a keyed dependency and an optional one, which the generated factory resolves as ActivatorUtilities would.</summary>
public sealed class PunctuatingGreeter(IGreeter inner, [FromKeyedServices("mark")] Suffix mark, Suffix? extra = null) : IGreeter
{
    public string Greet() => inner.Greet() + mark.Text + (extra?.Text ?? "(none)");
}

public sealed class OptionallyKeyedGreeter(IGreeter inner, [FromKeyedServices("extra")] Suffix? extra = null) : IGreeter
{
    public string Greet() => inner.Greet() + (extra?.Text ?? "(default)");
}

public sealed class RetryingGreeter(IGreeter inner, [FromKeyedServices("retries")] int retries = 3) : IGreeter
{
    public string Greet() => $"{inner.Greet()} x{retries}";
}

public sealed class ChoosyGreeter : IGreeter
{
    private readonly IGreeter _inner;
    private readonly string _choice;

    [ActivatorUtilitiesConstructor]
    public ChoosyGreeter(IGreeter inner)
    {
        _inner = inner;
        _choice = "marked";
    }

    public ChoosyGreeter(IGreeter inner, Suffix suffix)
    {
        _inner = inner;
        _choice = suffix.Text;
    }

    public string Greet() => $"{_inner.Greet()} ({_choice})";
}

public sealed class GreedyGreeter : IGreeter
{
    private readonly IGreeter _inner;
    private readonly string _choice;

    public GreedyGreeter(IGreeter inner)
    {
        _inner = inner;
        _choice = "shortest";
    }

    public GreedyGreeter(IGreeter inner, Suffix suffix)
    {
        _inner = inner;
        _choice = suffix.Text;
    }

    public string Greet() => $"{_inner.Greet()} ({_choice})";
}

public sealed class LoudMode;

public enum Volume
{
    Quiet,
    Loud,
}

public sealed class RepeatingGreeter(IGreeter inner, int times = 3, Volume volume = Volume.Loud) : IGreeter
{
    public string Greet() => $"{inner.Greet()} x{times} {volume}";
}

public enum Region
{
    Europe = 1,
    Asia,
}

public interface IChime
{
    string Ring();
}

public sealed class BellChime : IChime
{
    public string Ring() => "ding";
}

public sealed class EchoingChime(IChime inner, [FromKeyedServices(Region.Europe)] Suffix echo) : IChime
{
    public string Ring() => inner.Ring() + echo.Text;
}

public sealed class TariffGreeter(
    IGreeter inner,
    char mark = '!',
    int offset = -1,
    decimal fee = 1.2345678901234567890m,
    double ratio = 0.1 + 0.2,
    float scale = 7.038531E-26F) : IGreeter
{
    public char Mark { get; } = mark;

    public int Offset { get; } = offset;

    public decimal Fee { get; } = fee;

    public double Ratio { get; } = ratio;

    public float Scale { get; } = scale;

    public string Greet() => inner.Greet();
}

public sealed class UnboundedGreeter(
    IGreeter inner,
    double ceiling = double.PositiveInfinity,
    float floor = float.NegativeInfinity,
    double unset = double.NaN,
    float unsetScale = float.NaN) : IGreeter
{
    public double Ceiling { get; } = ceiling;

    public float Floor { get; } = floor;

    public double Unset { get; } = unset;

    public float UnsetScale { get; } = unsetScale;

    public string Greet() => inner.Greet();
}

public interface IRepository<T>
{
    string Describe();
}

public sealed class Order;

public sealed class OrderRepository : IRepository<Order>
{
    public string Describe() => "orders";
}

public sealed class Repository<T> : IRepository<T>
{
    public string Describe() => typeof(T).Name;
}

public sealed class LoggingRepository<T>(IRepository<T> inner) : IRepository<T>
{
    public string Describe() => $"logged {inner.Describe()}";
}

public abstract class ReportBase<T>
{
    public abstract string Describe();
}

public sealed class OrderReport : ReportBase<Order>
{
    public override string Describe() => "order report";
}

public sealed class LoggingReport<T>(ReportBase<T> inner) : ReportBase<T>
{
    public override string Describe() => $"logged {inner.Describe()}";
}

public interface IMessage<TReply>;

public sealed class Pong;

public sealed class Ping : IMessage<Pong>;

public interface IResponder<TMessage, TReply>
{
    string Respond();
}

public sealed class PingResponder : IResponder<Ping, Pong>
{
    public string Respond() => "pong";
}

public sealed class MismatchedResponder : IResponder<Ping, Order>
{
    public string Respond() => "order";
}

public sealed class TracingResponder<TMessage, TReply>(IResponder<TMessage, TReply> inner) : IResponder<TMessage, TReply>
    where TMessage : IMessage<TReply>
{
    public string Respond() => $"traced {inner.Respond()}";
}

public interface IGauge
{
    string Read();
}

public interface IGauge<T> : IGauge;

public readonly record struct Labelled(string Label);

public sealed class Reading;

public sealed class HiddenReading
{
    private HiddenReading()
    {
    }
}

public sealed class Sample(int value)
{
    public int Value { get; } = value;
}

public sealed class IntGauge : IGauge<int>
{
    public string Read() => "int";
}

public sealed class NullableIntGauge : IGauge<int?>
{
    public string Read() => "int?";
}

public sealed class LabelledGauge : IGauge<Labelled>
{
    public string Read() => "labelled";
}

public sealed class TextGauge : IGauge<string>
{
    public string Read() => "text";
}

public sealed class ReadingGauge : IGauge<Reading>
{
    public string Read() => "reading";
}

public sealed class HiddenReadingGauge : IGauge<HiddenReading>
{
    public string Read() => "hidden";
}

public sealed class SampleGauge : IGauge<Sample>
{
    public string Read() => "sample";
}

public sealed class ValueGauge<T>(IGauge<T> inner) : IGauge<T>
    where T : struct
{
    public string Read() => $"value {inner.Read()}";
}

public sealed class UnmanagedGauge<T>(IGauge<T> inner) : IGauge<T>
    where T : unmanaged
{
    public string Read() => $"unmanaged {inner.Read()}";
}

public sealed class ConstructibleGauge<T>(IGauge<T> inner) : IGauge<T>
    where T : new()
{
    public string Read() => $"constructible {inner.Read()}";
}

public sealed class ComparableGauge<T>(IGauge<T> inner) : IGauge<T>
    where T : IComparable
{
    public string Read() => $"comparable {inner.Read()}";
}

public class Ledger<T>
{
    public interface IEntry
    {
        string Describe();
    }

    public sealed class AuditedEntry(IEntry inner) : IEntry
    {
        public string Describe() => $"audited {inner.Describe()}";
    }
}

public sealed class CountEntry : Ledger<int>.IEntry
{
    public string Describe() => "count";
}

public static partial class DecorationRegistrations
{
    [Decorate(typeof(IGreeter), typeof(ExclaimingGreeter))]
    public static partial IServiceCollection AddExclaiming(this IServiceCollection services);

    [TryDecorate(typeof(IGreeter), typeof(ExclaimingGreeter))]
    public static partial void TryAddExclaiming(IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(ExclaimingGreeter), ServiceKey = "nb")]
    public static partial IServiceCollection AddKeyedExclaiming(this IServiceCollection services);

    [TryDecorate(typeof(IGreeter), typeof(ExclaimingGreeter), WhenRegistered = typeof(LoudMode))]
    public static partial IServiceCollection AddExclaimingWhenLoud(this IServiceCollection services);

    [DecorateChain(typeof(IGreeter), typeof(ExclaimingGreeter), WhenRegistered = typeof(LoudMode))]
    public static partial IServiceCollection AddExclaimingChainWhenLoud(this IServiceCollection services);

    [TryDecorateChain(typeof(IGreeter), typeof(ExclaimingGreeter))]
    public static partial IServiceCollection AddExclaimingChainIfAny(this IServiceCollection services);

    [DecorateChain(typeof(IGreeter), typeof(ExclaimingGreeter))]
    public static partial IServiceCollection AddExclaimingChain(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(PunctuatingGreeter))]
    public static partial IServiceCollection AddPunctuating(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(OptionallyKeyedGreeter))]
    public static partial IServiceCollection AddOptionallyKeyed(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(RetryingGreeter))]
    public static partial IServiceCollection AddRetrying(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(RepeatingGreeter))]
    public static partial IServiceCollection AddRepeating(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(TariffGreeter))]
    public static partial IServiceCollection AddTariff(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(UnboundedGreeter))]
    public static partial IServiceCollection AddUnbounded(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IChime), ServiceKey = Region.Europe)]
    public static partial IServiceCollection AddEuropeanChimes(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IChime), ServiceKey = 42)]
    public static partial IServiceCollection AddNumberedChimes(this IServiceCollection services);

    [Scan(AssignableTo = typeof(IChime), ServiceKey = typeof(LoudMode))]
    public static partial IServiceCollection AddLoudChimes(this IServiceCollection services);

    [Decorate(typeof(IChime), typeof(EchoingChime), ServiceKey = Region.Europe)]
    public static partial IServiceCollection AddEuropeanEcho(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(ChoosyGreeter))]
    public static partial IServiceCollection AddChoosy(this IServiceCollection services);

    [Decorate(typeof(IGreeter), typeof(GreedyGreeter))]
    public static partial IServiceCollection AddGreedy(this IServiceCollection services);

    [Decorate(typeof(IRepository<>), typeof(LoggingRepository<>))]
    public static partial IServiceCollection AddRepositoryLogging(this IServiceCollection services);

    [Decorate(typeof(ReportBase<>), typeof(LoggingReport<>))]
    public static partial IServiceCollection AddReportLogging(this IServiceCollection services);

    [Decorate(typeof(IResponder<,>), typeof(TracingResponder<,>))]
    public static partial IServiceCollection AddResponderTracing(this IServiceCollection services);

    [DecorateChain(typeof(IGauge<>), typeof(ValueGauge<>), typeof(UnmanagedGauge<>), typeof(ConstructibleGauge<>))]
    public static partial IServiceCollection AddGaugeDecoration(this IServiceCollection services);

    [Decorate(typeof(IGauge<>), typeof(ComparableGauge<>))]
    public static partial IServiceCollection AddComparableGaugeDecoration(this IServiceCollection services);

    [Scan(AssignableTo = typeof(Ledger<int>.IEntry))]
    [Decorate(typeof(Ledger<int>.IEntry), typeof(Ledger<int>.AuditedEntry))]
    public static partial IServiceCollection AddAuditedLedger(this IServiceCollection services);
}

public class DecorationTests
{
    [Fact]
    public void EveryRegistrationIsDecoratedInPlaceWhateverItsImplementation()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddSingleton<IGreeter>(new NorwegianGreeter());
        services.AddScoped<IGreeter>(_ => new KeyGreeter("factory"));

        services.AddExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(["Hello!", "Hei!", "factory!"], provider.GetServices<IGreeter>().Select(greeter => greeter.Greet()));
    }

    [Fact]
    public void LaterDecorationWrapsTheEarlierOne()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        services.AddExclaiming().AddPunctuating();
        services.AddKeyedSingleton("mark", new Suffix("?"));

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello!?(none)", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void DecoratorResolvesKeyedAndOptionalDependencies()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddKeyedSingleton("mark", new Suffix("?"));
        services.AddSingleton(new Suffix("."));

        services.AddPunctuating();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello?.", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Theory]
    [InlineData(null, "Hello(default)")]
    [InlineData("?", "Hello?")]
    public void DecoratorFallsBackToTheDefaultOnlyWhenNothingIsRegisteredUnderTheKey(string? keyedText, string expected)
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddSingleton(new Suffix("unkeyed"));
        if (keyedText is not null)
        {
            services.AddKeyedSingleton("extra", new Suffix(keyedText));
        }

        services.AddOptionallyKeyed();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(expected, provider.GetRequiredService<IGreeter>().Greet());
    }

    [Theory]
    [InlineData(null, "Hello x3")]
    [InlineData(5, "Hello x5")]
    public void KeyedValueTypeDecoratorParameterFallsBackToItsDefaultOnlyWhenNothingIsRegisteredUnderTheKey(int? keyedRetries, string expected)
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        if (keyedRetries is int retries)
        {
            services.AddKeyedSingleton(typeof(int), "retries", (object)retries);
        }

        services.AddRetrying();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(expected, provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void OptionalNumericAndEnumDecoratorParametersReceiveTheirDeclaredDefaults()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        services.AddRepeating();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello x3 Loud", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void OptionalCharNegativeAndFractionalDecoratorParametersReceiveTheirExactDeclaredDefaults()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        services.AddTariff();

        using ServiceProvider provider = services.BuildServiceProvider();
        TariffGreeter greeter = Assert.IsType<TariffGreeter>(provider.GetRequiredService<IGreeter>());
        Assert.Equal('!', greeter.Mark);
        Assert.Equal(-1, greeter.Offset);
        Assert.Equal(1.2345678901234567890m, greeter.Fee);
        Assert.Equal(0.1 + 0.2, greeter.Ratio);
        Assert.Equal(7.038531E-26F, greeter.Scale);
    }

    [Fact]
    public void InfiniteAndNaNDecoratorDefaultsReachTheDecorator()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        services.AddUnbounded();

        using ServiceProvider provider = services.BuildServiceProvider();
        UnboundedGreeter greeter = Assert.IsType<UnboundedGreeter>(provider.GetRequiredService<IGreeter>());
        Assert.Equal(double.PositiveInfinity, greeter.Ceiling);
        Assert.Equal(float.NegativeInfinity, greeter.Floor);
        Assert.True(double.IsNaN(greeter.Unset));
        Assert.True(float.IsNaN(greeter.UnsetScale));
    }

    [Fact]
    public void ScannedServicesAreRegisteredUnderEnumNumericAndTypeKeys()
    {
        var services = new ServiceCollection();

        services.AddEuropeanChimes().AddNumberedChimes().AddLoudChimes();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.IsType<BellChime>(provider.GetRequiredKeyedService<IChime>(Region.Europe));
        Assert.IsType<BellChime>(provider.GetRequiredKeyedService<IChime>(42));
        Assert.IsType<BellChime>(provider.GetRequiredKeyedService<IChime>(typeof(LoudMode)));
        Assert.Null(provider.GetKeyedService<IChime>(Region.Asia));
        Assert.Null(provider.GetService<IChime>());
    }

    [Fact]
    public void EnumKeyedDecorationWrapsOnlyThatKeyAndResolvesItsEnumKeyedDependency()
    {
        var services = new ServiceCollection();
        services.AddKeyedTransient<IChime, BellChime>(Region.Asia);
        services.AddKeyedSingleton(Region.Europe, new Suffix(" (echo)"));
        services.AddEuropeanChimes();

        services.AddEuropeanEcho();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("ding (echo)", provider.GetRequiredKeyedService<IChime>(Region.Europe).Ring());
        Assert.Equal("ding", provider.GetRequiredKeyedService<IChime>(Region.Asia).Ring());
    }

    [Fact]
    public void ActivatorUtilitiesConstructorWinsOverTheLongerOne()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddSingleton(new Suffix("longest"));

        services.AddChoosy();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello (marked)", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void LongestConstructorWinsWhenNoneIsMarked()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddSingleton(new Suffix("longest"));

        services.AddGreedy();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello (longest)", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void DecorateThrowsWhenNothingIsRegistered()
    {
        var services = new ServiceCollection();

        Assert.Throws<DecorationException>(() => services.AddExclaiming());
    }

    [Fact]
    public void TryDecorateLeavesTheCollectionUntouchedWhenNothingIsRegistered()
    {
        var services = new ServiceCollection();

        DecorationRegistrations.TryAddExclaiming(services);

        Assert.Empty(services);
    }

    [Fact]
    public void KeyedDecorationOnlyWrapsServicesWithThatKey()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddKeyedTransient<IGreeter, NorwegianGreeter>("nb");

        services.AddKeyedExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello", provider.GetRequiredService<IGreeter>().Greet());
        Assert.Equal("Hei!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
    }

    [Fact]
    public void KeyedFactoryStillReceivesItsOwnKeyOnceDecorated()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IGreeter>("nb", (_, key) => new KeyGreeter((string)key!));

        services.AddKeyedExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("nb!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
    }

    [Theory]
    [InlineData(typeof(StringKeyAwareGreeter), false)]
    [InlineData(typeof(StringKeyAwareGreeter), true)]
    [InlineData(typeof(ObjectKeyAwareGreeter), false)]
    [InlineData(typeof(ObjectKeyAwareGreeter), true)]
    public void KeyedImplementationThatTakesItsServiceKeyIsRefusedAndTheCollectionIsLeftAsItWas(Type implementationType, bool viaTry)
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton(typeof(IGreeter), "nb", implementationType);
        services.AddKeyedTransient<IGreeter, NorwegianGreeter>("nb");
        ServiceDescriptor[] before = [.. services];

        DecorationException exception = Assert.Throws<DecorationException>(() =>
        {
            if (viaTry)
            {
                services.TryDecorateKeyed<IGreeter>("nb", (inner, _) => new ExclaimingGreeter(inner));
            }
            else
            {
                services.DecorateKeyed<IGreeter>("nb", (inner, _) => new ExclaimingGreeter(inner));
            }
        });

        Assert.Contains(implementationType.ToString(), exception.Message, StringComparison.Ordinal);
        Assert.Contains("registeredKey", exception.Message, StringComparison.Ordinal);
        Assert.Equal(before, services);
    }

    [Fact]
    public void ServiceKeyImplementationUnderAnotherKeyDoesNotStopAKeyedDecoration()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IGreeter, StringKeyAwareGreeter>("en");
        services.AddKeyedTransient<IGreeter, NorwegianGreeter>("nb");

        services.AddKeyedExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hei!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
        Assert.Equal("en", provider.GetRequiredKeyedService<IGreeter>("en").Greet());
    }

    [Fact]
    public void AnyKeyRegistrationDoesNotStopADecorationUnderAnOrdinaryKey()
    {
        var services = new ServiceCollection();
        services.AddKeyedTransient<IGreeter>(KeyedService.AnyKey, (_, key) => new KeyGreeter($"any:{key}"));
        services.AddKeyedTransient<IGreeter, NorwegianGreeter>("nb");

        services.AddKeyedExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hei!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
        Assert.Equal("any:en", provider.GetRequiredKeyedService<IGreeter>("en").Greet());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AnyKeyRegistrationIsRefusedAndTheCollectionIsLeftAsItWas(bool byFactory, bool viaTry)
    {
        var services = new ServiceCollection();
        if (byFactory)
        {
            services.AddKeyedTransient<IGreeter>(KeyedService.AnyKey, (_, key) => new KeyGreeter($"any:{key}"));
        }
        else
        {
            services.AddKeyedSingleton<IGreeter, EnglishGreeter>(KeyedService.AnyKey);
        }

        services.AddKeyedSingleton<IGreeter>(KeyedService.AnyKey, new NorwegianGreeter());
        ServiceDescriptor[] before = [.. services];

        DecorationException exception = Assert.Throws<DecorationException>(() =>
        {
            if (viaTry)
            {
                services.TryDecorateKeyed<IGreeter>(KeyedService.AnyKey, (inner, _) => new ExclaimingGreeter(inner));
            }
            else
            {
                services.DecorateKeyed<IGreeter>(KeyedService.AnyKey, (inner, _) => new ExclaimingGreeter(inner));
            }
        });

        Assert.Contains(nameof(KeyedService.AnyKey), exception.Message, StringComparison.Ordinal);
        Assert.Equal(before, services);
    }

    [Fact]
    public void AnyKeyInstanceRegistrationIsDecoratedForEveryRequestedKey()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IGreeter>(KeyedService.AnyKey, new NorwegianGreeter());

        services.DecorateKeyed<IGreeter>(KeyedService.AnyKey, (inner, _) => new ExclaimingGreeter(inner));

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hei!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
        Assert.Equal("Hei!", provider.GetRequiredKeyedService<IGreeter>("en").Greet());
    }

    [Fact]
    public void AnyKeyInstanceRegistrationIsDecoratedASecondTime()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IGreeter>(KeyedService.AnyKey, new NorwegianGreeter());

        services.DecorateKeyed<IGreeter>(KeyedService.AnyKey, (inner, _) => new ExclaimingGreeter(inner));
        services.DecorateKeyed<IGreeter>(KeyedService.AnyKey, (inner, _) => new ExclaimingGreeter(inner));

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hei!!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
    }

    [Theory]
    [InlineData(false, "Hello")]
    [InlineData(true, "Hello!")]
    public void WhenRegisteredGatesTheDecorator(bool loud, string expected)
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        if (loud)
        {
            services.AddSingleton<LoudMode>();
        }

        services.AddExclaimingWhenLoud();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(expected, provider.GetRequiredService<IGreeter>().Greet());
    }

    [Theory]
    [InlineData(false, "Hello")]
    [InlineData(true, "Hello!")]
    public void WhenRegisteredGatesADecoratorChain(bool loud, string expected)
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        if (loud)
        {
            services.AddSingleton<LoudMode>();
        }

        services.AddExclaimingChainWhenLoud();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(expected, provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void TryDecorateChainDoesNothingWhereDecorateChainThrowsWhenTheServiceIsNotRegistered()
    {
        var services = new ServiceCollection();

        services.AddExclaimingChainIfAny();

        Assert.Empty(services);
        Assert.Throws<DecorationException>(() => services.AddExclaimingChain());
    }

    [Fact]
    public void TryDecorateChainDecoratesARegisteredService()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        services.AddExclaimingChainIfAny();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello!", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void ContainerStillDisposesTheDecoratedInstance()
    {
        var log = new DisposalLog();
        var services = new ServiceCollection();
        services.AddSingleton(log);
        services.AddSingleton<IGreeter, DisposableGreeter>();
        services.AddExclaiming();

        using (ServiceProvider provider = services.BuildServiceProvider())
        {
            Assert.Equal("Bye!", provider.GetRequiredService<IGreeter>().Greet());
        }

        Assert.Equal(1, log.Disposals);
    }

    [Fact]
    public void OpenGenericDecoratorWrapsClosedFormsTheGeneratorSaw()
    {
        var services = new ServiceCollection();
        services.AddScoped<IRepository<Order>, OrderRepository>();

        services.AddRepositoryLogging();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("logged orders", provider.GetRequiredService<IRepository<Order>>().Describe());
    }

    [Fact]
    public void ClosedDecoratorNestedInAGenericTypeWrapsTheClosedNestedService()
    {
        var services = new ServiceCollection();

        services.AddAuditedLedger();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("audited count", provider.GetRequiredService<Ledger<int>.IEntry>().Describe());
    }

    [Fact]
    public void OpenGenericDecoratorWrapsClosedFormsOfAnAbstractBaseClass()
    {
        var services = new ServiceCollection();
        services.AddScoped<ReportBase<Order>, OrderReport>();

        services.AddReportLogging();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("logged order report", provider.GetRequiredService<ReportBase<Order>>().Describe());
    }

    [Fact]
    public void DecoratorWhoseConstraintNamesAnotherTypeParameterWrapsOnlyTheMatchingClosedForm()
    {
        var services = new ServiceCollection();
        services.AddScoped<IResponder<Ping, Pong>, PingResponder>();
        services.AddScoped<IResponder<Ping, Order>, MismatchedResponder>();

        services.AddResponderTracing();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("traced pong", provider.GetRequiredService<IResponder<Ping, Pong>>().Respond());
        Assert.Equal("order", provider.GetRequiredService<IResponder<Ping, Order>>().Respond());
    }

    public static TheoryData<Type, string> ConstrainedGaugeChains => new()
    {
        { typeof(IGauge<int>), "value unmanaged constructible int" },
        { typeof(IGauge<int?>), "constructible int?" },
        { typeof(IGauge<Labelled>), "value constructible labelled" },
        { typeof(IGauge<string>), "text" },
        { typeof(IGauge<Reading>), "constructible reading" },
        { typeof(IGauge<HiddenReading>), "hidden" },
        { typeof(IGauge<Sample>), "sample" },
    };

    [Theory]
    [MemberData(nameof(ConstrainedGaugeChains))]
    public void StructUnmanagedAndNewConstrainedDecoratorsWrapOnlyTheClosedFormsThatSatisfyThem(Type serviceType, string expected)
    {
        var services = new ServiceCollection();
        services.AddScoped<IGauge<int>, IntGauge>();
        services.AddScoped<IGauge<int?>, NullableIntGauge>();
        services.AddScoped<IGauge<Labelled>, LabelledGauge>();
        services.AddScoped<IGauge<string>, TextGauge>();
        services.AddScoped<IGauge<Reading>, ReadingGauge>();
        services.AddScoped<IGauge<HiddenReading>, HiddenReadingGauge>();
        services.AddScoped<IGauge<Sample>, SampleGauge>();

        services.AddGaugeDecoration();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(expected, ((IGauge)provider.GetRequiredService(serviceType)).Read());
    }

    [Fact]
    public void InterfaceConstrainedDecoratorLeavesANullableValueTypeClosedFormUndecorated()
    {
        var services = new ServiceCollection();
        services.AddScoped<IGauge<int>, IntGauge>();
        services.AddScoped<IGauge<int?>, NullableIntGauge>();

        services.AddComparableGaugeDecoration();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("comparable int", provider.GetRequiredService<IGauge<int>>().Read());
        Assert.Equal("int?", provider.GetRequiredService<IGauge<int?>>().Read());
    }

    [Fact]
    public void OpenGenericDecoratorRefusesAClosedFormTheGeneratorNeverSaw()
    {
        var services = new ServiceCollection();
        services.AddScoped<IRepository<Order>, OrderRepository>();
        services.AddScoped<IRepository<Guid>, Repository<Guid>>();

        DecorationException exception = Assert.Throws<DecorationException>(() => services.AddRepositoryLogging());

        Assert.Contains(typeof(IRepository<Guid>).ToString(), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LambdaDecorationNeedsNoGeneratedCode()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        services.Decorate<IGreeter>(inner => new ExclaimingGreeter(inner));

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello!", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void LambdaDecorateThrowsWhenNothingIsRegistered()
    {
        var services = new ServiceCollection();

        Assert.Throws<DecorationException>(() => services.Decorate<IGreeter>(inner => new ExclaimingGreeter(inner)));
    }

    [Fact]
    public void LambdaTryDecorateReportsFailureWhenNothingIsRegistered()
    {
        var services = new ServiceCollection();

        bool decorated = services.TryDecorate<IGreeter>(inner => new ExclaimingGreeter(inner));

        Assert.False(decorated);
        Assert.Empty(services);
    }

    [Fact]
    public void LambdaDecorateRejectsANullDecoratorAtRegistration()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        Assert.Throws<ArgumentNullException>(() => services.Decorate<IGreeter>((Func<IGreeter, IGreeter>)null!));
    }

    [Fact]
    public void LambdaTryDecorateRejectsANullDecoratorAtRegistration()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        Assert.Throws<ArgumentNullException>(() => services.TryDecorate<IGreeter>((Func<IGreeter, IGreeter>)null!));
    }

    [Fact]
    public void LambdaTryDecorateKeyedRejectsANullDecoratorAtRegistration()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();

        Assert.Throws<ArgumentNullException>(() => services.TryDecorateKeyed<IGreeter>(null, null!));
    }

    [Fact]
    public void LambdaTryDecorateRejectsANullServiceCollection()
    {
        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).TryDecorate<IGreeter>((inner, _) => inner));
    }

    [Fact]
    public void TypeLambdaDecoratesClosedFormsOfAnOpenGenericServiceTheGeneratorNeverSaw()
    {
        var services = new ServiceCollection();
        services.AddScoped<IRepository<Order>, OrderRepository>();
        services.AddScoped<IRepository<Guid>, Repository<Guid>>();

        services.Decorate(typeof(IRepository<>), inner => inner switch
        {
            IRepository<Order> orders => new LoggingRepository<Order>(orders),
            IRepository<Guid> guids => new LoggingRepository<Guid>(guids),
            _ => inner,
        });

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("logged orders", provider.GetRequiredService<IRepository<Order>>().Describe());
        Assert.Equal("logged Guid", provider.GetRequiredService<IRepository<Guid>>().Describe());
    }

    [Fact]
    public void KeyedTypeLambdaOnlyWrapsServicesWithThatKey()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddKeyedTransient<IGreeter, NorwegianGreeter>("nb");

        services.DecorateKeyed(typeof(IGreeter), "nb", (inner, _) => new ExclaimingGreeter((IGreeter)inner));

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hello", provider.GetRequiredService<IGreeter>().Greet());
        Assert.Equal("Hei!", provider.GetRequiredKeyedService<IGreeter>("nb").Greet());
    }

    [Fact]
    public void TypeLambdaDecorateThrowsWhenNothingIsRegistered()
    {
        var services = new ServiceCollection();

        Assert.Throws<DecorationException>(() => services.Decorate(typeof(IGreeter), inner => inner));
        Assert.False(services.TryDecorate(typeof(IGreeter), inner => inner));
        Assert.Empty(services);
    }

    [Fact]
    public void UndecoratedServiceIsTheInstanceBeneathEveryDecorator()
    {
        var services = new ServiceCollection();
        services.AddScoped<IGreeter, EnglishGreeter>();
        IGreeter? innermost = null;
        services.Decorate<IGreeter>(inner =>
        {
            innermost = inner;
            return new ExclaimingGreeter(inner);
        });
        services.AddExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        Assert.Equal("Hello!!", scope.ServiceProvider.GetRequiredService<IGreeter>().Greet());
        Assert.Same(innermost, scope.ServiceProvider.GetRequiredUndecoratedService<IGreeter>());
    }

    [Fact]
    public void UndecoratedServicesKeepRegistrationOrderAcrossDecorations()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddSingleton<IGreeter>(new NorwegianGreeter());
        services.AddExclaiming();
        services.AddScoped<IGreeter>(_ => new KeyGreeter("factory"));
        services.AddExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(["Hello!!", "Hei!!", "factory!"], provider.GetServices<IGreeter>().Select(greeter => greeter.Greet()));
        Assert.Equal(["Hello", "Hei", "factory"], provider.GetUndecoratedServices<IGreeter>().Select(greeter => greeter.Greet()));
        Assert.Equal("factory", provider.GetRequiredUndecoratedService<IGreeter>().Greet());
    }

    [Fact]
    public void UndecoratedKeyedServicesAreSeparateFromUnkeyedOnes()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddKeyedTransient<IGreeter, NorwegianGreeter>("nb");
        services.AddKeyedExclaiming();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hei", provider.GetRequiredUndecoratedKeyedService<IGreeter>("nb").Greet());
        Assert.Empty(provider.GetUndecoratedServices<IGreeter>());
        Assert.Throws<DecorationException>(() => provider.GetRequiredUndecoratedService<IGreeter>());
    }

    [Fact]
    public void ProviderBuiltBeforeALaterDecorationResolvesOnlyItsOwnUndecoratedServices()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddExclaiming();
        using ServiceProvider earlier = services.BuildServiceProvider();

        services.AddTransient<IGreeter, NorwegianGreeter>();
        services.AddExclaiming();

        Assert.Equal(["Hello"], earlier.GetUndecoratedServices<IGreeter>().Select(greeter => greeter.Greet()));
    }

    [Fact]
    public void ReplacingADecoratedServiceLeavesNoUndecoratedInstanceToResolve()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter, EnglishGreeter>();
        services.AddExclaiming();

        Lamina.Generated.GeneratedRegistration.Add(
            services,
            new ServiceDescriptor(typeof(IGreeter), typeof(NorwegianGreeter), ServiceLifetime.Singleton),
            RegistrationStrategy.ReplaceServiceType);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal("Hei", provider.GetRequiredService<IGreeter>().Greet());
        Assert.Throws<DecorationException>(() => provider.GetRequiredUndecoratedService<IGreeter>());
        Assert.Empty(provider.GetUndecoratedServices<IGreeter>());
    }

    [Fact]
    public void ReplacingADecoratedValueTypeServiceLeavesNoUndecoratedInstanceToResolve()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(int), (object)3);
        services.Decorate<int>(inner => inner + 1);

        Lamina.Generated.GeneratedRegistration.Add(
            services,
            new ServiceDescriptor(typeof(int), (object)7),
            RegistrationStrategy.ReplaceServiceType);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Throws<DecorationException>(() => provider.GetRequiredUndecoratedService<int>());
        Assert.Empty(provider.GetUndecoratedServices<int>());
    }

    [Fact]
    public void UndecoratedLookupsSkipADecoratedRegistrationRemovedFromTheCollection()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        services.AddTransient<IGreeter, NorwegianGreeter>();
        services.AddExclaiming();

        ServiceDescriptor movedNorwegian = Assert.Single(
            services,
            descriptor => descriptor.IsDecoratedInner() && descriptor.KeyedImplementationType == typeof(NorwegianGreeter));
        services.Remove(movedNorwegian);
        services.RemoveAt(1);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Equal(["Hello!"], provider.GetServices<IGreeter>().Select(greeter => greeter.Greet()));
        Assert.Equal(["Hello"], provider.GetUndecoratedServices<IGreeter>().Select(greeter => greeter.Greet()));
        Assert.Equal("Hello", provider.GetRequiredUndecoratedService<IGreeter>().Greet());
    }

    [Fact]
    public void OnlyTheRegistrationMovedAsideByDecorationReportsIsDecoratedInner()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, EnglishGreeter>();
        Assert.False(services[0].IsDecoratedInner());

        services.AddExclaiming();

        ServiceDescriptor moved = Assert.Single(services, descriptor => descriptor.IsDecoratedInner());
        Assert.Equal(typeof(EnglishGreeter), moved.KeyedImplementationType);
        ServiceDescriptor resolved = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IGreeter) && descriptor.ServiceKey is null);
        Assert.False(resolved.IsDecoratedInner());
    }

    [Fact]
    public void IsDecoratedInnerRejectsANullDescriptor()
    {
        Assert.Throws<ArgumentNullException>(() => ((ServiceDescriptor)null!).IsDecoratedInner());
    }
}
