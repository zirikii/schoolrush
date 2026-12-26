namespace SchoolRush.Core;

/// <summary>
/// Works out how light falls on pixel art. Each picture gets a height for every pixel: rounded in from its outline, with
/// the lighter parts of the painting standing a little higher. The slope of that is the normal map. Both maps have one
/// texel for each pixel of the art and nothing outside its outline, so lighting never softens or spills over an edge.
/// </summary>
public static class MaterialBaker
{
    /// <summary>How far in from its outline a shape goes on curving, in pixels.</summary>
    private const int Bevel = 6;
    private const float OutlineHeight = 2.1f;
    private const float PaintHeight = 1.9f;

    /// <summary>
    /// Bakes one sheet. Colours are packed as in a texture, red in the lowest byte. Normals come out as red right, green
    /// down the picture, blue towards the viewer; materials as red roughness, green shine or metal, blue translucency and
    /// alpha glow.
    /// </summary>
    /// <param name="cellW">The width of one picture on the sheet. Slopes never reach from one picture into the next.</param>
    public static (uint[] Normals, uint[] Materials) Bake(uint[] art, int width, int height, int cellW, int cellH, SurfaceMaterial all, MaterialRule rule = MaterialRule.None, IReadOnlyList<MaterialRegion>? regions = null)
    {
        if (art.Length < width * height) throw new ArgumentException("The picture is smaller than its size says.", nameof(art));
        var normals = new uint[width * height];
        var materials = new uint[width * height];
        var cells = new List<(int X, int Y, int W, int H, SurfaceMaterial Material, MaterialRule Rule)>();
        if (regions == null)
        {
            for (var y = 0; y < height; y += cellH)
                for (var x = 0; x < width; x += cellW) cells.Add((x, y, Math.Min(cellW, width - x), Math.Min(cellH, height - y), all, rule));
        }
        else
        {
            // Whatever no region names still gets the sheet's own material.
            Array.Fill(normals, PackNormal(0f, 0f, 1f));
            Array.Fill(materials, Pack(all));
            foreach (var r in regions) cells.Add((r.X, r.Y, r.W, r.H, r.Material, r.Rule));
        }
        Parallel.ForEach(cells, cell => BakeCell(art, width, cell.X, cell.Y, cell.W, cell.H, cell.Material, cell.Rule, normals, materials));
        return (normals, materials);
    }

