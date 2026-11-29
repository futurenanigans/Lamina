using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Checks that generated code can supply the parameters of a decorator's constructor other than the
/// decorated service.</summary>
internal sealed class DecoratorParameters(Compilation compilation, KeyedParameters keyed, List<Diagnostic> diagnostics)
{
    private readonly INamedTypeSymbol? _serviceKey =
        compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.ServiceKeyAttribute");

    private readonly ServiceWrappers _wrappers = new(compilation);
    private readonly PlainValues _plainValues = new(compilation);

    public bool AreSupported(DecorateRule rule, INamedTypeSymbol decorator, IMethodSymbol constructor, INamedTypeSymbol inner)
    {
        bool supported = true;
        foreach (IParameterSymbol parameter in constructor.Parameters.Where(parameter => !SymbolEqualityComparer.Default.Equals(parameter.Type, inner)))
        {
            if (UnsupportedBecause(parameter) is { } problem)
            {
                Report(Diagnostics.UnsupportedDecoratorParameter, rule.Location, parameter.Name, decorator.Short(), problem);
                supported = false;
            }
            else if (_wrappers.Wraps(parameter.Type, inner))
            {
                Report(Diagnostics.DecoratorResolvesItself, rule.Location, parameter.Name, decorator.Short(), parameter.Type.Short(), inner.Short());
                supported = false;
            }
            else if (!parameter.HasExplicitDefaultValue && keyed.AttributeOn(parameter) is null && _plainValues.Contains(parameter.Type))
            {
                Report(Diagnostics.DecoratorParameterNotAService, rule.Location, parameter.Name, decorator.Short(), parameter.Type.Short());
            }
        }

        return supported;
    }

    private string? UnsupportedBecause(IParameterSymbol parameter) =>
        parameter switch
        {
            // Stryker disable String : diagnostic message text
            { RefKind: not RefKind.None } => "ref, in and out parameters are not supported",
            _ when parameter.GetAttributes().Any(attribute => attribute.Is(_serviceKey)) => "decorators are not given a [ServiceKey]",
            _ when keyed.AttributeOn(parameter) is { ConstructorArguments.Length: 0 } => "[FromKeyedServices] must name its key",
            // Stryker restore String
            _ => null,
        };

    private void Report(DiagnosticDescriptor descriptor, Location location, params object[] arguments) =>
        diagnostics.Add(Diagnostic.Create(descriptor, location, arguments));
}
