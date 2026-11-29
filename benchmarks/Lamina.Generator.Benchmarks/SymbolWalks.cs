using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Benchmarks;

/// <summary>Walks over the named types of an assembly through the public symbol API alone, as reference points for
/// what reading every type of a new compilation costs before a generator does anything with them.</summary>
/// <remarks><see cref="ThroughMembers"/> and <see cref="SortedByDisplayString"/> repeat what the generator's
/// <c>TypeCatalog.TypesIn</c> does: recurse through <c>GetMembers()</c>, keep the types that can be referenced by name
/// and order them by display string.</remarks>
internal static class SymbolWalks
{
    public static IEnumerable<INamedTypeSymbol> ThroughTypeMembers(INamespaceOrTypeSymbol container)
    {
        IEnumerable<INamespaceOrTypeSymbol> children = container is INamespaceSymbol @namespace
            ? @namespace.GetNamespaceMembers().Concat<INamespaceOrTypeSymbol>(@namespace.GetTypeMembers())
            : container.GetTypeMembers();

        foreach (INamespaceOrTypeSymbol child in children)
        {
            if (child is INamedTypeSymbol type)
            {
                yield return type;
            }

            foreach (INamedTypeSymbol inner in ThroughTypeMembers(child))
            {
                yield return inner;
            }
        }
    }

    public static IEnumerable<INamedTypeSymbol> ThroughMembers(INamespaceOrTypeSymbol container)
    {
        foreach (ISymbol member in container.GetMembers())
        {
            if (member is INamedTypeSymbol type)
            {
                yield return type;
            }

            if (member is INamespaceOrTypeSymbol nested)
            {
                foreach (INamedTypeSymbol inner in ThroughMembers(nested))
                {
                    yield return inner;
                }
            }
        }
    }

    public static List<INamedTypeSymbol> SortedByDisplayString(INamespaceOrTypeSymbol container) =>
        [
            .. ThroughMembers(container)
                .Where(type => type.CanBeReferencedByName)
                .OrderBy(type => type.ToDisplayString(), StringComparer.Ordinal),
        ];

    /// <summary>What a scan by an open generic interface must read: every class's interfaces, and the constructor
    /// parameter types of the classes that implement it.</summary>
    public static int InterfacesAndConstructorsOfImplementers(INamespaceOrTypeSymbol container, string interfaceName)
    {
        int read = 0;
        foreach (INamedTypeSymbol type in ThroughTypeMembers(container))
        {
            if (type.TypeKind != TypeKind.Class || !type.AllInterfaces.Any(implemented => implemented.Name == interfaceName))
            {
                continue;
            }

            read += type.InstanceConstructors.Sum(constructor => constructor.Parameters.Count(parameter => parameter.Type is not null));
        }

        return read;
    }
}
