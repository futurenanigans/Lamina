using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Lamina.Generator.Decorators;
using Lamina.Generator.Emission;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>What the scans of one registration method produced. <c>Assemblies</c> are the declaring assembly and
/// every assembly a scan read.</summary>
internal sealed record ScanOutcome(
    IReadOnlyList<Block> Blocks,
    IReadOnlyList<Registration> Registrations,
    IReadOnlyList<IAssemblySymbol> Assemblies)
{
    public ClosedFormSources Sources => new(Assemblies, [.. Registrations.Select(registration => registration.ServiceType)]);
}

/// <summary>Runs the scans of a registration method in the order its attributes declare them.</summary>
internal sealed class MethodScans(
    Compilation compilation,
    TypeCatalog catalog,
    INamedTypeSymbol serviceCollection,
    NamedDecorators namedDecorators,
    CancellationToken cancellationToken)
{
    private readonly ObsoleteAsError _obsoleteAsError = new(compilation);

    public ScanOutcome Run(IReadOnlyList<ScanRule> scans, INamedTypeSymbol within, List<Diagnostic> diagnostics)
    {
        var scanner = new TypeScanner(
            new ScanCandidates(compilation, catalog, _obsoleteAsError, within, cancellationToken),
            new ScanRegistrar(compilation, diagnostics, cancellationToken),
            new ScanHandler(compilation, serviceCollection, within, diagnostics, cancellationToken),
            namedDecorators,
            diagnostics);
        var blocks = new List<Block>();
        var registrations = new List<Registration>();
        foreach (ScanRule scan in scans)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ScanResult result = scanner.Scan(scan);
            registrations.AddRange(result.Registrations);
            if (!result.IsEmpty)
            {
                blocks.Add(new ScanBlock(scan, result));
            }
        }

        return new ScanOutcome(
            blocks,
            registrations,
            [
                .. new[] { compilation.Assembly }
                    .Concat(scans.SelectMany(scan => ScanAssemblies.Holding(scan, compilation)))
                    .Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default),
            ]);
    }
}
