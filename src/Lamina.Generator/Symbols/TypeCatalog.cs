using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>The types of each assembly and the closed generic forms they implement, read once per generator run and
/// shared by every registration method in it.</summary>
/// <remarks>Nested types are read through <c>GetTypeMembers</c>: <c>GetMembers</c> on a type makes the compiler bind
/// every field, method and property of it, which no scan needs.</remarks>
internal sealed class TypeCatalog(CancellationToken cancellationToken)
{
    private readonly Dictionary<IAssemblySymbol, IReadOnlyList<INamedTypeSymbol>> _types = new(SymbolEqualityComparer.Default);
    private readonly Dictionary<IAssemblySymbol, ILookup<INamedTypeSymbol, INamedTypeSymbol>> _closedForms = new(SymbolEqualityComparer.Default);

    public IReadOnlyList<INamedTypeSymbol> TypesIn(IAssemblySymbol assembly)
    {
        if (!_types.TryGetValue(assembly, out IReadOnlyList<INamedTypeSymbol>? types))
        {
            types = Flatten(assembly.GlobalNamespace)
                .Where(type => type.CanBeReferencedByName)
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal)
                .ToList();
            _types[assembly] = types;
        }

        return types;
    }

    public IEnumerable<INamedTypeSymbol> ClosedFormsIn(IAssemblySymbol assembly, INamedTypeSymbol definition)
    {
        if (!_closedForms.TryGetValue(assembly, out ILookup<INamedTypeSymbol, INamedTypeSymbol>? closedForms))
        {
            closedForms = TypesIn(assembly)
                .Where(type => !type.IsOpenGenericDefinition())
                .SelectMany(type =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    return type.AllInterfaces.Concat(type.BaseTypes());
                })
                .Where(implemented => implemented.IsGenericType && !implemented.ContainsTypeParameters())
                .ToLookup<INamedTypeSymbol, INamedTypeSymbol>(implemented => implemented.OriginalDefinition, SymbolEqualityComparer.Default);
            _closedForms[assembly] = closedForms;
        }

        return closedForms[definition];
    }

    private IEnumerable<INamedTypeSymbol> Flatten(INamespaceOrTypeSymbol container)
    {
        IEnumerable<INamespaceOrTypeSymbol> members = container is INamespaceSymbol @namespace
            ? @namespace.GetMembers()
            : container.GetTypeMembers();

        foreach (INamespaceOrTypeSymbol member in members)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (member is INamedTypeSymbol type)
            {
                yield return type;
            }

            foreach (INamedTypeSymbol inner in Flatten(member))
            {
                yield return inner;
            }
        }
    }
}