    private static void BakeCell(uint[] art, int stride, int left, int top, int w, int h, SurfaceMaterial material, MaterialRule rule, uint[] normals, uint[] materials)
    {
        var heights = new float[w * h];
        var solid = new bool[w * h];
        var any = false;
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var alpha = art[(top + y) * stride + left + x] >> 24;
                solid[y * w + x] = alpha > 24;
                any |= alpha > 0;
            }
        if (!any)
        {
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    normals[(top + y) * stride + left + x] = PackNormal(0f, 0f, 1f);
                    materials[(top + y) * stride + left + x] = Pack(material);
                }
            return;
        }

        var inset = DistanceToEdge(solid, w, h);
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                if (!solid[y * w + x]) continue;
                var into = Math.Min(1f, inset[y * w + x] / (float)Bevel);
                var round = MathF.Sqrt(1f - (1f - into) * (1f - into)) * OutlineHeight;
                heights[y * w + x] = round + Luminance(art[(top + y) * stride + left + x]) * PaintHeight;
            }

        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var at = (top + y) * stride + left + x;
                var here = Classify(art[at], material, rule);
                materials[at] = Pack(here);
                if (!solid[y * w + x])
                {
                    normals[at] = PackNormal(0f, 0f, 1f);
                    continue;
                }
                var slopeX = (Height(x + 1, y) - Height(x - 1, y)) * 0.5f;
                var slopeY = (Height(x, y + 1) - Height(x, y - 1)) * 0.5f;
                normals[at] = PackNormal(-slopeX * here.Relief, -slopeY * here.Relief, 1f);

                float Height(int px, int py)
                {
                    // At the side of a tile the surface goes on, and past an outline it falls away.
                    var (cx, cy) = (Math.Clamp(px, 0, w - 1), Math.Clamp(py, 0, h - 1));
                    return solid[cy * w + cx] ? heights[cy * w + cx] : heights[y * w + x] - 1.1f;
                }
            }
    }

    /// <summary>How many steps each solid pixel is from the nearest clear one. The sides of the cell don't count as clear.</summary>
    internal static int[] DistanceToEdge(bool[] solid, int w, int h)
    {
        const int far = 1 << 12;
        var distance = new int[w * h];
        for (var i = 0; i < distance.Length; i++) distance[i] = solid[i] ? far : 0;
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var i = y * w + x;
                if (x > 0) distance[i] = Math.Min(distance[i], distance[i - 1] + 1);
                if (y > 0) distance[i] = Math.Min(distance[i], distance[i - w] + 1);
            }
        for (var y = h - 1; y >= 0; y--)
            for (var x = w - 1; x >= 0; x--)
            {
                var i = y * w + x;
                if (x < w - 1) distance[i] = Math.Min(distance[i], distance[i + 1] + 1);
                if (y < h - 1) distance[i] = Math.Min(distance[i], distance[i + w] + 1);
            }
        return distance;
    }

    /// <summary>What one pixel is made of, from the picture's material and the pixel's colour.</summary>
    public static SurfaceMaterial Classify(uint pixel, SurfaceMaterial whole, MaterialRule rule)
    {
        var (r, g, b, a) = ((pixel & 255) / 255f, (pixel >> 8 & 255) / 255f, (pixel >> 16 & 255) / 255f, (pixel >> 24) / 255f);
        var max = MathF.Max(r, MathF.Max(g, b));
        var min = MathF.Min(r, MathF.Min(g, b));
        var vivid = max <= 0f ? 0f : (max - min) / max;
        var relief = whole.Relief;
        return rule switch
        {
            MaterialRule.None => whole,
            MaterialRule.BrassTrim when r >= g && g > b * 1.45f && max > 0.62f && vivid > 0.45f => MaterialCatalog.Brass with { Relief = relief },
            MaterialRule.Leaves when g > r * 1.04f && g > b * 1.04f => MaterialCatalog.Leaf,
            // Flowers let the light through like leaves do.
            MaterialRule.Leaves when vivid > 0.55f && max > 0.78f => MaterialCatalog.Leaf with { Translucency = 0.6f },
            MaterialRule.Canopy when max < 0.36f || vivid < 0.3f => MaterialCatalog.Wood with { Roughness = 0.85f, Shine = 0f },
            MaterialRule.Water when b > r * 1.12f && b >= g * 0.95f && b > 0.30f => MaterialCatalog.Water,
            MaterialRule.Panes when a is > 0.02f and < 0.7f => MaterialCatalog.Glass,
            MaterialRule.Panes when b > r * 1.10f && b >= g => MaterialCatalog.Glass with { Glow = 0.12f },
            MaterialRule.Panes when r >= g && g > b * 1.45f && max > 0.62f => MaterialCatalog.Brass with { Relief = relief },
            MaterialRule.LitBulbs when r > 0.90f && g > 0.72f && r >= g && g >= b => new(0.6f, Glow: 0.9f, Relief: relief),
            MaterialRule.LitBulbs when r > 0.78f && g > 0.62f && r >= g && g >= b => new(0.6f, Glow: 0.66f, Relief: relief),
            MaterialRule.Fire when r > 0.75f && r > b * 2f => new(0.8f, Glow: 1f, Relief: relief),
            MaterialRule.Fire when r > g && g > b * 1.3f && max > 0.45f => MaterialCatalog.Brass with { Relief = relief },
            MaterialRule.Mirror when vivid < 0.28f && max > 0.42f => MaterialCatalog.Mirror,
            MaterialRule.Mirror when r > 0.90f && g > 0.75f => new(0.6f, Glow: 0.7f, Relief: relief),
            _ => whole
        };
    }

    private static float Luminance(uint pixel) => ((pixel & 255) * 0.30f + (pixel >> 8 & 255) * 0.59f + (pixel >> 16 & 255) * 0.11f) / 255f;

    /// <summary>Shine up to half of the green byte, and metal in the half above it.</summary>
    public static uint Pack(SurfaceMaterial m) =>
        Byte(m.Roughness) | (m.Metal ? 255u : Byte(Math.Clamp(m.Shine, 0f, 1f) * 0.5f)) << 8 | Byte(m.Translucency) << 16 | Byte(m.Glow) << 24;

    public static uint PackNormal(float x, float y, float z)
    {
        var length = MathF.Sqrt(x * x + y * y + z * z);
        return Byte(x / length * 0.5f + 0.5f) | Byte(y / length * 0.5f + 0.5f) << 8 | Byte(z / length * 0.5f + 0.5f) << 16 | 255u << 24;
    }

    private static uint Byte(float v) => (uint)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);
}
