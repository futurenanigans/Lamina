using Microsoft.Extensions.DependencyInjection;
using Lamina;

namespace Lamina.MinSdkConsumer;

internal interface IGreeter
{
    string Greet();
}

internal sealed class PlainGreeter : IGreeter
{
    public string Greet() => "hello";
}

internal sealed class ExclaimingGreeter(IGreeter inner) : IGreeter
{
    public string Greet() => $"{inner.Greet()}!";
}

internal static partial class ConsumerRegistrations
{
    [Scan(AssignableTo = typeof(IGreeter))]
    [Decorate(typeof(IGreeter), typeof(ExclaimingGreeter))]
    public static partial IServiceCollection AddGreeting(this IServiceCollection services);
}

internal static class Program
{
    private static int Main()
    {
        using ServiceProvider provider = new ServiceCollection().AddGreeting().BuildServiceProvider();
        IGreeter greeter = provider.GetRequiredService<IGreeter>();
        if (greeter is not ExclaimingGreeter || greeter.Greet() != "hello!")
        {
            Console.Error.WriteLine($"FAIL: resolved {greeter.GetType()} greeting '{greeter.Greet()}'");
            return 1;
        }

        Console.WriteLine("PASS");
        return 0;
    }
}
