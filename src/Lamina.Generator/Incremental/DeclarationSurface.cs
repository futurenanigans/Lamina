using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Generator.Incremental;

/// <summary>Decides whether two compilations differ only in what no registration method reads.</summary>
/// <remarks>Generated code is a function of the compilation's options and references, of its declarations (types, base
/// lists, constructor signatures, attributes) and of the generic type names written anywhere in its source, which the
/// value-type closed forms are read from. Roslyn's top-level syntax equivalence answers for the declarations. A member
/// body can change how a generic name binds only by declaring a generic local function, so those are compared with
/// the names. A referenced project is compared the same way, which keeps an edit to one of its member bodies from
/// reaching the projects that reference it.</remarks>
internal static class DeclarationSurface
{
    public static bool IsUnchanged(Compilation before, Compilation after, Func<SyntaxTree, bool> mustBeSameInstance)
    {
        if (ReferenceEquals(before, after))
        {
            return true;
        }

        if (before is not CSharpCompilation { SyntaxTrees: var beforeTrees }
            || after is not CSharpCompilation { SyntaxTrees: var afterTrees }
            || beforeTrees.Length != afterTrees.Length
            || !string.Equals(before.AssemblyName, after.AssemblyName, StringComparison.Ordinal)
            || !before.Options.Equals(after.Options))
        {
            return false;
        }

        for (int index = 0; index < beforeTrees.Length; index++)
        {
            if (!IsUnchanged(beforeTrees[index], afterTrees[index], mustBeSameInstance))
            {
                return false;
            }
        }

        ImmutableArray<MetadataReference> beforeReferences = [.. before.References];
        ImmutableArray<MetadataReference> afterReferences = [.. after.References];

        return beforeReferences.Length == afterReferences.Length
            && beforeReferences.Zip(afterReferences, IsUnchanged).All(unchanged => unchanged);
    }

    private static bool IsUnchanged(SyntaxTree before, SyntaxTree after, Func<SyntaxTree, bool> mustBeSameInstance) =>
        ReferenceEquals(before, after)
        || (!mustBeSameInstance(before)
            && !mustBeSameInstance(after)
            && string.Equals(before.FilePath, after.FilePath, StringComparison.Ordinal)
            && SyntaxFactory.AreEquivalent(before, after, topLevel: true)
            && GenericNames(before).SequenceEqual(GenericNames(after), StringComparer.Ordinal));

    private static bool IsUnchanged(MetadataReference before, MetadataReference after) =>
        ReferenceEquals(before, after)
        || (before is CompilationReference { Compilation: var beforeCompilation }
            && after is CompilationReference { Compilation: var afterCompilation }
            && before.Properties.Equals(after.Properties)
            && IsUnchanged(beforeCompilation, afterCompilation, static _ => false));

    private static IEnumerable<string> GenericNames(SyntaxTree tree)
    {
        foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
        {
            switch (node)
            {
                case GenericNameSyntax name:
                    yield return name.ToString();
                    break;

                // A generic local function hides a generic type of its name and arity from the rest of its body.
                // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.EditReuseTests.EditThatChangesWhatANewRunGeneratesIsGeneratedAgain(System.Int32,System.String,System.String)"}
                case LocalFunctionStatementSyntax { TypeParameterList.Parameters.Count: var arity } local:
                    yield return $"{local.Identifier.ValueText}`{arity}";
                    break;
            }
        }
    }
}
