using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Lamina.Generator.Emission;
using Lamina.Generator.Scanning;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Aot;

/// <summary>Closed registrations for the value-type forms of open generic registrations, for runtimes without dynamic
/// code.</summary>
/// <remarks>Microsoft DI closes an open generic registration over a value type by generating code at run time, which
/// NativeAOT cannot do, so it throws. Each closed form the source names gets a closed descriptor instead. They are added
/// with <c>TryAdd</c> so an exact registration made elsewhere still wins, as it does over an open one.</remarks>
internal sealed class ValueTypeClosures(Compilation compilation, CancellationToken cancellationToken)
{
    private readonly NamedClosedForms _named = new(compilation, cancellationToken);

    public Block? BlockFor(IEnumerable<Registration> registrations)
    {
        List<Registration> closed =
        [
            .. registrations
                .Where(registration => registration.ServiceType.IsOpenGenericDefinition() && registration.ImplementationType.IsOpenGenericDefinition())
                .SelectMany(Close)
                .Distinct(),
        ];

        return closed.Count > 0 ? new ValueTypeClosureBlock(closed) : null;
    }

    private IEnumerable<Registration> Close(Registration registration) =>
        _named.WithValueTypeArguments(registration.ServiceType)
            .Where(service => GenericConstraints.AreSatisfied(compilation, registration.ImplementationType, service.TypeArguments))
            .Select(service => registration with
            {
                ServiceType = service,
                ImplementationType = registration.ImplementationType.Construct([.. service.TypeArguments]),
                Strategy = Strategy.Skip,
            });
}

internal sealed record ValueTypeClosureBlock(IReadOnlyList<Registration> Registrations) : Block
{
    public override void WriteTo(CodeWriter writer, string services)
    {
        writer.Line("// Closed forms the container cannot close an open generic into without dynamic code, such as under NativeAOT");
        writer.Line("if (!global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)");
        writer.Line(CSharpSyntax.OpenBrace);
        writer.Indent();
        foreach (Registration registration in Registrations)
        {
            writer.Line(registration.Statement(services));
        }

        writer.Outdent();
        writer.Line(CSharpSyntax.CloseBrace);
    }
}
