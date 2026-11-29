using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>Decides which service types a scanned class registers as.</summary>
/// <remarks>An open generic class registers as an open generic service, which the container can close only when the
/// service's type arguments are the class's own type parameters in order; other service types are left out.</remarks>
internal sealed class ServiceTypeResolver(Compilation compilation, List<Diagnostic> diagnostics, CancellationToken cancellationToken)
{
    private readonly ServiceAttributes _serviceAttributes = new(compilation);

    public IEnumerable<INamedTypeSymbol> AssignableTo(INamedTypeSymbol type, IReadOnlyList<INamedTypeSymbol> targets, Location location)
    {
        foreach (INamedTypeSymbol target in targets)
        {
            List<INamedTypeSymbol> serviceTypes = [.. Registrable(type, type.FindAssignable(target))];
            if (serviceTypes.Count == 0)
            {
                diagnostics.Add(Diagnostic.Create(Diagnostics.ServiceTypeNotImplemented, location, type.Short(), target.Short()));
            }

            foreach (INamedTypeSymbol serviceType in serviceTypes)
            {
                yield return serviceType;
            }
        }
    }

    public static IEnumerable<INamedTypeSymbol> ImplementedTargets(INamedTypeSymbol type, IReadOnlyList<INamedTypeSymbol> targets) =>
        targets.SelectMany(target => Registrable(type, type.FindAssignable(target)));

    // A service type and key that a class declares replaces the same pair declared on a base class, so a derived class
    // can change a lifetime it inherits without being registered twice.
    // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Scanning.ScanTests.DerivedClassAddsToTheServicesItsBaseClassesDeclareAndReplacesTheOnesItRepeats"}
    public IEnumerable<Registration> FromServiceAttributes(INamedTypeSymbol type, Strategy strategy, Location fallback)
    {
        var declaredNearer = new HashSet<(INamedTypeSymbol ServiceType, string? Key)>(ServiceAndKeyComparer.Instance);
        foreach (IReadOnlyList<DeclaredService> level in _serviceAttributes.On(type))
        {
            List<Registration> registrations = [.. level.SelectMany(declared => FromServiceAttribute(type, declared, strategy, fallback))];
            foreach (Registration registration in registrations.Where(registration => !declaredNearer.Contains((registration.ServiceType, registration.KeyExpression))))
            {
                yield return registration;
            }

            declaredNearer.UnionWith(registrations.Select(registration => (registration.ServiceType, registration.KeyExpression)));
        }
    }

    private IEnumerable<Registration> FromServiceAttribute(INamedTypeSymbol type, DeclaredService declared, Strategy strategy, Location fallback)
    {
        Location location = declared.Attribute.LocationWithin(compilation, fallback, cancellationToken);
        string? key = KeyExpressions.From(declared.Key, AttributeMembers.ServiceKey, location, diagnostics);

        IEnumerable<INamedTypeSymbol> serviceTypes = declared.ServiceType is null
            ? new[] { type }.Concat(Registrable(type, type.AllInterfaces.Concat(type.BaseTypes().Where(baseType => baseType.SpecialType != SpecialType.System_Object))))
            : AssignableTo(type, [declared.ServiceType], location);

        return serviceTypes.Select(serviceType => new Registration(serviceType, type, declared.Lifetime, key, strategy, ForwardToSelf: false));
    }

    private static IEnumerable<INamedTypeSymbol> Registrable(INamedTypeSymbol type, IEnumerable<INamedTypeSymbol> serviceTypes) =>
        type.IsOpenGenericDefinition()
            ? serviceTypes.Where(serviceType => ClosesOverOwnParameters(type, serviceType)).Select(serviceType => serviceType.OriginalDefinition)
            : serviceTypes;

    public static bool ClosesOverOwnParameters(INamedTypeSymbol implementation, INamedTypeSymbol service) =>
        SymbolEqualityComparer.Default.Equals(implementation, service)
        || (service.IsGenericType
            && service.TypeArguments.Length == implementation.TypeParameters.Length
            && service.TypeArguments.Zip(implementation.TypeParameters, SymbolEqualityComparer.Default.Equals).All(same => same));
}
