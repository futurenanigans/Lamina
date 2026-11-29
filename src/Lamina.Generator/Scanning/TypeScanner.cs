using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Lamina.Generator.Decorators;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>Turns a <c>[Scan]</c> rule into registrations or handler calls, applying Scrutor's filters to the
/// compilation's symbols.</summary>
internal sealed class TypeScanner(
    ScanCandidates candidates,
    ScanRegistrar registrar,
    ScanHandler handlers,
    NamedDecorators namedDecorators,
    List<Diagnostic> diagnostics)
{
    public ScanResult Scan(ScanRule rule)
    {
        ScanSelection selection = candidates.Select(rule);
        ScanResult result = rule.NamedString(AttributeMembers.Handler) is { } handler
            ? handlers.Calls(rule, handler, selection.Types)
            : registrar.Register(rule, selection);

        if (result.RegistersNothing && !rule.Included)
        {
            diagnostics.Add(Diagnostic.Create(Diagnostics.ScanRegistersNothing, rule.Location));
        }

        diagnostics.AddRange(result.LeftOutAsDecorators
            .Where(leftOut => !namedDecorators.Contains(leftOut.Type))
            .Select(leftOut => Diagnostic.Create(
                Diagnostics.ScannedClassLeftOutAsDecorator, rule.Location, leftOut.Type.Short(), leftOut.ServiceType.Short())));

        return result with
        {
            Skipped =
            [
                .. selection.ObsoleteAsError.Select(type => $"Not registered: {type.ShortWithContainingTypes()}, which is marked [Obsolete] as an error"),
                .. result.Skipped,
            ],
        };
    }
}
