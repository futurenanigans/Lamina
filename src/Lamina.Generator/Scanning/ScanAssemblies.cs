using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Rules;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>Where a <c>[Scan]</c> takes its classes from: whole assemblies, and the types it lists one by one.</summary>
/// <remarks>The declaring compilation is scanned only when the rule names no source at all. An assembly's dependencies
/// are the assemblies its module references, as Scrutor reads them from metadata at run time; for the declaring
/// compilation that is every reference passed to the compiler, used or not.</remarks>
internal static class ScanAssemblies
{
    public static IEnumerable<IAssemblySymbol> Of(ScanRule rule, Compilation compilation)
    {
        INamedTypeSymbol? assemblyOf = rule.NamedType(AttributeMembers.FromAssemblyOf);
        INamedTypeSymbol? dependenciesOf = rule.NamedType(AttributeMembers.FromAssemblyDependenciesOf);
        string? nameFilter = rule.NamedString(AttributeMembers.AssemblyNameFilter);

        if (assemblyOf is null && dependenciesOf is null && nameFilter is null)
        {
            return ListedTypes(rule).Count > 0 ? [] : [compilation.Assembly];
        }

        var assemblies = new List<IAssemblySymbol>();
        if (assemblyOf is not null)
        {
            assemblies.Add(assemblyOf.ContainingAssembly);
        }

        if (dependenciesOf is not null)
        {
            assemblies.Add(dependenciesOf.ContainingAssembly);
            assemblies.AddRange(dependenciesOf.ContainingAssembly.Modules.SelectMany(module => module.ReferencedAssemblySymbols));
        }

        if (ScanFilter.WildcardRegex(nameFilter) is { } regex)
        {
            assemblies.AddRange(
                new[] { compilation.Assembly }
                    .Concat(compilation.SourceModule.ReferencedAssemblySymbols)
                    .Where(assembly => regex.IsMatch(assembly.Name)));
        }

        return assemblies.Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default);
    }

    public static IReadOnlyList<INamedTypeSymbol> ListedTypes(ScanRule rule) => rule.NamedTypes(AttributeMembers.FromTypes);

    public static IEnumerable<IAssemblySymbol> Holding(ScanRule rule, Compilation compilation) =>
        Of(rule, compilation)
            .Concat(ListedTypes(rule).Select(type => type.ContainingAssembly))
            .Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default);
}
