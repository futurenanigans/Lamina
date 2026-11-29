using System.Collections.Generic;
using Lamina.Generator.Emission;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

internal enum Lifetime
{
    Singleton = 0,
    Scoped = 1,
    Transient = 2,
}

internal enum Strategy
{
    Append = 0,
    Skip = 1,
    Throw = 2,
    ReplaceServiceType = 3,
    ReplaceImplementationType = 4,
    ReplaceAll = 5,
}

/// <remarks>A <c>ForwardToSelf</c> registration resolves the implementation's own registration instead of constructing
/// another instance, which is how <c>SelfWithInterfaces</c> shares one instance between a class and its interfaces.</remarks>
internal sealed record Registration(
    INamedTypeSymbol ServiceType,
    INamedTypeSymbol ImplementationType,
    Lifetime Lifetime,
    string? KeyExpression,
    Strategy Strategy,
    bool ForwardToSelf)
{
    private const string Di = CSharpSyntax.DependencyInjection;

    public string Statement(string services) =>
        Strategy == Strategy.Append
            ? $"{services}.Add({Descriptor()});"
            : $"{CSharpSyntax.Generated}.GeneratedRegistration.Add({services}, {Descriptor()}, global::Lamina.RegistrationStrategy.{Strategy});";

    private string Descriptor()
    {
        string service = $"typeof({ServiceType.TypeOfOperand()})";
        string implementation = ImplementationType.TypeOfOperand();
        string lifetime = $"{Di}.ServiceLifetime.{Lifetime}";

        return (ForwardToSelf, KeyExpression) switch
        {
            (true, null) => $"new {Di}.ServiceDescriptor({service}, static provider => {Di}.ServiceProviderServiceExtensions.GetRequiredService<{implementation}>(provider), {lifetime})",
            (true, { } key) => $"new {Di}.ServiceDescriptor({service}, {key}, static (provider, key) => {Di}.ServiceProviderKeyedServiceExtensions.GetRequiredKeyedService<{implementation}>(provider, key), {lifetime})",
            (false, null) => $"new {Di}.ServiceDescriptor({service}, typeof({implementation}), {lifetime})",
            (false, { } key) => $"new {Di}.ServiceDescriptor({service}, {key}, typeof({implementation}), {lifetime})",
        };
    }
}

/// <remarks>Skipped classes are listed in the generated code, so a class missing from the registrations can be traced
/// to the rule that left it out.</remarks>
internal sealed record ScanResult(IReadOnlyList<Registration> Registrations, IReadOnlyList<HandlerCall> HandlerCalls, IReadOnlyList<string> Skipped)
{
    public IReadOnlyList<LeftOutDecorator> LeftOutAsDecorators { get; init; } = [];

    public bool RegistersNothing => Registrations.Count == 0 && HandlerCalls.Count == 0;

    public bool IsEmpty => RegistersNothing && Skipped.Count == 0;
}

/// <summary>A class a scan did not register as a service because one of its public constructors takes that
/// service.</summary>
internal sealed record LeftOutDecorator(INamedTypeSymbol Type, INamedTypeSymbol ServiceType);
