using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>The base classes and interfaces a type can be used as. An open generic definition as the target matches
/// every closed form of it.</summary>
internal static class Assignability
{
    public static IEnumerable<INamedTypeSymbol> BaseTypes(this INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            yield return current;
        }
    }

    public static IEnumerable<INamedTypeSymbol> FindAssignable(this INamedTypeSymbol type, INamedTypeSymbol target) =>
        AssignableCandidates(type, target).Where(candidate => candidate.IsFormOf(target));

    public static bool IsAssignableTo(this INamedTypeSymbol type, INamedTypeSymbol target) =>
        AssignableCandidates(type, target).Any(candidate => candidate.IsFormOf(target));

    public static bool IsFormOf(this INamedTypeSymbol candidate, INamedTypeSymbol target) =>
        target.IsOpenGenericDefinition()
            ? SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, target)
            : SymbolEqualityComparer.Default.Equals(candidate, target);

    private static IEnumerable<INamedTypeSymbol> AssignableCandidates(INamedTypeSymbol type, INamedTypeSymbol target) =>
        target.TypeKind == TypeKind.Interface ? type.AllInterfaces : new[] { type }.Concat(type.BaseTypes());
}
