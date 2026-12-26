using System.Text;

namespace SchoolRush.Core;

/// <summary>
/// Packs GLSL into the file format MonoGame's Effect class reads, in memory. MonoGame's own compiler needs Wine on Linux
/// and macOS, and this needs nothing, so the same text runs on every system without a build step.
/// </summary>
public sealed class EffectContainer
{
    public const string VertexBlock = "vs_values", PixelBlock = "ps_values";
    private const int Version = 10, OpenGl = 0;
    private const byte Vector = 1, Object = 3, Float = 3, Texture2D = 7;

    public required string VertexSource { get; init; }
    public required string PixelSource { get; init; }
    /// <summary>Every value both shaders read, each one vec4.</summary>
    public required IReadOnlyList<string> Values { get; init; }
    /// <summary>Pictures in the order of their texture slots.</summary>
    public required IReadOnlyList<string> Textures { get; init; }
    /// <summary>Names of the vertex inputs with the usage and index the vertex declaration gives them.</summary>
    public required IReadOnlyList<(string Name, int Usage, int Index)> Inputs { get; init; }

    /// <summary>The lines that give a shader its values and pictures by name. They go right after its version line.</summary>
    public static string Declare(string block, IReadOnlyList<string> values, IReadOnlyList<string> textures)
    {
        var text = new StringBuilder();
        if (values.Count > 0) text.Append("uniform vec4 ").Append(block).Append('[').Append(values.Count).Append("];\n");
        for (var i = 0; i < values.Count; i++) text.Append("#define ").Append(values[i]).Append(' ').Append(block).Append('[').Append(i).Append("]\n");
        foreach (var texture in textures) text.Append("uniform sampler2D ").Append(texture).Append(";\n");
        return text.ToString();
    }

    public byte[] ToBytes()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8);
        var key = 17;
        foreach (var letter in VertexSource + "|" + PixelSource) key = unchecked(key * 31 + letter);

        writer.Write("MGFX"u8);
        writer.Write((byte)Version);
        writer.Write((byte)OpenGl);
        writer.Write(key);

        var blocks = Values.Count > 0 ? new[] { VertexBlock, PixelBlock } : [];
        writer.Write(blocks.Length);
        foreach (var block in blocks)
        {
            writer.Write(block);
            writer.Write((short)(Values.Count * 16));
            writer.Write(Values.Count);
            for (var i = 0; i < Values.Count; i++)
            {
                writer.Write(i);
                writer.Write((ushort)(i * 16));
            }
        }

        writer.Write(2);
        WriteShader(writer, isVertex: true, VertexSource, blocks.Length > 0 ? 0 : -1);
        WriteShader(writer, isVertex: false, PixelSource, blocks.Length > 0 ? 1 : -1);

        writer.Write(Values.Count + Textures.Count);
        foreach (var value in Values)
        {
            WriteParameter(writer, Vector, Float, value, rows: 1, columns: 4);
            for (var i = 0; i < 4; i++) writer.Write(0f);
        }
        foreach (var texture in Textures) WriteParameter(writer, Object, Texture2D, texture, rows: 0, columns: 0);

        writer.Write(1);
        writer.Write("Draw");
        writer.Write(0);
        writer.Write(1);
        writer.Write("Pass");
        writer.Write(0);
        writer.Write(0);
        writer.Write(1);
        for (var state = 0; state < 3; state++) writer.Write(false);
        writer.Write("MGFX"u8);
        writer.Flush();
        return stream.ToArray();
    }

    private void WriteShader(BinaryWriter writer, bool isVertex, string source, int block)
    {
        var code = Encoding.ASCII.GetBytes(source);
        writer.Write(isVertex);
        writer.Write(code.Length);
        writer.Write(code);

        writer.Write((byte)(isVertex ? 0 : Textures.Count));
        for (var i = 0; !isVertex && i < Textures.Count; i++)
        {
            writer.Write((byte)0);
            writer.Write((byte)i);
            writer.Write((byte)i);
            writer.Write(false);
            writer.Write(Textures[i]);
            writer.Write((byte)(Values.Count + i));
        }

        writer.Write((byte)(block < 0 ? 0 : 1));
        if (block >= 0) writer.Write((byte)block);

        writer.Write((byte)(isVertex ? Inputs.Count : 0));
        for (var i = 0; isVertex && i < Inputs.Count; i++)
        {
            writer.Write(Inputs[i].Name);
            writer.Write((byte)Inputs[i].Usage);
            writer.Write((byte)Inputs[i].Index);
            writer.Write((short)0);
        }
    }

    private static void WriteParameter(BinaryWriter writer, byte kind, byte type, string name, int rows, int columns)
    {
        writer.Write(kind);
        writer.Write(type);
        writer.Write(name);
        writer.Write("");
        writer.Write(0);
        writer.Write((byte)rows);
        writer.Write((byte)columns);
        writer.Write(0);
        writer.Write(0);
    }
}
