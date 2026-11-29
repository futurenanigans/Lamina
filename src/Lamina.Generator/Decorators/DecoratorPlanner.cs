using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Emission;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

internal sealed record DecoratorFactoryEntry(string ServiceType, string? Factory);

internal sealed record DecorationPlan(
    DecorateRule Rule,
    DecoratorShape Shape,
    string? Key,
    string? WhenRegistered,
    IReadOnlyList<DecoratorFactoryEntry> Factories) : Block
{
    public override void WriteTo(CodeWriter writer, string services)
    {
        writer.Line($"// [{Rule.Label}: {Shape.Service.Short()}, {Shape.Decorator.Short()}] from {Rule.Origin}");
        writer.Line($"{CSharpSyntax.Generated}.GeneratedDecoration.Apply(");
        writer.Indent();
        writer.Line($"{services},");
        writer.Line($"new {CSharpSyntax.Generated}.GeneratedDecorator(typeof({Shape.Service.TypeOfOperand()}), typeof({Shape.Decorator.TypeOfOperand()}))");
        writer.Line(CSharpSyntax.OpenBrace);
        writer.Indent();
        writer.Line($"ServiceKey = {Key ?? CSharpSyntax.Null},");
        writer.Line($"WhenRegistered = {WhenRegistered ?? CSharpSyntax.Null},");
        writer.Line($"Required = {CSharpSyntax.Bool(Rule.Required)},");
        writer.Outdent();
        writer.Line(CSharpSyntax.CloseBrace + ",");
        writer.Line($"new global::System.Collections.Generic.Dictionary<global::System.Type, global::System.Func<object, global::System.IServiceProvider, object>?>({Factories.Count})");
        writer.Line(CSharpSyntax.OpenBrace);
        writer.Indent();
        foreach (DecoratorFactoryEntry entry in Factories)
        {
            writer.Line($"[typeof({entry.ServiceType})] = {entry.Factory ?? CSharpSyntax.Null},");
        }

        writer.Outdent();
        writer.Line(CSharpSyntax.CloseBrace + ");");
        writer.Outdent();
    }
}

/// <summary>Builds, for each closed service type a decoration applies to, the constructor call that wraps it.</summary>
/// <remarks>A closed form outside the decorator's generic constraints gets no factory, as Scrutor skips it.</remarks>
internal sealed class DecoratorPlanner(
    ClosedServices closedServices,
    NameableTypes nameable,
    DecoratorShapeReader shapes,
    DecoratorFactoryWriter factories,
    List<Diagnostic> diagnostics)
{
    public DecorationPlan? Plan(DecorateRule rule, ClosedFormSources sources)
    {
        if (shapes.Read(rule) is not { } shape)
        {
            return null;
        }

        INamedTypeSymbol? whenRegistered = rule.NamedType(AttributeMembers.WhenRegistered);
        if (whenRegistered is not null && !nameable.ContainsOrReports(whenRegistered, rule.Location))
        {
            return null;
        }

        return new DecorationPlan(
            rule,
            shape,
            KeyExpressions.From(rule.Named(AttributeMembers.ServiceKey), AttributeMembers.ServiceKey, rule.Location, diagnostics),
            whenRegistered is null ? null : $"typeof({whenRegistered.TypeOfOperand()})",
            [.. closedServices.Of(rule, shape, sources).Select(closedService => factories.Entry(closedService, shape))]);
    }
}
