using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>Finds the public constructor parameters through which a class would be handed the service it is
/// registered as.</summary>
internal sealed class SelfReference(Compilation compilation)
{
    private readonly ServiceWrappers _wrappers = new(compilation);

    // A class taking the service it implements decorates it; registered as that service it would resolve itself as its own inner.
    // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Pipeline.PipelineTests.DecoratorInTheScannedAssemblyIsNotRegisteredAsAHandler"}
    public static bool TakesDirectly(INamedTypeSymbol type, INamedTypeSymbol service)
    {
        INamedTypeSymbol taken = AsTaken(type, service);

        return PublicConstructorParameterTypes(type).Any(parameterType => SymbolEqualityComparer.Default.Equals(parameterType, taken));
    }

    public ITypeSymbol? WrapperTaking(INamedTypeSymbol type, INamedTypeSymbol service)
    {
        INamedTypeSymbol taken = AsTaken(type, service);

        return PublicConstructorParameterTypes(type).FirstOrDefault(parameterType => _wrappers.Wraps(parameterType, taken));
    }

    private static IEnumerable<ITypeSymbol> PublicConstructorParameterTypes(INamedTypeSymbol type) =>
        type.InstanceConstructors
            .Where(constructor => constructor.DeclaredAccessibility == Accessibility.Public)
            .SelectMany(constructor => constructor.Parameters)
            .Select(parameter => parameter.Type);

    private static INamedTypeSymbol AsTaken(INamedTypeSymbol type, INamedTypeSymbol service) =>
        type.IsOpenGenericDefinition() && service.IsOpenGenericDefinition()
            ? service.Construct([.. type.TypeArguments])
            : service;
}
