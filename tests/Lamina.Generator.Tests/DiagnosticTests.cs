using System.Globalization;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Lamina.Generator.Tests;

public class DiagnosticTests
{
    private const string Preamble = """
        using System;
        using System.Collections.Generic;
        using Microsoft.Extensions.DependencyInjection;
        using Lamina;

        namespace App;

        public interface IGreeter;
        public sealed class Greeter : IGreeter;
        public interface IHandler<T>;

        """;

    private const string Registrations = """
        public static partial class Registrations
        {
            [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
        }
        """;

    public static TheoryData<string, string> InvalidDeclarations => new()
    {
        {
            "LAM001",
            """
            public static partial class Registrations
            {
                [Scan] public static partial void Add(int count);
            }
            """
        },
        {
            "LAM001",
            """
            public static partial class Registrations
            {
                [Scan] public static partial void Add<T>(IServiceCollection services);
            }
            """
        },
        {
            "LAM001",
            """
            public static partial class Registrations
            {
                [Scan] public static partial void Add(IServiceCollection services);
                public static partial void Add(IServiceCollection services) { }
            }
            """
        },
        {
            "LAM001",
            """
            public static partial class Registrations
            {
                [Scan] public static partial void Add(IServiceCollection services, out int count);
            }
            """
        },
        {
            "LAM002",
            """
            public sealed class NotAGreeter(IGreeter inner);
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(NotAGreeter))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM002",
            """
            public sealed class StringDecorator(IHandler<int> inner) : IHandler<string>;
            public sealed class Handler : IHandler<int>;
            public static partial class Registrations
            {
                [Decorate(typeof(IHandler<int>), typeof(StringDecorator))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM002",
            """
            public abstract class AbstractDecorator(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(AbstractDecorator))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM003",
            """
            public sealed class Ignorant : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Ignorant))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM004",
            """
            public sealed class Torn : IGreeter
            {
                public Torn(IGreeter inner, string text) { }
                public Torn(IGreeter inner, Uri address) { }
            }
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Torn))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM005",
            """
            public sealed class Listing<T>(IHandler<List<T>> inner) : IHandler<List<T>>;
            public sealed class Handler : IHandler<List<int>>;
            public static partial class Registrations
            {
                [Decorate(typeof(IHandler<>), typeof(Listing<>))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM006",
            """
            public sealed class IntDecorator(IHandler<int> inner) : IHandler<int>;
            public static partial class Registrations
            {
                [Decorate(typeof(IHandler<>), typeof(IntDecorator))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM008",
            """
            [Include(typeof(Second))] public static class First;
            [Include(typeof(First))] public static class Second;
            public static partial class Registrations
            {
                [Include(typeof(First))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM009",
            """
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;
            public static partial class Registrations
            {
                [Decorate(typeof(IHandler<>), typeof(Logging<>))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM009",
            """
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;
            public static partial class Registrations
            {
                [DecorateChain(typeof(IHandler<>), typeof(Logging<>))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM010",
            """
            public sealed class KeyAware(IGreeter inner, [ServiceKey] object key) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(KeyAware))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM010",
            """
            public sealed class RefAware : IGreeter { public RefAware(IGreeter inner, ref int x) { } }
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(RefAware))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM010",
            """
            public sealed class Keyless(IGreeter inner, [FromKeyedServices] Uri address) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Keyless))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM011",
            """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), AsTypes = new[] { typeof(IDisposable) })] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM011",
            """
            public sealed class Box<T> : IGreeter;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), AsTypes = new[] { typeof(IGreeter) })] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM011",
            """
            [Service(typeof(IHandler<int>))] public sealed class Box<T> : IHandler<int>;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IHandler<int>), As = RegisterAs.Attributes)] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM012",
            """
            public sealed class Exclaiming(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Exclaiming), ServiceKey = new[] { 1, 2 })] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM013",
            """
            public sealed class Exclaiming(IGreeter inner) : IGreeter;
            public sealed class Shouting(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Exclaiming))]
                [Decorate(typeof(IGreeter), typeof(Shouting))]
                public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM013",
            """
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;
            public sealed class Timing<T>(IHandler<T> inner) : IHandler<T>;
            public sealed class IntTiming(IHandler<int> inner) : IHandler<int>;
            public sealed class Handler : IHandler<int>;
            [DecorateChain(typeof(IHandler<>), typeof(Logging<>), typeof(Timing<>))] public static class Pipeline;
            public static partial class Registrations
            {
                [Include(typeof(Pipeline))]
                [TryDecorate(typeof(IHandler<int>), typeof(IntTiming))]
                public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM013",
            """
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;
            public sealed class Handler : IHandler<int>;
            [TryDecorate(typeof(IHandler<>), typeof(Logging<>))] public static class Pipeline;
            public static partial class Registrations
            {
                [Include(typeof(Pipeline))]
                [Include(typeof(Pipeline))]
                public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM014",
            """
            public sealed class Exclaiming(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [DecorateChain(typeof(IGreeter), null)] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM014",
            """
            public sealed class Exclaiming(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [DecorateChain(typeof(IGreeter))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM014",
            """
            public sealed class Exclaiming(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [DecorateChain(typeof(IGreeter), typeof(Exclaiming), null)] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM001",
            """
            public static partial class Registrations
            {
                [Scan] public static IServiceCollection Add(IServiceCollection services) => services;
            }
            """
        },
        {
            "LAM015",
            """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IDisposable))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM016",
            """
            public sealed class Broadcasting(IGreeter inner, IEnumerable<IGreeter> all) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Broadcasting))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM016",
            """
            public sealed class Deferring(IGreeter inner, Lazy<IGreeter> later) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Deferring))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM016",
            """
            public sealed class Logging<T>(IHandler<T> inner, Func<IHandler<T>> factory) : IHandler<T>;
            public sealed class Handler : IHandler<int>;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IHandler<>), NotTypeNameFilter = "*Logging")]
                [Decorate(typeof(IHandler<>), typeof(Logging<>))]
                public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM017",
            """
            public sealed class CompositeGreeter(IEnumerable<IGreeter> all) : IGreeter;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM022",
            """
            public sealed class FallbackGreeter(IGreeter fallback) : IGreeter;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM022",
            """
            public sealed class Settings
            {
                public Settings() { }
                public Settings(Settings other) { }
            }
            public static partial class Registrations
            {
                [Scan(FromTypes = new[] { typeof(Settings), typeof(Greeter) })] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM018",
            """
            public sealed class Prefixing(IGreeter inner, string prefix) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Prefixing))] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM020",
            """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), Handler = "Missing")] public static partial void Add(IServiceCollection services);
            }
            """
        },
        {
            "LAM020",
            """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), Handler = nameof(Register))] public static partial void Add(IServiceCollection services);
                private static void Register<T>(IServiceCollection services, int extra) { }
            }
            """
        },
        {
            "LAM020",
            """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), Handler = nameof(Register), Lifetime = ServiceLifetime.Scoped)]
                public static partial void Add(IServiceCollection services);
                private static void Register<T>(IServiceCollection services) { }
            }
            """
        },
        {
            "LAM021",
            """
            public class Outer<T>
            {
                public interface IService;
                public sealed class Deco(IService inner) : IService;
            }
            public static partial class Registrations
            {
                [Decorate(typeof(Outer<>.IService), typeof(Outer<>.Deco))] public static partial void Add(IServiceCollection services);
            }
            """
        },
    };

    [Theory]
    [MemberData(nameof(InvalidDeclarations))]
    public void InvalidDeclarationIsReportedAtBuildTime(string id, string declaration)
    {
        Assert.Contains(GeneratorHarness.Run(Preamble + declaration), diagnostic => diagnostic.Id == id);
    }

    [Theory]
    [MemberData(nameof(InvalidDeclarations))]
    public void ReportedDiagnosticLinksToItsSectionOfTheDiagnosticsPage(string id, string declaration)
    {
        Diagnostic diagnostic = GeneratorHarness.Run(Preamble + declaration).First(diagnostic => diagnostic.Id == id);

        string anchor = new Uri(diagnostic.Descriptor.HelpLinkUri).Fragment.TrimStart('#');

        Assert.Contains(anchor, DiagnosticsPageHeadingSlugs());
    }

    [Fact]
    public void ServiceAttributeNamingAnUnimplementedTypeIsReportedAtThatAttribute()
    {
        const string declaration = """
            [Service(typeof(IDisposable))] public sealed class Clock : IGreeter;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), As = RegisterAs.Attributes)] public static partial void Add(IServiceCollection services);
            }
            """;

        Diagnostic diagnostic = Assert.Single(GeneratorHarness.Run(Preamble + declaration), diagnostic => diagnostic.Id == "LAM011");

        Assert.Equal("Service(typeof(IDisposable))", SourceText(diagnostic));
    }

    [Fact]
    public void ConflictingDecoratorsAreReportedAtTheirAttributes()
    {
        const string declaration = """
            public sealed class Exclaiming(IGreeter inner) : IGreeter;
            public sealed class Shouting(IGreeter inner) : IGreeter;
            public static partial class Registrations
            {
                [Decorate(typeof(IGreeter), typeof(Exclaiming))]
                [Decorate(typeof(IGreeter), typeof(Shouting))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        IEnumerable<Diagnostic> conflicts = GeneratorHarness.Run(Preamble + declaration).Where(diagnostic => diagnostic.Id == "LAM013");

        Assert.NotEmpty(conflicts);
        Assert.All(conflicts, diagnostic => Assert.StartsWith("Decorate(typeof(IGreeter)", SourceText(diagnostic), StringComparison.Ordinal));
    }

    [Fact]
    public void DecoratorsOfDifferentClosedFormsOfOneGenericServiceDoNotConflict()
    {
        const string declaration = """
            public sealed class IntHandler : IHandler<int>;
            public sealed class StringHandler : IHandler<string>;
            public sealed class IntTiming(IHandler<int> inner) : IHandler<int>;
            public sealed class StringTiming(IHandler<string> inner) : IHandler<string>;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IHandler<>), NotTypeNameFilter = "*Timing")]
                [Decorate(typeof(IHandler<int>), typeof(IntTiming))]
                [Decorate(typeof(IHandler<string>), typeof(StringTiming))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void ProfileFromAnotherAssemblyNamingAnInternalDecoratorIsReported()
    {
        const string library = """
            using Lamina;

            namespace Platform;

            public interface IGreeter;
            internal sealed class Exclaiming(IGreeter inner) : IGreeter;

            [Decorate(typeof(IGreeter), typeof(Exclaiming))]
            public static class Pipeline;
            """;
        const string app = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public static partial class Registrations
            {
                [Include(typeof(Platform.Pipeline))] public static partial void Add(IServiceCollection services);
            }
            """;

        Diagnostic diagnostic = Assert.Single(GeneratorHarness.Run(app, library));

        Assert.Equal("LAM007", diagnostic.Id);

        Assert.Contains("Exclaiming", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(
        "LAM011",
        "[Service(typeof(IOther))] public sealed class Thing : IThing;",
        "Scan(FromAssemblyOf = typeof(Platform.IThing), As = RegisterAs.Attributes)")]
    [InlineData(
        "LAM003",
        "public sealed class NotADecorator : IThing; [Decorate(typeof(IThing), typeof(NotADecorator))] public static class Profile;",
        "Include(typeof(Platform.Profile))")]
    public void DiagnosticForAnAttributeInAProjectReferenceIsReportedAtTheAttributeThatReachedIt(
        string id, string libraryDeclaration, string reachingAttribute)
    {
        string library = $$"""
            using Lamina;

            namespace Platform;

            public interface IThing;
            public interface IOther;
            {{libraryDeclaration}}
            """;
        string app = $$"""
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public static partial class Registrations
            {
                [{{reachingAttribute}}] public static partial void Add(IServiceCollection services);
            }
            """;

        Diagnostic diagnostic = Assert.Single(
            GeneratorHarness.Run(app, library, libraryAsCompilation: true),
            diagnostic => diagnostic.Id == id);

        Assert.Equal(reachingAttribute, SourceText(diagnostic));
    }

    [Theory]
    [InlineData("""
        public sealed class Impl : Outer<int>.IService;
        public static partial class Registrations
        {
            [Scan(AssignableTo = typeof(Outer<int>.IService))]
            [Decorate(typeof(Outer<>.IService), typeof(Outer<>.Deco))]
            public static partial void Add(IServiceCollection services);
        }
        """)]
    [InlineData("""
        public static partial class Registrations
        {
            [Decorate(typeof(Outer<>.IService), typeof(Outer<>.Deco))]
            public static partial void Add(IServiceCollection services);
        }
        """)]
    public void OpenGenericDecorationOfAServiceNestedInAGenericTypeIsReportedAtItsAttribute(string registrations)
    {
        const string nested = """
            public class Outer<T>
            {
                public interface IService;
                public sealed class Deco(IService inner) : IService;
            }

            """;

        Diagnostic diagnostic = Assert.Single(GeneratorHarness.Run(Preamble + nested + registrations));

        Assert.Equal("LAM021", diagnostic.Id);
        Assert.Equal("Decorate(typeof(Outer<>.IService), typeof(Outer<>.Deco))", SourceText(diagnostic));
        Assert.Contains("'Outer<T>.IService'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void OpenGenericDecoratorNestedInAGenericTypeIsReportedForATopLevelService()
    {
        const string declaration = """
            public class Outer<T>
            {
                public sealed class Logging(IHandler<T> inner) : IHandler<T>;
            }
            public sealed class Handler : IHandler<int>;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IHandler<>))]
                [Decorate(typeof(IHandler<>), typeof(Outer<>.Logging))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        Diagnostic diagnostic = Assert.Single(GeneratorHarness.Run(Preamble + declaration));

        Assert.Equal("LAM021", diagnostic.Id);
        Assert.Contains("'Outer<T>.Logging'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void ValidDeclarationsReportNothing()
    {
        const string declaration = """
            public sealed class Exclaiming(IGreeter inner, IServiceProvider provider) : IGreeter;
            public sealed class Shouting(IGreeter inner) : IGreeter;
            public enum Level { Low, High }
            public sealed class Retrying(IGreeter inner, int retries = 3, Level level = Level.High) : IGreeter;
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T> where T : class;
            public sealed class Timing<T>(IHandler<T> inner) : IHandler<T>;
            public sealed class StringHandlerLogging(IHandler<string> inner) : IHandler<string>;
            public sealed class Handler : IHandler<string>;
            public sealed class ValueHandler : IHandler<int>;
            public sealed class Repo<T> : IHandler<T>;
            public interface INotifier<T>;
            public sealed class Auditing<T>(INotifier<T> inner) : INotifier<T>;
            public sealed class CountNotifier : INotifier<int>;
            public interface IGauge<T>;
            public sealed class Valued<T>(IGauge<T> inner) : IGauge<T> where T : struct;
            public sealed class Unmanaged<T>(IGauge<T> inner) : IGauge<T> where T : unmanaged;
            public sealed class Constructible<T>(IGauge<T> inner) : IGauge<T> where T : new();
            public readonly record struct Labelled(string Label);
            public sealed class Reading;
            public sealed class HiddenReading { private HiddenReading() { } }
            public sealed class Sample(int value);
            public sealed class IntGauge : IGauge<int>;
            public sealed class NullableIntGauge : IGauge<int?>;
            public sealed class LabelledGauge : IGauge<Labelled>;
            public sealed class TextGauge : IGauge<string>;
            public sealed class ReadingGauge : IGauge<Reading>;
            public sealed class HiddenReadingGauge : IGauge<HiddenReading>;
            public sealed class SampleGauge : IGauge<Sample>;
            public abstract class HandlerBase;
            public sealed class OrderHandler : HandlerBase;
            public sealed class LoggingHandler(HandlerBase inner) : HandlerBase;
            public interface ICacheable;
            public interface IQuery<T>;
            public class PlainQuery;
            public sealed class PlainQueryHandler : IQuery<PlainQuery>;
            public sealed class Caching<T>(IQuery<T> inner) : IQuery<T> where T : ICacheable;
            public class Price;
            public class Cents { public static implicit operator Price(Cents cents) => new(); }
            public interface IPriced<T>;
            public sealed class CentsPriced : IPriced<Cents>;
            public sealed class Rounding<T>(IPriced<T> inner) : IPriced<T> where T : Price;
            public interface IUnused<T>;
            public sealed class UnusedLogging<T>(IUnused<T> inner) : IUnused<T>;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), Lifetime = ServiceLifetime.Scoped)]
                [Scan(AssignableTo = typeof(IHandler<>), NotTypeNameFilter = "*Logging")]
                [DecorateChain(typeof(IGreeter), typeof(Shouting), typeof(Exclaiming))]
                [Decorate(typeof(IGreeter), typeof(Exclaiming), ServiceKey = "loud")]
                [DecorateChain(typeof(IHandler<>), typeof(Timing<>), typeof(Logging<>))]
                [Scan(AssignableTo = typeof(INotifier<>))]
                [Decorate(typeof(INotifier<int>), typeof(Auditing<>))]
                public static partial IServiceCollection Add(this IServiceCollection services);

                [Scan(AssignableTo = typeof(IGreeter))]
                [Decorate(typeof(INotifier<>), typeof(Auditing<>))]
                [Decorate(typeof(IGreeter), typeof(Retrying))]
                public static partial IServiceCollection AddAudited(this IServiceCollection services);

                [Scan(AssignableTo = typeof(IHandler<string>), NotTypeNameFilter = "*Logging")]
                [Decorate(typeof(IHandler<string>), typeof(StringHandlerLogging))]
                public static partial IServiceCollection AddStringHandlers(this IServiceCollection services);

                [DecorateChain(typeof(IGauge<>), typeof(Valued<>), typeof(Unmanaged<>), typeof(Constructible<>))]
                public static partial IServiceCollection AddGauged(this IServiceCollection services);

                [Scan(TypeNameFilter = "*OrderHandler", AsTypes = new[] { typeof(HandlerBase) })]
                [Decorate(typeof(HandlerBase), typeof(LoggingHandler))]
                public static partial IServiceCollection AddHandlers(this IServiceCollection services);

                [Scan(AssignableTo = typeof(IQuery<>))]
                [Decorate(typeof(IQuery<>), typeof(Caching<>))]
                [Scan(AssignableTo = typeof(IPriced<>))]
                [Decorate(typeof(IPriced<>), typeof(Rounding<>))]
                public static partial IServiceCollection AddQueries(this IServiceCollection services);

                [TryDecorateChain(typeof(IUnused<>), typeof(UnusedLogging<>))]
                public static partial IServiceCollection AddOptionalChain(this IServiceCollection services);

                [Scan(AssignableTo = typeof(IGreeter))]
                public static partial void AddWithExtras(IServiceCollection services, ref int a, in int b, ref readonly int c, params string[] tags);

                [Scan(AssignableTo = typeof(IGreeter))]
                public static partial void AddToKeyword(IServiceCollection @class);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void EachInvalidMethodNamesTheConditionItBreaks()
    {
        const string declaration = """
            public static partial class Registrations
            {
                [Scan] public static void NotPartial(IServiceCollection services) { }
                [Scan] public static partial void Implemented(IServiceCollection services);
                public static partial void Implemented(IServiceCollection services) { }
                [Scan] public static partial void Generic<T>(IServiceCollection services);
                [Scan] public static partial int WrongReturn(IServiceCollection services);
                [Scan] public static partial void NoServices(int count);
                [Scan] public static partial void OutParameter(IServiceCollection services, out int count);
            }
            """;

        List<Diagnostic> invalid = [.. GeneratorHarness.Run(Preamble + declaration).Where(diagnostic => diagnostic.Id == "LAM001")];

        Assert.Equal(6, invalid.Count);
        Assert.Equal(6, invalid.Select(diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture)).Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData("[Decorate(typeof(IGreeter), typeof(Loud))] public static partial void Decorate(IServiceCollection services);")]
    [InlineData("[Include(typeof(Profile))] public static partial void Decorate(IServiceCollection services);")]
    public void DecoratorLeftOutOfAScanIsNotReportedWhenAnotherMethodAppliesIt(string decorating)
    {
        string declaration = $$"""
            public sealed class Loud(IGreeter inner) : IGreeter;
            [TryDecorateChain(typeof(IGreeter), typeof(Loud))]
            public static class Profile;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
                {{decorating}}
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void ScanInAnIncludedProfileMayRegisterNothing()
    {
        const string declaration = """
            [Scan(AssignableTo = typeof(IDisposable))]
            public static class Profile;
            public static partial class Registrations
            {
                [Include(typeof(Profile))] public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void ScanThatRegistersNothingIsReportedAtThatScan()
    {
        const string declaration = """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter))]
                [Scan(AssignableTo = typeof(IDisposable))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        Diagnostic diagnostic = Assert.Single(GeneratorHarness.Run(Preamble + declaration));

        Assert.Equal("LAM015", diagnostic.Id);
        Assert.Contains("IDisposable", SourceText(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void DecoratorParameterResolvedByKeyIsNotReportedAsAPlainValue()
    {
        const string declaration = """
            public sealed class Prefixing(IGreeter inner, [FromKeyedServices("prefix")] string prefix) : IGreeter;
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter))]
                [Decorate(typeof(IGreeter), typeof(Prefixing))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Theory]
    [InlineData("As = RegisterAs.Self")]
    [InlineData("AsTypes = new[] { typeof(IGreeter) }")]
    [InlineData("NotAsInterfaces = new[] { typeof(IGreeter) }")]
    [InlineData("Lifetime = ServiceLifetime.Scoped")]
    [InlineData("ServiceKey = \"greeting\"")]
    [InlineData("Strategy = RegistrationStrategy.Skip")]
    public void RegistrationMemberSetBesideAHandlerIsReportedWithTheMembersAHandlerReplaces(string member)
    {
        string declaration = $$"""
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), Handler = nameof(Register), {{member}})]
                public static partial void Add(IServiceCollection services);
                private static void Register<T>(IServiceCollection services) { }
            }
            """;

        Diagnostic diagnostic = Assert.Single(GeneratorHarness.Run(Preamble + declaration), diagnostic => diagnostic.Id == "LAM020");

        Assert.Equal(
            "Scan handler 'Register' cannot be called: it replaces registration, so As, AsTypes, NotAsInterfaces, Lifetime, ServiceKey and Strategy cannot be set with it",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ServiceCollectionDefinedInTwoAssembliesIsReported()
    {
        const string library = """
            namespace Microsoft.Extensions.DependencyInjection;

            public interface IServiceCollection;
            """;

        Assert.Contains(GeneratorHarness.Run(Preamble + Registrations, library), diagnostic => diagnostic.Id == "LAM019");
    }

    private static string SourceText(Diagnostic diagnostic) =>
        diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan);

    private static IEnumerable<string> DiagnosticsPageHeadingSlugs() =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "diagnostics.md"))
            .Where(line => line.StartsWith("## ", StringComparison.Ordinal))
            .Select(line => new string(
                [
                    .. line[3..].ToLowerInvariant()
                        .Where(character => char.IsLetterOrDigit(character) || character is ' ' or '-')
                        .Select(character => character == ' ' ? '-' : character),
                ]));
}
