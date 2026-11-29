using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

internal sealed record DeclaredService(AttributeData Attribute, INamedTypeSymbol? ServiceType, Lifetime Lifetime, TypedConstant Key);

/// <summary>The attributes a class declares its own registrations with: <c>[Service]</c> and
/// <c>[Service&lt;T&gt;]</c>.</summary>
/// <remarks>A class takes the attributes of its base classes as well as its own, up to the first class that carries
/// <c>[NotService]</c>, which contributes nothing and hides everything above it.</remarks>
internal sealed class ServiceAttributes(Compilation compilation)
{
    private readonly INamedTypeSymbol? _service = compilation.GetTypeByMetadataName("Lamina.ServiceAttribute");
    private readonly INamedTypeSymbol? _genericService = compilation.GetTypeByMetadataName("Lamina.ServiceAttribute`1");
    private readonly INamedTypeSymbol? _notService = compilation.GetTypeByMetadataName("Lamina.NotServiceAttribute");

    /// <summary>The attributes that apply to <paramref name="type"/>, one list per class that carries any, nearest
    /// first.</summary>
    public IEnumerable<IReadOnlyList<DeclaredService>> On(INamedTypeSymbol type)
    {
        foreach (INamedTypeSymbol owner in new[] { type }.Concat(type.BaseTypes()))
        {
            ImmutableArray<AttributeData> attributes = owner.GetAttributes();
            if (attributes.Any(attribute => attribute.Is(_notService)))
            {
                yield break;
            }

            List<DeclaredService> declared =
            [
                .. attributes
                    .Where(attribute => attribute.Is(_service) || attribute.Is(_genericService))
                    .Select(Read),
            ];
            if (declared.Count > 0)
            {
                yield return declared;
            }
        }
    }

    private static DeclaredService Read(AttributeData attribute) =>
        new(
            attribute,
            attribute.AttributeClass is { IsGenericType: true } generic
                ? generic.TypeArguments[0] as INamedTypeSymbol
                : (attribute.ConstructorArguments.FirstOrDefault().Value as INamedTypeSymbol)?.Normalize(),
            Named(attribute, AttributeMembers.Lifetime).Value is int lifetime ? (Lifetime)lifetime : Lifetime.Transient,
            Named(attribute, AttributeMembers.ServiceKey));

    private static TypedConstant Named(AttributeData attribute, string name) =>
        attribute.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value;
}
