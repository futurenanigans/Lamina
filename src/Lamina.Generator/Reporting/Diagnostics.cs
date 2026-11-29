using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Reporting;

internal static class Diagnostics
{
    private const string Category = "Lamina";

    private const string HelpPage = "https://github.com/futurenanigans/Lamina/blob/main/docs/diagnostics.md";

    public static readonly DiagnosticDescriptor InvalidMethod = Error(
        "LAM001",
        "Invalid registration method",
        "Registration method '{0}' cannot be implemented by the generator: {1}");

    public static readonly DiagnosticDescriptor DecoratorDoesNotImplementService = Error(
        "LAM002",
        "Decorator does not implement the service",
        "'{0}' does not implement '{1}', so it cannot decorate it");

    public static readonly DiagnosticDescriptor DecoratorHasNoInnerParameter = Error(
        "LAM003",
        "Decorator takes no decorated service",
        "No accessible constructor of '{0}' takes exactly one '{1}' parameter for the service it decorates");

    public static readonly DiagnosticDescriptor AmbiguousDecoratorConstructor = Error(
        "LAM004",
        "Ambiguous decorator constructor",
        "'{0}' has more than one constructor with the most parameters; mark the one to use with [ActivatorUtilitiesConstructor]");

    public static readonly DiagnosticDescriptor DecoratorTypeParametersNotInferable = Error(
        "LAM005",
        "Decorator type parameters cannot be inferred",
        "The type parameters of '{0}' cannot be inferred from '{1}': each must appear on its own as a type argument of the '{1}' it implements");

    public static readonly DiagnosticDescriptor ClosedDecoratorForOpenService = Error(
        "LAM006",
        "Closed decorator for an open generic service",
        "'{0}' is a closed type but decorates the open generic '{1}'; pass the decorator's open generic definition");

    public static readonly DiagnosticDescriptor TypeNotAccessible = Error(
        "LAM007",
        "Type not accessible to generated code",
        "'{0}' is not accessible from '{1}', where the registration code is generated");

    public static readonly DiagnosticDescriptor IncludeCycle = Error(
        "LAM008",
        "Include cycle",
        "'{0}' includes itself through [Include]");

    public static readonly DiagnosticDescriptor NothingToDecorate = Warning(
        "LAM009",
        "No closed service type to decorate",
        "No type visible to the generator implements a closed form of '{0}', so no '{1}' factory is generated and the decoration throws when the method runs");

    public static readonly DiagnosticDescriptor UnsupportedDecoratorParameter = Error(
        "LAM010",
        "Unsupported decorator constructor parameter",
        "Parameter '{0}' of '{1}' cannot be supplied by generated code: {2}");

    public static readonly DiagnosticDescriptor ServiceTypeNotImplemented = Error(
        "LAM011",
        "Implementation cannot be registered as the service type",
        "'{0}' cannot be registered as service type '{1}'");

    public static readonly DiagnosticDescriptor UnsupportedAttributeValue = Error(
        "LAM012",
        "Unsupported attribute value",
        "{0} must be a constant of a primitive type, string, enum or Type");

    public static readonly DiagnosticDescriptor ConflictingDecorations = Error(
        "LAM013",
        "Decoration order is not explicit",
        "'{0}' is decorated by more than one attribute of '{1}'; list its decorators in one [DecorateChain] so their order is explicit");

    public static readonly DiagnosticDescriptor EmptyDecoratorChain = Error(
        "LAM014",
        "Decorator chain is empty or has a null decorator",
        "A decorator chain needs at least one decorator, and none may be null");

    public static readonly DiagnosticDescriptor ScanRegistersNothing = Warning(
        "LAM015",
        "Scan registers nothing",
        "[Scan] registers nothing: no class in the scanned assemblies passes its filters, or none that passes is registered");

    public static readonly DiagnosticDescriptor DecoratorResolvesItself = Error(
        "LAM016",
        "Decorator resolves itself",
        "Parameter '{0}' of '{1}' is '{2}', which resolves the decorated '{3}' and so the decorator itself");

    public static readonly DiagnosticDescriptor ScannedClassResolvesItself = Warning(
        "LAM017",
        "Scanned class resolves itself",
        "'{0}' is registered as '{1}' and its constructor takes '{2}', which resolves '{0}' itself");

    public static readonly DiagnosticDescriptor DecoratorParameterNotAService = Warning(
        "LAM018",
        "Decorator parameter is unlikely to be a registered service",
        "Parameter '{0}' of '{1}' is '{2}' with no default value, so it is resolved from the container and fails unless a '{2}' is registered");

    public static readonly DiagnosticDescriptor ServiceCollectionUnresolved = Error(
        "LAM019",
        "IServiceCollection cannot be resolved",
        "Registration method '{0}' cannot be implemented: Microsoft.Extensions.DependencyInjection.IServiceCollection {1}");

    public static readonly DiagnosticDescriptor InvalidScanHandler = Error(
        "LAM020",
        "Invalid scan handler",
        "Scan handler '{0}' cannot be called: {1}");

    public static readonly DiagnosticDescriptor OpenGenericNestedInGenericType = Error(
        "LAM021",
        "Open generic nested in a generic type",
        "'{0}' is nested in a generic type; declare it at the top level to decorate it as an open generic");

    public static readonly DiagnosticDescriptor ScannedClassLeftOutAsDecorator = Warning(
        "LAM022",
        "Scanned class left out as a decorator",
        "'{0}' is not registered as '{1}' because a public constructor of it takes '{1}', and no decoration attribute in this project names '{0}' as a decorator");

    private static DiagnosticDescriptor Error(string id, string title, string message) =>
        Create(id, title, message, DiagnosticSeverity.Error);

    private static DiagnosticDescriptor Warning(string id, string title, string message) =>
        Create(id, title, message, DiagnosticSeverity.Warning);

    // The anchor is GitHub's slug of the "## <id>: <title>" heading in docs/diagnostics.md.
    // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.DiagnosticTests.ReportedDiagnosticLinksToItsSectionOfTheDiagnosticsPage(System.String,System.String)"}
    private static DiagnosticDescriptor Create(string id, string title, string message, DiagnosticSeverity severity) =>
        new(
            id,
            title,
            message,
            Category,
            severity,
            isEnabledByDefault: true,
            helpLinkUri: $"{HelpPage}#{id.ToLowerInvariant()}-{title.ToLowerInvariant().Replace(' ', '-')}");
}
