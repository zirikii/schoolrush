using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>One shader pair of <see cref="WorldPipeline"/>, ready to draw with.</summary>
internal sealed class ShaderPass : IDisposable
{
    private const string Version = "#version 150\n";

    private static readonly (string, int, int)[] Inputs =
    [
        ("aPlace", (int)VertexElementUsage.Position, 0),
        ("aUv", (int)VertexElementUsage.TextureCoordinate, 0),
        ("aTint", (int)VertexElementUsage.Color, 0),
        ("aAxes", (int)VertexElementUsage.TextureCoordinate, 1),
        ("aMotion", (int)VertexElementUsage.TextureCoordinate, 2),
        ("aFinish", (int)VertexElementUsage.Color, 1)
    ];

    private readonly Effect _effect;
    private readonly EffectParameter[] _values;
    private readonly EffectParameter[] _textures;

    public string Name { get; }

    public ShaderPass(GraphicsDevice device, string name, string vertex, string pixel, string[] textures)
    {
        Name = name;
        var container = new EffectContainer
        {
            VertexSource = Version + EffectContainer.Declare(EffectContainer.VertexBlock, WorldShaders.Values, []) + vertex,
            PixelSource = Version + EffectContainer.Declare(EffectContainer.PixelBlock, WorldShaders.Values, textures) + pixel,
            Values = WorldShaders.Values,
            Textures = textures,
            Inputs = [.. Inputs.Where(i => vertex.Contains(i.Item1, StringComparison.Ordinal))]
        };
        try
        {
            _effect = new Effect(device, container.ToBytes());
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            throw new InvalidOperationException($"The {name} shader does not work here: {problem.Message}", problem);
        }
        _values = [.. WorldShaders.Values.Select(v => _effect.Parameters[v])];
        _textures = [.. textures.Select(t => _effect.Parameters[t])];
    }

    /// <summary>Makes this the shader to draw with. A picture that is null is one the caller binds itself.</summary>
    public void Apply(Vector4[] values, ReadOnlySpan<Texture2D?> textures)
    {
        for (var i = 0; i < values.Length; i++) _values[i].SetValue(values[i]);
        for (var i = 0; i < _textures.Length; i++) _textures[i].SetValue(i < textures.Length ? textures[i] : null);
        _effect.CurrentTechnique.Passes[0].Apply();
    }

    public void Dispose() => _effect.Dispose();
}
