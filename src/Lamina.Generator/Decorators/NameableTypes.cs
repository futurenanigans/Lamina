using System.Collections.Generic;
using Lamina.Generator.Reporting;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>The types that code generated in a registration method's type can name.</summary>
internal sealed class NameableTypes(Compilation compilation, INamedTypeSymbol within, List<Diagnostic> diagnostics)
{
    public bool Contains(ITypeSymbol type) => type.IsNameableWithin(compilation, within);

    public bool ContainsOrReports(INamedTypeSymbol type, Location location)
    {
        if (Contains(type))
        {
            return true;
        }

        diagnostics.Add(Diagnostic.Create(Diagnostics.TypeNotAccessible, location, type.Short(), within.Short()));
        return false;
    }
}
