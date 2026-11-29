using System.Globalization;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Emission;

/// <summary>Fragments of the C# the generator writes, and the namespaces it qualifies names with.</summary>
internal static class CSharpSyntax
{
    public const string Null = "null";
    public const string Separator = ", ";
    public const string OpenBrace = "{";
    public const string CloseBrace = "}";
    public const string DependencyInjection = "global::Microsoft.Extensions.DependencyInjection";
    public const string Generated = "global::Lamina.Generated";
    public const string ProviderParameter = "provider";
    public const string DisableObsoleteWarnings = "#pragma warning disable CS0612, CS0618";

    private const string RoundTrip = "R";

    public static string Bool(bool value) => value ? "true" : "false";

    public static string? ToCSharpExpression(this TypedConstant constant) =>
        constant switch
        {
            { IsNull: true } => Null,
            { Kind: TypedConstantKind.Type, Value: INamedTypeSymbol type } => $"typeof({type.Normalize().TypeOfOperand()})",
            { Kind: TypedConstantKind.Primitive, Value: string or bool or char } => Literal(constant.Value),
            { Kind: TypedConstantKind.Primitive or TypedConstantKind.Enum, Type: { } type, Value: { } value } =>
                $"({type.FullName()})({Literal(value)})",
            _ => null,
        };

    public static string Literal(object value) =>
        value switch
        {
            string text => SymbolDisplay.FormatLiteral(text, quote: true),
            char character => SymbolDisplay.FormatLiteral(character, quote: true),
            bool flag => Bool(flag),
            float single => Single(single),
            double number => Double(number),
            decimal number => number.ToString(CultureInfo.InvariantCulture) + "M",
            _ => SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false),
        };

    private static string Single(float value) =>
        value switch
        {
            _ when float.IsNaN(value) => "float.NaN",
            _ when float.IsPositiveInfinity(value) => "float.PositiveInfinity",
            _ when float.IsNegativeInfinity(value) => "float.NegativeInfinity",
            _ => value.ToString(RoundTrip, CultureInfo.InvariantCulture) + "F",
        };

    private static string Double(double value) =>
        value switch
        {
            _ when double.IsNaN(value) => "double.NaN",
            _ when double.IsPositiveInfinity(value) => "double.PositiveInfinity",
            _ when double.IsNegativeInfinity(value) => "double.NegativeInfinity",
            _ => value.ToString(RoundTrip, CultureInfo.InvariantCulture) + "D",
        };
}
