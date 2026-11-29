using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Symbols;

/// <summary>Decides at compile time what <c>Type.MakeGenericType</c> decides for Scrutor at run time: whether a
/// generic decorator can be closed over a service's type arguments.</summary>
/// <remarks>Adapted from ServiceScan.SourceGenerator (MIT, Oleksandr Liakhevych), with constraint types substituted
/// so one type parameter may constrain another.</remarks>
internal static class GenericConstraints
{
    public static bool AreSatisfied(Compilation compilation, INamedTypeSymbol definition, ImmutableArray<ITypeSymbol> arguments) =>
        AreSatisfied(compilation, definition.TypeParameters, arguments);

    public static bool AreSatisfied(Compilation compilation, ImmutableArray<ITypeParameterSymbol> parameters, ImmutableArray<ITypeSymbol> arguments)
    {
        var map = new Dictionary<ITypeParameterSymbol, ITypeSymbol>(SymbolEqualityComparer.Default);
        for (int i = 0; i < parameters.Length; i++)
        {
            map[parameters[i]] = arguments[i];
        }

        for (int i = 0; i < parameters.Length; i++)
        {
            if (!IsSatisfied(compilation, parameters[i], arguments[i], map))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSatisfied(
        Compilation compilation,
        ITypeParameterSymbol parameter,
        ITypeSymbol argument,
        Dictionary<ITypeParameterSymbol, ITypeSymbol> map)
    {
        if (parameter.HasReferenceTypeConstraint && !argument.IsReferenceType)
        {
            return false;
        }

        if (parameter.HasValueTypeConstraint
            && (!argument.IsValueType || argument.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T))
        {
            return false;
        }

        if (parameter.HasUnmanagedTypeConstraint && !argument.IsUnmanagedType)
        {
            return false;
        }

        if (parameter.HasConstructorConstraint && !HasPublicParameterlessConstructor(argument))
        {
            return false;
        }

        return parameter.ConstraintTypes.All(constraint =>
            IsImplicitlyConvertible(compilation, argument, Substitute(compilation, constraint, map)));
    }

    private static bool HasPublicParameterlessConstructor(ITypeSymbol type) =>
        type.IsValueType
        || (type is INamedTypeSymbol { IsAbstract: false } named
            && named.InstanceConstructors.Any(constructor =>
                constructor.DeclaredAccessibility == Accessibility.Public && constructor.Parameters.Length == 0));

    private static bool IsImplicitlyConvertible(Compilation compilation, ITypeSymbol from, ITypeSymbol to)
    {
        var csharp = (CSharpCompilation)compilation;
        Conversion conversion = csharp.ClassifyConversion(from, to);

        // Generic constraints admit identity, implicit reference and boxing conversions; user-defined ones never.
        // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Pipeline.PipelineTests.IncludedPipelineWrapsEachHandlerLastDecoratorOutermost(System.Type,System.Type[])"}
        if (!conversion.IsImplicit)
        {
            return false;
        }

        if (conversion.IsIdentity || conversion.IsReference)
        {
            return true;
        }

        // A nullable value type satisfies only what Nullable<T> itself boxes to, which is never an interface.
        // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Decoration.DecorationTests.InterfaceConstrainedDecoratorLeavesANullableValueTypeClosedFormUndecorated"}
        return conversion.IsBoxing
            && (from.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T
                || csharp.ClassifyConversion(from.OriginalDefinition, to).IsBoxing);
    }

    private static ITypeSymbol Substitute(Compilation compilation, ITypeSymbol type, Dictionary<ITypeParameterSymbol, ITypeSymbol> map) =>
        type switch
        {
            ITypeParameterSymbol parameter when map.TryGetValue(parameter, out ITypeSymbol? argument) => argument,
            IArrayTypeSymbol array => compilation.CreateArrayTypeSymbol(Substitute(compilation, array.ElementType, map), array.Rank),
            INamedTypeSymbol { IsGenericType: true } named => named.OriginalDefinition.Construct(
                named.TypeArguments.Select(argument => Substitute(compilation, argument, map)).ToArray()),
            _ => type,
        };
}
