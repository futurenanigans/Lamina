using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>How one <c>[Scan]</c> registers the classes its filter selects, read from the attribute once.</summary>
internal sealed class ScanRegistrations
{
    private const int RegisterAsDefault = 0;
    private const int RegisterAsSelf = 1;
    private const int RegisterAsImplementedInterfaces = 2;
    private const int RegisterAsSelfWithInterfaces = 3;
    private const int RegisterAsMatchingInterface = 4;
    private const int RegisterAsAttributes = 5;

    public const string MembersReplacedByHandler =
        $"{AttributeMembers.As}, {AttributeMembers.AsTypes}, {AttributeMembers.NotAsInterfaces}, {AttributeMembers.Lifetime}, {AttributeMembers.ServiceKey} and {AttributeMembers.Strategy}";

    private readonly Lifetime _lifetime;
    private readonly Strategy _strategy;
    private readonly string? _key;
    private readonly IReadOnlyList<INamedTypeSymbol> _asTypes;
    private readonly IReadOnlyList<INamedTypeSymbol> _excludedInterfaces;
    private readonly IReadOnlyList<INamedTypeSymbol> _assignableTargets;
    private readonly int _mode;
    private readonly Location _location;

    public ScanRegistrations(ScanRule rule, IReadOnlyList<INamedTypeSymbol> assignableTargets, List<Diagnostic> diagnostics)
    {
        _lifetime = (Lifetime)rule.NamedInt(AttributeMembers.Lifetime, (int)Lifetime.Transient);
        _strategy = (Strategy)rule.NamedInt(AttributeMembers.Strategy, (int)Strategy.Append);
        _key = KeyExpressions.From(rule.Named(AttributeMembers.ServiceKey), AttributeMembers.ServiceKey, rule.Location, diagnostics);
        _asTypes = rule.NamedTypes(AttributeMembers.AsTypes);
        _excludedInterfaces = rule.NamedTypes(AttributeMembers.NotAsInterfaces);
        _assignableTargets = assignableTargets;
        _mode = rule.NamedInt(AttributeMembers.As, RegisterAsDefault);
        _location = rule.Location;
    }

    public static bool IsReplacedByHandler(string member) => member
        is AttributeMembers.As
        or AttributeMembers.AsTypes
        or AttributeMembers.NotAsInterfaces
        or AttributeMembers.Lifetime
        or AttributeMembers.ServiceKey
        or AttributeMembers.Strategy;

    public IEnumerable<Registration> For(INamedTypeSymbol type, ServiceTypeResolver resolver, ServiceInterfaces interfaces)
    {
        if (_asTypes.Count > 0)
        {
            return Describe(type, resolver.AssignableTo(type, _asTypes, _location));
        }

        return _mode switch
        {
            RegisterAsDefault when _assignableTargets.Count > 0 => Describe(type, ServiceTypeResolver.ImplementedTargets(type, _assignableTargets)),
            RegisterAsDefault or RegisterAsSelf => Describe(type, [type]),
            RegisterAsImplementedInterfaces => Describe(type, Kept(interfaces.Of(type))),
            RegisterAsSelfWithInterfaces => Describe(type, [type])
                .Concat(Describe(type, Kept(interfaces.Of(type)), forwardToSelf: !type.IsOpenGenericDefinition())),
            RegisterAsMatchingInterface => Describe(type, Kept(interfaces.Matching(type))),
            RegisterAsAttributes => resolver.FromServiceAttributes(type, _strategy, _location),
            _ => [],
        };
    }

    private IEnumerable<INamedTypeSymbol> Kept(IEnumerable<INamedTypeSymbol> interfaces) =>
        interfaces.Where(candidate => !_excludedInterfaces.Any(candidate.IsFormOf));

    private IEnumerable<Registration> Describe(INamedTypeSymbol implementation, IEnumerable<INamedTypeSymbol> serviceTypes, bool forwardToSelf = false) =>
        serviceTypes.Select(serviceType => new Registration(serviceType, implementation, _lifetime, _key, _strategy, forwardToSelf));
}
