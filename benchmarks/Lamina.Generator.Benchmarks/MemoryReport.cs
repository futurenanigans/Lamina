using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Benchmarks;

/// <summary>Prints the managed memory that stays reachable from a driver after a method body edit that it answered from
/// its last run, beside a driver that generated for the edited compilation.</summary>
/// <remarks>The first driver holds the compilation it last generated for, with the symbols the generator read from
/// it, and the edited compilation. The second holds only the edited one. An editor binds the edited compilation for its
/// own features, so the two are compared once the edited compilation has had the same symbols read. A method that runs
/// once is compiled without optimization, which keeps its locals and temporaries reachable until it returns, so the
/// first driver is created and read in methods of their own and released through an array.</remarks>
internal static class MemoryReport
{
    private const double BytesPerMegabyte = 1024 * 1024;

    public static void Write(TextWriter output)
    {
        foreach (int classes in (int[])[1000, 5000])
        {
            SyntheticProject project = SyntheticProject.Create(classes, methods: 1, Shape.Combined);
            EditorSession?[] kept = OpenAndEdit(project);
            CSharpCompilation edited = Edited(kept);

            long beforeTheEditedCompilationIsBound = Reachable();

            GeneratorDriver generatedForEdited = EditorSession.NewDriver().RunGenerators(edited);
            long both = Reachable();

            kept[0] = null;
            long withoutTheKeptDriver = Reachable();
            GC.KeepAlive(generatedForEdited);
            GC.KeepAlive(edited);
            GC.KeepAlive(project);

            output.WriteLine($"{classes} classes, Combined, after one method body edit");
            output.WriteLine($"  kept driver, edited compilation not yet bound:        {Megabytes(beforeTheEditedCompilationIsBound)}");
            output.WriteLine($"  kept driver and a driver that generated for the edit: {Megabytes(both)}");
            output.WriteLine($"  only the driver that generated for the edit:          {Megabytes(withoutTheKeptDriver)}");
            output.WriteLine($"  held by the kept driver alone:                        {Megabytes(both - withoutTheKeptDriver)}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static EditorSession?[] OpenAndEdit(SyntheticProject project)
    {
        EditorSession session = EditorSession.Open(project, Edit.UnrelatedBody);
        session.PrepareEdit();
        session.RunPrepared();

        return [session];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static CSharpCompilation Edited(EditorSession?[] kept) => kept[0]!.Current;

    private static long Reachable()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();

        return GC.GetTotalMemory(forceFullCollection: true);
    }

    private static string Megabytes(long bytes) => $"{bytes / BytesPerMegabyte,7:F1} MB";
}
