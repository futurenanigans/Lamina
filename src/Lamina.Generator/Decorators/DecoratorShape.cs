using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>A decorator checked against the service it decorates.</summary>
/// <remarks><c>Inner</c> is the service as the decorator's constructor names it, in the decorator's own type
/// parameters; <c>ArgumentPositions</c> gives, for each of those parameters, its position among the service's type
/// arguments, which is how a closed service type closes the decorator.</remarks>
internal sealed record DecoratorShape(
    INamedTypeSymbol Service,
    INamedTypeSymbol Decorator,
    INamedTypeSymbol Inner,
    IReadOnlyList<int> ArgumentPositions,
    IMethodSymbol Constructor)
{
    public INamedTypeSymbol? CloseFor(INamedTypeSymbol closedService, Compilation compilation)
    {
        if (!Decorator.IsOpenGenericDefinition())
        {
            return Decorator;
        }

        ImmutableArray<ITypeSymbol> arguments = [.. ArgumentPositions.Select(position => closedService.TypeArguments[position])];

        return GenericConstraints.AreSatisfied(compilation, Decorator, arguments) ? Decorator.Construct([.. arguments]) : null;
    }
}

/// <summary>Validates a decoration rule and finds the constructor generated code calls.</summary>
internal sealed class DecoratorShapeReader(NameableTypes nameable, DecoratorConstructors constructors, List<Diagnostic> diagnostics)
{
    public DecoratorShape? Read(DecorateRule rule)
    {
        if (rule.ServiceType is not { } service
            || rule.DecoratorType is not { } decorator
            || !nameable.ContainsOrReports(service, rule.Location)
            || !nameable.ContainsOrReports(decorator, rule.Location))
        {
            return null;
        }

        if (service.IsOpenGenericDefinition() && !decorator.IsOpenGenericDefinition())
        {
            Report(Diagnostics.ClosedDecoratorForOpenService, rule.Location, decorator.Short(), service.Short());
            return null;
        }

        if (new[] { service, decorator }.FirstOrDefault(IsOpenGenericNestedInGenericType) is { } nested)
        {
            Report(Diagnostics.OpenGenericNestedInGenericType, rule.Location, nested.ShortWithContainingTypes());
            return null;
        }

        if (InferInner(rule, service, decorator) is not { } inner)
        {
            return null;
        }

        return constructors.Choose(rule, decorator, inner.Type) is { } constructor
            ? new DecoratorShape(service, decorator, inner.Type, inner.Positions, constructor)
            : null;
    }

    private (INamedTypeSymbol Type, IReadOnlyList<int> Positions)? InferInner(DecorateRule rule, INamedTypeSymbol service, INamedTypeSymbol decorator)
    {
        bool openDecorator = decorator.IsOpenGenericDefinition();
        List<INamedTypeSymbol> implemented = decorator is { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false }
            ? [.. decorator.FindAssignable(openDecorator ? service.OriginalDefinition : service)]
            : [];

        if (implemented.Count == 0)
        {
            Report(Diagnostics.DecoratorDoesNotImplementService, rule.Location, decorator.Short(), service.Short());
            return null;
        }

        if (!openDecorator)
        {
            return (service, []);
        }

        List<INamedTypeSymbol> inferable = [.. implemented.Where(candidate => CoversTypeParameters(decorator, candidate))];
        if (inferable.Count != 1 || !service.IsGenericType)
        {
            Report(Diagnostics.DecoratorTypeParametersNotInferable, rule.Location, decorator.Short(), service.Short());
            return null;
        }

        INamedTypeSymbol inner = inferable[0];
        return (inner, [.. decorator.TypeParameters.Select(parameter => inner.TypeArguments.IndexOf(parameter, SymbolEqualityComparer.Default))]);
    }

    private static bool IsOpenGenericNestedInGenericType(INamedTypeSymbol type) =>
        type.IsOpenGenericDefinition() && type.ContainingType is { IsGenericType: true };

    private static bool CoversTypeParameters(INamedTypeSymbol decorator, INamedTypeSymbol implemented)
    {
        var used = new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default);
        foreach (ITypeSymbol argument in implemented.TypeArguments)
        {
            if (argument is not ITypeParameterSymbol parameter
                || !SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, decorator)
                || !used.Add(parameter))
            {
                return false;
            }
        }

        return used.Count == decorator.TypeParameters.Length;
    }

    private void Report(DiagnosticDescriptor descriptor, Location location, params object[] arguments) =>
        diagnostics.Add(Diagnostic.Create(descriptor, location, arguments));
}
