using System.Collections.Generic;
using System.Threading;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>Registers the classes a <c>[Scan]</c> selects, leaving out each class that decorates a service it would be
/// registered as.</summary>
internal sealed class ScanRegistrar(Compilation compilation, List<Diagnostic> diagnostics, CancellationToken cancellationToken)
{
    private readonly ServiceTypeResolver _resolver = new(compilation, diagnostics, cancellationToken);
    private readonly ServiceInterfaces _interfaces = new(compilation);
    private readonly SelfReference _selfReference = new(compilation);

    public ScanResult Register(ScanRule rule, ScanSelection selection)
    {
        var registrationsFor = new ScanRegistrations(rule, selection.AssignableTargets, diagnostics);
        var registrations = new List<Registration>();
        var skipped = new List<string>();
        var leftOut = new List<LeftOutDecorator>();
        foreach (INamedTypeSymbol type in selection.Types)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (Registration registration in registrationsFor.For(type, _resolver, _interfaces))
            {
                if (SelfReference.TakesDirectly(type, registration.ServiceType))
                {
                    skipped.Add($"Not registered: {type.Short()} as {registration.ServiceType.Short()}, which its constructor takes, so it decorates one");
                    leftOut.Add(new LeftOutDecorator(type, registration.ServiceType));
                    continue;
                }

                if (_selfReference.WrapperTaking(type, registration.ServiceType) is { } wrapper)
                {
                    diagnostics.Add(Diagnostic.Create(
                        Diagnostics.ScannedClassResolvesItself, rule.Location, type.Short(), registration.ServiceType.Short(), wrapper.Short()));
                }

                registrations.Add(registration);
            }
        }

        return new ScanResult(registrations, [], skipped) { LeftOutAsDecorators = leftOut };
    }
}
