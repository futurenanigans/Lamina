using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Recognises parameter types a container is unlikely to hold a registration for: primitives, strings, enums
/// and cancellation tokens.</summary>
internal sealed class PlainValues(Compilation compilation)
{
    private readonly INamedTypeSymbol? _cancellationToken = compilation.GetTypeByMetadataName("System.Threading.CancellationToken");

    public bool Contains(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Enum
        || SymbolEqualityComparer.Default.Equals(type, _cancellationToken)
        || type.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_String
            or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
            or SpecialType.System_IntPtr or SpecialType.System_UIntPtr or SpecialType.System_Single or SpecialType.System_Double
            or SpecialType.System_Decimal or SpecialType.System_DateTime;
}
