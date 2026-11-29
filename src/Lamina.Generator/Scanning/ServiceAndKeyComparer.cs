using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>Compares a service type and the expression of its key as one service identity.</summary>
internal sealed class ServiceAndKeyComparer : IEqualityComparer<(INamedTypeSymbol ServiceType, string? Key)>
{
    public static ServiceAndKeyComparer Instance { get; } = new();

    public bool Equals((INamedTypeSymbol ServiceType, string? Key) x, (INamedTypeSymbol ServiceType, string? Key) y) =>
        SymbolEqualityComparer.Default.Equals(x.ServiceType, y.ServiceType) && string.Equals(x.Key, y.Key, StringComparison.Ordinal);

    public int GetHashCode((INamedTypeSymbol ServiceType, string? Key) obj) =>
        SymbolEqualityComparer.Default.GetHashCode(obj.ServiceType) ^ (obj.Key is null ? 0 : StringComparer.Ordinal.GetHashCode(obj.Key));
}
