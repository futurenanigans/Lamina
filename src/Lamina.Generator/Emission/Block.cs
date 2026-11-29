namespace Lamina.Generator.Emission;

/// <summary>One group of statements in a generated registration method.</summary>
internal abstract record Block
{
    public abstract void WriteTo(CodeWriter writer, string services);
}
