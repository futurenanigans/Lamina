using System.Linq;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Finds the <c>[FromKeyedServices]</c> attribute of a constructor parameter.</summary>
internal sealed class KeyedParameters(Compilation compilation)
{
    private readonly INamedTypeSymbol? _fromKeyedServices =
        compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute");

    public AttributeData? AttributeOn(IParameterSymbol parameter) =>
        parameter.GetAttributes().FirstOrDefault(attribute => attribute.Is(_fromKeyedServices));
}
