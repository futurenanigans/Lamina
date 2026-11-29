using System.Text;

namespace Lamina.Generator.Emission;

internal sealed class CodeWriter
{
    private const char IndentCharacter = ' ';
    private const int IndentWidth = 4;

    private readonly StringBuilder _builder = new();
    private int _depth;
    private int _open;

    public void Line(string text = "")
    {
        if (text.Length == 0)
        {
            _builder.AppendLine();
            return;
        }

        _builder.Append(IndentCharacter, _depth * IndentWidth).AppendLine(text);
    }

    public void Open(string header)
    {
        Line(header);
        Line(CSharpSyntax.OpenBrace);
        _depth++;
        _open++;
    }

    public void Indent() => _depth++;

    public void Outdent() => _depth--;

    public void CloseAll()
    {
        while (_open-- > 0)
        {
            _depth--;
            Line(CSharpSyntax.CloseBrace);
        }
    }

    public override string ToString() => _builder.ToString();
}
