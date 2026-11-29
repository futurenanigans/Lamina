using Microsoft.Extensions.DependencyInjection;

namespace Lamina.AotSmoke;

internal static class Program
{
    private static int Main()
    {
        using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<IRepository<long>, LongRepository>()
            .AddSmoke()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using IServiceScope scope = provider.CreateScope();
        IServiceProvider services = scope.ServiceProvider;

        List<string> failures = [];

        Check(failures, "Decorate wraps the scanned IGreeter", () =>
        {
            IGreeter greeter = services.GetRequiredService<IGreeter>();
            Expect(greeter is ExclaimingGreeter, $"resolved {greeter.GetType()}");
            Expect(greeter.Greet() == "hello!", greeter.Greet());
        });

        Check(failures, "DecorateChain applies decorators outermost first", () =>
        {
            IPipeline pipeline = services.GetRequiredService<IPipeline>();
            Expect(pipeline is CachingPipeline, $"resolved {pipeline.GetType()}");
            Expect(pipeline.Run() == "cache(validate(core))", pipeline.Run());
        });

        Check(failures, "keyed scan and keyed Decorate", () =>
        {
            IChime chime = services.GetRequiredKeyedService<IChime>(SmokeKeys.Loud);
            Expect(chime is EchoingChime, $"resolved {chime.GetType()}");
            Expect(chime.Ring() == "ding ding", chime.Ring());
            Expect(services.GetService<IChime>() is null, "an unkeyed IChime is registered");
        });

        Check(failures, "open generic registration closed over a reference type", () =>
        {
            IRepository<string> repository = services.GetRequiredService<IRepository<string>>();
            Expect(repository is Repository<string>, $"resolved {repository.GetType()}");
            Expect(repository.Describe() == "repository of String", repository.Describe());
        });

        Check(failures, "open generic registration closed over a value type", () =>
        {
            IRepository<int> repository = services.GetRequiredService<IRepository<int>>();
            Expect(repository is Repository<int>, $"resolved {repository.GetType()}");
            Expect(repository.Describe() == "repository of Int32", repository.Describe());
        });

        Check(failures, "a closed registration made elsewhere wins over the open generic", () =>
        {
            IRepository<long> repository = services.GetRequiredService<IRepository<long>>();
            Expect(repository is LongRepository, $"resolved {repository.GetType()}");
        });

        Check(failures, "open generic decorator over a reference-type closed form", () =>
        {
            IHandler<string> handler = services.GetRequiredService<IHandler<string>>();
            Expect(handler is TracingHandler<string>, $"resolved {handler.GetType()}");
            Expect(handler.Handle("a") == "trace(text a)", handler.Handle("a"));
        });

        Check(failures, "open generic decorator over a value-type closed form", () =>
        {
            IHandler<int> handler = services.GetRequiredService<IHandler<int>>();
            Expect(handler is TracingHandler<int>, $"resolved {handler.GetType()}");
            Expect(handler.Handle(3) == "trace(count 3)", handler.Handle(3));
        });

        if (failures.Count > 0)
        {
            Console.Error.WriteLine($"FAIL: {failures.Count} check(s) failed");
            return 1;
        }

        Console.WriteLine("PASS");
        return 0;
    }

    private static void Check(List<string> failures, string name, Action check)
    {
        try
        {
            check();
            Console.WriteLine($"ok   {name}");
        }
        catch (InvalidOperationException exception)
        {
            failures.Add(name);
            Console.Error.WriteLine($"FAIL {name}");
            Console.Error.WriteLine(exception);
        }
    }

    private static void Expect(bool condition, string actual)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"unexpected: {actual}");
        }
    }
}
