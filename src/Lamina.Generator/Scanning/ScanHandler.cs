using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>A generated call to a scan's <c>Handler</c> for one selected class.</summary>
internal sealed record HandlerCall(IMethodSymbol Handler, INamedTypeSymbol Type)
{
    public string Statement(string services) =>
        $"{Handler.ContainingType.FullName()}.{Handler.Name}<{Type.FullName()}>({services});";
}

/// <summary>Passes the classes a <c>[Scan]</c> selects to the method it names as its <c>Handler</c>.</summary>
/// <remarks>The handler is a static void method on the type that declared the scan, with one type parameter and one
/// <c>IServiceCollection</c> parameter. A class outside the type parameter's constraints is not passed to it, so the
/// constraints filter the scan as Scrutor's predicates would.</remarks>
internal sealed class ScanHandler(
    Compilation compilation,
    INamedTypeSymbol serviceCollection,
    INamedTypeSymbol within,
    List<Diagnostic> diagnostics,
    CancellationToken cancellationToken)
{
    public ScanResult Calls(ScanRule rule, string name, IEnumerable<INamedTypeSymbol> candidates)
    {
        if (Resolve(rule, name) is not { } handler)
        {
            return new ScanResult([], [], []);
        }

        var calls = new List<HandlerCall>();
        var skipped = new List<string>();
        foreach (INamedTypeSymbol type in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Takes(handler, type))
            {
                calls.Add(new HandlerCall(handler, type));
            }
            else
            {
                skipped.Add($"Not passed to {handler.Name}: {type.Short()}, an open generic or outside its constraints");
            }
        }

        return new ScanResult([], calls, skipped);
    }

    private IMethodSymbol? Resolve(ScanRule rule, string name)
    {
        IMethodSymbol? handler = rule.Holder.GetMembers(name).OfType<IMethodSymbol>()
            .FirstOrDefault(method => IsHandlerShaped(method, serviceCollection));

        // Stryker disable String : diagnostic message text
        string? problem = handler switch
        {
            null => $"'{rule.Holder.Short()}' has no static void method of that name with one type parameter and one IServiceCollection parameter",
            _ when !compilation.IsSymbolAccessibleWithin(handler, within) => $"it is not accessible from '{within.Short()}'",
            _ when rule.Attribute.NamedArguments.Any(argument => ScanRegistrations.IsReplacedByHandler(argument.Key)) =>
                $"it replaces registration, so {ScanRegistrations.MembersReplacedByHandler} cannot be set with it",
            _ => null,
        };
        // Stryker restore String

        if (problem is not null)
        {
            diagnostics.Add(Diagnostic.Create(Diagnostics.InvalidScanHandler, rule.Location, name, problem));
            return null;
        }

        return handler;
    }

    private bool Takes(IMethodSymbol handler, INamedTypeSymbol type) =>
        !type.IsOpenGenericDefinition()
        && GenericConstraints.AreSatisfied(compilation, handler.TypeParameters, ImmutableArray.Create<ITypeSymbol>(type));

    private static bool IsHandlerShaped(IMethodSymbol method, INamedTypeSymbol serviceCollection) =>
        method is { IsStatic: true, ReturnsVoid: true, TypeParameters.Length: 1, Parameters.Length: 1 }
        && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, serviceCollection);
}
