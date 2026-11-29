using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Aot;
using Lamina.Generator.Decorators;
using Lamina.Generator.Emission;
using Lamina.Generator.Rules;
using Lamina.Generator.Scanning;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator;

/// <summary>Generates one registration method: every scan first, then every decoration, then the value-type closed
/// forms of open generic registrations for runtimes without dynamic code.</summary>
internal sealed class MethodGenerator(MethodScans scans, MethodDecorations decorations, ValueTypeClosures closures)
{
    public string Generate(RegistrationMethod method, List<Diagnostic> diagnostics)
    {
        ScanOutcome scanned = scans.Run([.. method.Rules.OfType<ScanRule>()], method.Symbol.ContainingType, diagnostics);
        List<Block> blocks =
        [
            .. scanned.Blocks,
            .. decorations.Plan([.. method.Rules.OfType<DecorateRule>()], method.Symbol, scanned.Sources, diagnostics),
        ];

        if (closures.BlockFor(scanned.Registrations) is { } closed)
        {
            blocks.Add(closed);
        }

        return SourceEmitter.Emit(method, blocks);
    }
}
