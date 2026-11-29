using System.Globalization;

namespace Lamina.Generator.Benchmarks;

internal readonly record struct SourceFile(string Path, string Text);

/// <summary>The rules a synthetic project's registration methods carry. Every shape compiles the same classes against
/// the same references, so two shapes differ only in what the generator is asked to do.</summary>
public enum Shape
{
    Scan,
    ScanAndDecorate,
    ScanAndLibrary,
    Combined,
    CombinedAndOpenGeneric,
}

/// <summary>The text of a synthetic shop application: per group a message, its handler, a service interface and its
/// service, spread over ten feature namespaces with one file per handler and one per service, plus the contracts
/// library the application references.</summary>
/// <remarks>A single registration method scans the whole application; ten scan one feature namespace each. The first
/// method also carries the rules of the shape that apply to the application as a whole.</remarks>
internal static class Sources
{
    public const int Features = 10;
    public const int LibraryClients = 150;

    private const string DecorateRule = "[Decorate(typeof(IHandler<>), typeof(LoggingHandler<>))]";
    private const string LibraryRule = "[Scan(FromAssemblyOf = typeof(IClient), AssignableTo = typeof(IClient), As = RegisterAs.MatchingInterface)]";
    private const string OpenGenericRule = "[Scan(AssignableTo = typeof(IRepository<>), As = RegisterAs.ImplementedInterfaces)]";

    public static SourceFile Handler(int group)
    {
        string id = Id(group);
        string feature = Feature(group % Features);

        return new SourceFile(
            $"{feature}/Message{id}Handler.cs",
            $$"""
            using System.Threading;
            using System.Threading.Tasks;
            using Shop.Contracts;

            namespace Shop.{{feature}};

            public sealed class Message{{id}}
            {
                public int Id { get; init; }

                public string Reference { get; init; } = "";
            }

            public sealed class Message{{id}}Handler(IService{{id}} service) : IHandler<Message{{id}}>
            {
                public async Task<int> HandleAsync(Message{{id}} message, CancellationToken cancellationToken)
                {
                    int count = await service.CountAsync(message.Reference, cancellationToken).ConfigureAwait(false);

                    return count + message.Id;
                }
            }
            """);
    }

    public static SourceFile Service(int group, int revision)
    {
        string id = Id(group);
        string feature = Feature(group % Features);
        string? repository = (group % 50) switch
        {
            7 => "IRepository<int>",
            _ when group % 5 == 0 => $"IRepository<Message{id}>",
            _ => null,
        };
        string constructor = repository is null ? "" : $"({repository} repository)";
        string found = repository is null ? "0" : "(Equals(repository.Find(count), null) ? 0 : 1)";

        return new SourceFile(
            $"{feature}/Service{id}.cs",
            $$"""
            using System;
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Shop.Contracts;

            namespace Shop.{{feature}};

            public interface IService{{id}}
            {
                Task<int> CountAsync(string reference, CancellationToken cancellationToken);
            }

            public sealed class Service{{id}}{{constructor}} : IService{{id}}
            {
                private readonly Dictionary<string, int> _seen = new(StringComparer.Ordinal);

                public Task<int> CountAsync(string reference, CancellationToken cancellationToken)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    _seen.TryGetValue(reference, out int count);
                    _seen[reference] = count + {{Id(revision + 1)}};

                    return Task.FromResult(_seen[reference] + {{found}});
                }
            }
            """);
    }

    public static SourceFile Repository() =>
        new(
            "Data/Repository.cs",
            """
            using Shop.Contracts;

            namespace Shop.Data;

            public sealed class Repository<T> : IRepository<T>
            {
                public T? Find(int id) => default;
            }
            """);

    public static SourceFile AddedHandler() =>
        new(
            $"{Feature(0)}/AddedMessageHandler.cs",
            $$"""
            using System.Threading;
            using System.Threading.Tasks;
            using Shop.Contracts;

            namespace Shop.{{Feature(0)}};

            public sealed class AddedMessage
            {
                public int Id { get; init; }
            }

            public sealed class AddedMessageHandler : IHandler<AddedMessage>
            {
                public Task<int> HandleAsync(AddedMessage message, CancellationToken cancellationToken)
                {
                    return Task.FromResult(message.Id);
                }
            }
            """);

    public static SourceFile Registration(int method, int methods, Shape shape, int revision)
    {
        string name = methods == 1 ? "Shop" : Feature(method);
        string @namespace = methods == 1 ? "Shop.Composition" : $"Shop.{name}";
        string within = methods == 1 ? "" : $"InNamespacesOf = new[] {{ typeof({name}Module) }}, ";
        string[] rules =
        [
            $"[Scan(AssignableTo = typeof(IHandler<>), {within}As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]",
            .. method == 0 ? ApplicationRules(shape) : [],
        ];

        return new SourceFile(
            $"{(methods == 1 ? "Composition" : name)}/{name}Module.cs",
            $$"""
            using Lamina;
            using Microsoft.Extensions.DependencyInjection;
            using Shop.Contracts;
            using Shop.Contracts.Clients;

            namespace {{@namespace}};

            public static partial class {{name}}Module
            {
                {{string.Join("\n    ", rules)}}
                public static partial IServiceCollection Add{{name}}(this IServiceCollection services);

                public static string Describe(int handlers)
                {
                    return "{{name}} registers " + handlers + " handlers, revision {{Id(revision)}}";
                }
            }
            """);
    }

    public static IEnumerable<SourceFile> Library()
    {
        yield return new SourceFile(
            "Contracts.cs",
            """
            using System.Threading;
            using System.Threading.Tasks;

            namespace Shop.Contracts;

            public interface IHandler<TMessage>
            {
                Task<int> HandleAsync(TMessage message, CancellationToken cancellationToken);
            }

            public sealed class LoggingHandler<TMessage>(IHandler<TMessage> inner) : IHandler<TMessage>
            {
                public Task<int> HandleAsync(TMessage message, CancellationToken cancellationToken) =>
                    inner.HandleAsync(message, cancellationToken);
            }

            public interface IRepository<T>
            {
                T? Find(int id);
            }
            """);

        yield return new SourceFile(
            "Clients/IClient.cs",
            """
            namespace Shop.Contracts.Clients;

            public interface IClient
            {
                string Name { get; }
            }
            """);

        for (int client = 0; client < LibraryClients; client++)
        {
            string id = Id(client);
            yield return new SourceFile(
                $"Clients/Client{id}.cs",
                $$"""
                namespace Shop.Contracts.Clients;

                public interface IClient{{id}} : IClient
                {
                    int Call(int argument);
                }

                public sealed class Client{{id}} : IClient{{id}}
                {
                    public string Name => "Client{{id}}";

                    public int Call(int argument) => argument + {{id}};
                }
                """);
        }
    }

    private static string[] ApplicationRules(Shape shape) =>
        shape switch
        {
            Shape.Scan => [],
            Shape.ScanAndDecorate => [DecorateRule],
            Shape.ScanAndLibrary => [LibraryRule],
            Shape.Combined => [DecorateRule, LibraryRule],
            Shape.CombinedAndOpenGeneric => [DecorateRule, LibraryRule, OpenGenericRule],
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, "Unknown shape."),
        };

    private static string Feature(int feature) => "Feature" + feature.ToString("D2", CultureInfo.InvariantCulture);

    private static string Id(int index) => index.ToString("D4", CultureInfo.InvariantCulture);
}
