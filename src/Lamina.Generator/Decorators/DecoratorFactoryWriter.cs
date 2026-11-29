using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Emission;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Writes the lambda that constructs a decorator around the service it wraps.</summary>
/// <remarks>Parameters resolve as <c>ActivatorUtilities</c> resolves them: from the provider, by key for
/// <c>[FromKeyedServices]</c>, and falling back to the declared default for a parameter that has one.</remarks>
internal sealed class DecoratorFactoryWriter(Compilation compilation, KeyedParameters keyedParameters)
{
    private const string Provider = CSharpSyntax.ProviderParameter;

    public DecoratorFactoryEntry Entry(INamedTypeSymbol closedService, DecoratorShape shape) =>
        new(
            closedService.FullName(),
            shape.CloseFor(closedService, compilation) is { } closedDecorator ? Write(closedService, closedDecorator, shape) : null);

    private string Write(INamedTypeSymbol closedService, INamedTypeSymbol closedDecorator, DecoratorShape shape)
    {
        IMethodSymbol definition = shape.Constructor;
        IMethodSymbol constructor = closedDecorator.InstanceConstructors.Single(candidate =>
            SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, definition.OriginalDefinition));

        IEnumerable<string> arguments = constructor.Parameters.Select((parameter, index) =>
            SymbolEqualityComparer.Default.Equals(definition.Parameters[index].Type, shape.Inner)
                ? $"({closedService.FullName()})inner"
                : Resolve(parameter, definition.Parameters[index]));

        return $"static (inner, {Provider}) => new {closedDecorator.FullName()}({string.Join(CSharpSyntax.Separator, arguments)})";
    }

    private string Resolve(IParameterSymbol parameter, IParameterSymbol definitionParameter)
    {
        string type = parameter.Type.FullName();
        string? fallback = parameter.HasExplicitDefaultValue ? DefaultValue(parameter) : null;

        if (keyedParameters.AttributeOn(definitionParameter) is { } keyed)
        {
            string key = keyed.ConstructorArguments[0].ToCSharpExpression() ?? CSharpSyntax.Null;

            return fallback is null
                ? $"{CSharpSyntax.DependencyInjection}.ServiceProviderKeyedServiceExtensions.GetRequiredKeyedService<{type}>({Provider}, {key})"
                : $"{CSharpSyntax.Generated}.GeneratedActivation.GetKeyedServiceOrDefault<{type}>({Provider}, {key}, {fallback})";
        }

        return fallback is null
            ? $"{CSharpSyntax.DependencyInjection}.ServiceProviderServiceExtensions.GetRequiredService<{type}>({Provider})"
            : $"{CSharpSyntax.Generated}.GeneratedActivation.GetServiceOrDefault<{type}>({Provider}, {fallback})";
    }

    private static string DefaultValue(IParameterSymbol parameter) =>
        parameter.ExplicitDefaultValue switch
        {
            null => "default!",
            string or bool or char => CSharpSyntax.Literal(parameter.ExplicitDefaultValue),
            object value => $"({parameter.Type.FullName()})({CSharpSyntax.Literal(value)})",
        };
}
