using Xunit;

namespace Lamina.Generator.Tests;

public class EmissionTests
{
    private const string Preamble = """
        using Microsoft.Extensions.DependencyInjection;
        using Lamina;

        namespace App;

        public interface IGreeter;
        public sealed class Greeter : IGreeter;

        """;

    public static TheoryData<string> Containers =>
    [
        """
        public partial record struct Setup
        {
            [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
        }
        """,
        """
        public partial record Setup
        {
            [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
        }
        """,
        """
        public ref partial struct Setup
        {
            [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
        }
        """,
        """
        public partial struct Setup
        {
            [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
        }
        public sealed class Holder
        {
            public Setup Value;
        }
        """,
        """
        public partial interface ISetup
        {
            [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
        }
        """,
        """
        public static partial class Outer
        {
            public partial struct Setup
            {
                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
            }
        }
        """,
    ];

    [Fact]
    public void RegistrationClassInTheGlobalNamespaceCompiles()
    {
        const string source = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            public interface IGlobalGreeter;
            public sealed class GlobalGreeter : IGlobalGreeter;

            public static partial class Registrations
            {
                [Scan(InNamespacesOf = new[] { typeof(GlobalGreeter) }, AssignableTo = typeof(IGlobalGreeter))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(source));
    }

    [Fact]
    public void ClassWhoseNonPublicConstructorTakesTheServiceIsRegistered()
    {
        const string source = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public interface INode;
            public sealed class Node : INode
            {
                public Node() { }
                private Node(INode parent) { }
            }

            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(INode))] public static partial void Add(IServiceCollection services);
            }
            """;

        (string _, string text) = Assert.Single(GeneratorHarness.Generate(source));

        Assert.Contains("global::App.Node", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Not registered", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ClassNestedInAGenericClassIsLeftOutOfAScanThatRegistersClassesAsThemselves()
    {
        const string source = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public class Cache<T>
            {
                public class Entry { }
            }
            public class Host
            {
                public class Part { }
            }
            public sealed class Foo;

            public static partial class Registrations
            {
                [Scan] public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(source));
        (string _, string text) = Assert.Single(GeneratorHarness.Generate(source));

        Assert.DoesNotContain("Entry", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::App.Host.Part)", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::App.Foo)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GenericClassNestedInAGenericClassIsNotRegisteredAgainstAServiceOfSmallerArity()
    {
        const string source = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public interface IH<T>;
            public class Outer<T>
            {
                public class Inner<U> : IH<U>;
            }
            public sealed class Top<U> : IH<U>;

            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IH<>))] public static partial void Add(IServiceCollection services);
            }
            """;

        (string _, string text) = Assert.Single(GeneratorHarness.Generate(source));

        Assert.DoesNotContain("Inner", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::App.Top<>)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void FileLocalClassAndWhatOnlyItCanNameAreLeftOutOfGeneratedCode()
    {
        const string source = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public interface IFoo;
            public interface IHandler<T>;
            public sealed class Shown : IFoo, IHandler<string>;
            file sealed class Hidden : IFoo, IHandler<Hidden>
            {
                public sealed class Part : IFoo;
            }
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;

            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IFoo))]
                [Scan(AssignableTo = typeof(IHandler<>))]
                [Decorate(typeof(IHandler<>), typeof(Logging<>))]
                public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(source));
        (string _, string text) = Assert.Single(GeneratorHarness.Generate(source));

        Assert.DoesNotContain("Hidden", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::App.Shown)", text, StringComparison.Ordinal);
        Assert.Contains("[typeof(global::App.IHandler<string>)]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ObsoleteClassIsRegisteredWithoutAWarningInGeneratedCode()
    {
        const string source = """
            using System;
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            [Obsolete("Use Current")] public sealed class Old;
            [Obsolete] public sealed class Bare;

            public static partial class Registrations
            {
                [Scan] public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.GeneratedCodeDiagnostics(source));
        (string _, string text) = Assert.Single(GeneratorHarness.Generate(source));

        Assert.Contains("typeof(global::App.Old)", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::App.Bare)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ClassObsoleteAsAnErrorAndWhatItContainsAreLeftOutOfAScan()
    {
        const string source = """
            using System;
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            [Obsolete("Use Current", error: true)]
            public sealed class Gone
            {
                public sealed class Part;
            }
            public sealed class Current;

            public static partial class Registrations
            {
                [Scan] public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.GeneratedCodeDiagnostics(source));
        (string _, string text) = Assert.Single(GeneratorHarness.Generate(source));

        Assert.Contains("typeof(global::App.Current)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("global::App.Gone", text, StringComparison.Ordinal);
        Assert.Contains("// Not registered: Gone, which is marked [Obsolete] as an error", text, StringComparison.Ordinal);
        Assert.Contains("// Not registered: Gone.Part, which is marked [Obsolete] as an error", text, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void RegistrationMethodInAnyPartialTypeKindCompiles(string declaration)
    {
        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void RegistrationMethodInAGenericTypeCompiles()
    {
        const string declaration = """
            public static partial class Registrations<TFirst, TSecond>
            {
                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void OverloadedRegistrationMethodsAllCompile()
    {
        const string declaration = """
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services);

                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services, int unused);

                [Scan(AssignableTo = typeof(IGreeter))] public static partial void Add(IServiceCollection services, string unused);
            }
            """;

        Assert.Empty(GeneratorHarness.Run(Preamble + declaration));
    }

    [Fact]
    public void GeneratedFilesDoNotDependOnTheOrderOfSourceFiles()
    {
        const string registrations = """
            using Microsoft.Extensions.DependencyInjection;
            using Lamina;

            namespace App;

            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), As = RegisterAs.ImplementedInterfaces)]
                [Scan(AssignableTo = typeof(IHandler<>))]
                [Decorate(typeof(IHandler<>), typeof(Logging<>))]
                public static partial void Add(IServiceCollection services);

                [Scan(AssignableTo = typeof(IGreeter))]
                public static partial void AddGreeters(IServiceCollection services);
            }
            """;
        const string first = """
            namespace App;

            public interface IGreeter;
            public interface IHandler<T>;
            public sealed class Zulu : IGreeter, IHandler<string>;
            public sealed class Alpha : IGreeter;
            public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;
            """;
        const string second = """
            namespace App;

            public sealed class Mike : IGreeter, IHandler<int>;
            public sealed class Bravo : IGreeter;
            """;

        Assert.Equal(
            GeneratorHarness.Generate(registrations, first, second),
            GeneratorHarness.Generate(second, first, registrations));
    }

    [Fact]
    public void GeneratedCodeCompilesWithoutWarnings()
    {
        const string declaration = """
            public interface IHandler<T>;
            public sealed class Handler : IHandler<string>;
            public sealed class Logging<T>(IHandler<T> inner, System.IServiceProvider? provider = null) : IHandler<T> where T : class;
            public sealed class Exclaiming(IGreeter inner, int times = 2, string? suffix = null) : IGreeter;
            public sealed class Keyed(IGreeter inner, [FromKeyedServices("other")] IGreeter? other = null) : IGreeter;
            public interface IStore<T>;
            public sealed class Store<T> : IStore<T>;
            public sealed class Uses(IStore<int> numbers, IStore<(int, string)> pairs);
            public static partial class Registrations
            {
                [Scan(AssignableTo = typeof(IGreeter), As = RegisterAs.SelfWithInterfaces, Lifetime = ServiceLifetime.Scoped)]
                [Scan(AssignableTo = typeof(IHandler<>), ServiceKey = "handlers", Strategy = RegistrationStrategy.Skip)]
                [Scan(AssignableTo = typeof(IStore<>), Lifetime = ServiceLifetime.Singleton, ServiceKey = "stores")]
                [DecorateChain(typeof(IGreeter), typeof(Keyed), typeof(Exclaiming))]
                [Decorate(typeof(IHandler<>), typeof(Logging<>), ServiceKey = "handlers")]
                public static partial IServiceCollection Add(this IServiceCollection services, ref int counter, params string[] tags);
            }
            """;

        Assert.Empty(GeneratorHarness.GeneratedCodeDiagnostics(Preamble + declaration));
    }
}
