using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Generator;

/// <summary>A partial method carrying Lamina attributes, checked to be one generated code can implement.</summary>
internal sealed class RegistrationMethod
{
    private const string OneServiceCollection = "it must take exactly one IServiceCollection parameter";

    private readonly CandidateMethod _candidate;

    private RegistrationMethod(CandidateMethod candidate, IParameterSymbol services)
    {
        _candidate = candidate;
        Services = services;
    }

    public IMethodSymbol Symbol => _candidate.Symbol;

    public MethodDeclarationSyntax Syntax => _candidate.Syntax;

    public ImmutableArray<Rule> Rules => _candidate.Rules;

    public IParameterSymbol Services { get; }

    public bool ReturnsServices => !Symbol.ReturnsVoid;

    public static bool TryCreate(
        CandidateMethod candidate,
        INamedTypeSymbol serviceCollection,
        [NotNullWhen(true)] out RegistrationMethod? method,
        [NotNullWhen(false)] out Diagnostic? invalid)
    {
        IMethodSymbol symbol = candidate.Symbol;
        IParameterSymbol? services = null;
        int serviceParameters = 0;
        foreach (IParameterSymbol parameter in symbol.Parameters)
        {
            if (SymbolEqualityComparer.Default.Equals(parameter.Type, serviceCollection))
            {
                services = parameter;
                serviceParameters++;
            }
        }

        string? problem = Problem(symbol, serviceCollection, serviceParameters);
        if (problem is not null || services is null)
        {
            method = null;
            invalid = Diagnostic.Create(
                Diagnostics.InvalidMethod,
                candidate.Syntax.Identifier.GetLocation(),
                symbol.Name,
                problem ?? OneServiceCollection);
            return false;
        }

        method = new RegistrationMethod(candidate, services);
        invalid = null;
        return true;
    }

    private static string? Problem(IMethodSymbol symbol, INamedTypeSymbol serviceCollection, int serviceParameters) =>
        symbol switch
        {
            // Stryker disable String : diagnostic message text
            { IsPartialDefinition: false } => "it must be declared partial and have no body",
            { PartialImplementationPart: not null } => "it already has an implementation",
            { IsGenericMethod: true } => "it must not be generic",
            { ReturnsVoid: false } when !SymbolEqualityComparer.Default.Equals(symbol.ReturnType, serviceCollection) =>
                "it must return void or IServiceCollection",
            _ when serviceParameters != 1 => OneServiceCollection,
            _ when symbol.Parameters.Any(parameter => parameter.RefKind == RefKind.Out) => "it must not have out parameters",
            // Stryker restore String
            _ => null,
        };
}
