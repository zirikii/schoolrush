using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class PlayerSpriteTests
{
    private const int W = PlayerSpriteCompositor.CellWidth;
    private const int H = PlayerSpriteCompositor.CellHeight;

    private static readonly PlayerLayers Layers = new(
        PngImage.Load(PlayerLayers.BodyFile).PackedPixels(),
        PngImage.Load(PlayerLayers.HeadsFile).PackedPixels());

    private static uint[] Sheet(PlayerAppearance look)
    {
        var sheet = new uint[PlayerSpriteCompositor.SheetWidth * PlayerSpriteCompositor.SheetHeight];
        PlayerSpriteCompositor.ComposeSheet(Layers, look, sheet);
        return sheet;
    }

    private static uint[] Cell(uint[] sheet, int column, int row)
    {
        var cell = new uint[W * H];
        for (var y = 0; y < H; y++) Array.Copy(sheet, (row * H + y) * PlayerSpriteCompositor.SheetWidth + column * W, cell, y * W, W);
        return cell;
    }

    private static uint[] Mirror(uint[] cell) => cell.Select((_, i) => cell[i / W * W + W - 1 - i % W]).ToArray();

    [Fact]
    public void EveryLookFillsEveryFrameWithSolidPixels()
    {
        // Walking through each option once, against every preset, touches every layer without trying every pairing.
        var looks = AppearanceCatalog.Presets.Select(p => p.Look)
            .Concat(AppearanceCatalog.Options.SelectMany(o => Enumerable.Range(0, o.Names.Count).Select(i => o.With(AppearanceCatalog.Presets[5].Look, i))))
            .Distinct();
        foreach (var look in looks)
        {
            var sheet = Sheet(look);
            Assert.True(sheet.All(p => p == 0 || p >> 24 == 255), "pixel art has no soft edges");
            for (var row = 0; row < 2; row++)
            {
                for (var column = 0; column < PlayerSpriteCompositor.Columns; column++)
                    Assert.True(Cell(sheet, column, row).Count(p => p != 0) is > 450 and < 1500, $"{look} frame {column},{row}");
            }
        }
    }

    [Fact]
    public void FramesStandWhereTheCastSheetPutsThem()
    {
        var cast = PngImage.Load("act1-characters.png");
        var sheet = Sheet(PlayerAppearance.Sam);
        for (var row = 0; row < 2; row++)
        {
            for (var column = 0; column < PlayerSpriteCompositor.Columns; column++)
            {
                var drawn = Bounds((x, y) => cast.IsOpaque(column * W + x, (row == 0 ? 0 : 20) * H + y));
                var painted = Bounds((x, y) => sheet[(row * H + y) * PlayerSpriteCompositor.SheetWidth + column * W + x] != 0);
                Assert.Equal(drawn.Bottom, painted.Bottom);
                Assert.True(Math.Abs(drawn.Top - painted.Top) <= 3 && Math.Abs(drawn.Left - painted.Left) <= 3 && Math.Abs(drawn.Right - painted.Right) <= 3, $"frame {column},{row}: {drawn} became {painted}");
            }
        }
    }

    [Fact]
    public void EastFramesMirrorWestFrames()
    {
        var sheet = Sheet(AppearanceCatalog.Presets[4].Look);
        for (var i = 0; i < 7; i++) Assert.True(Cell(sheet, 7 + i, 0).SequenceEqual(Mirror(Cell(sheet, 21 + i, 0))), $"side frame {i}");
        foreach (var column in new[] { 16, 18, 20, 22 })
            Assert.True(Cell(sheet, column, 1).SequenceEqual(Mirror(Cell(sheet, column + 1, 1))), $"combat frame {column}");
        Assert.False(Cell(sheet, 14, 0).SequenceEqual(Cell(sheet, 15, 0)));
    }

    [Fact]
    public void EachOptionChangesTheSpriteAndColorsStayInTheirPart()
    {
        // Something of everything is on show: accessory, bag and bare legs.
        var look = AppearanceCatalog.Presets.Single(p => p.Name == "Art Club").Look;
        var before = Sheet(look);
        foreach (var option in AppearanceCatalog.Options)
        {
            var sheets = Enumerable.Range(0, option.Names.Count).Select(i => Sheet(option.With(look, i))).ToArray();
            for (var i = 0; i < sheets.Length; i++)
            {
                for (var j = i + 1; j < sheets.Length; j++)
                    Assert.False(sheets[i].SequenceEqual(sheets[j]), $"{option.Label}: {option.Names[i]} looks like {option.Names[j]}");
                if (option.Swatch == null || option.Key == "shoes") continue;
                Assert.True(before.Zip(sheets[i]).All(p => p.First == 0 == (p.Second == 0)), $"{option.Label} must not change the outline");
            }
        }

        var front = Cell(before, 14, 0);
        var eyes = Cell(Sheet(look with { Eyes = EyeColor.Violet }), 14, 0);
        var changed = Enumerable.Range(0, front.Length).Where(i => front[i] != eyes[i]).ToArray();
        Assert.True(changed.Length is >= 2 and <= 8 && changed.All(i => i / W is > 10 and < 30), "eye color belongs on the face only");
    }

    [Fact]
    public void BagsShowFromBehind()
    {
        var plain = Cell(Sheet(PlayerAppearance.Sam), 0, 0);
        foreach (var style in new[] { BackpackStyle.ClassicPack, BackpackStyle.MessengerBag, BackpackStyle.StreetPack })
        {
            var bag = Cell(Sheet(PlayerAppearance.Sam with { Backpack = style }), 0, 0);
            Assert.True(plain.Zip(bag).Count(p => p.First != p.Second) > 30, style.ToString());
        }
    }

    [Fact]
    public void ThumbnailsUseTheSamePixelsAsTheSheet()
    {
        var look = AppearanceCatalog.Presets[2].Look;
        var strip = new uint[3 * W * H];
        PlayerSpriteCompositor.ComposePose(Layers, look, PlayerPose.Front, strip, 3, 1);
        var cell = Enumerable.Range(0, W * H).Select(i => strip[(i / W * 3 + 1) * W + i % W]).ToArray();
        Assert.True(cell.SequenceEqual(Cell(Sheet(look), 14, 0)));
        Assert.Equal(cell.Count(p => p != 0), strip.Count(p => p != 0));
    }

    [Fact]
    public void RampsRunFromDarkToLightInFlatSteps()
    {
        foreach (var option in AppearanceCatalog.Options)
        {
            if (option.Swatch is not { } swatch) continue;
            for (var i = 0; i < option.Names.Count; i++)
            {
                var ramp = swatch(i);
                var tones = Enumerable.Range(0, 256).Select(s => ramp.At((byte)s)).ToArray();
                Assert.True(tones.Distinct().Count() <= 13, "shading stays in clean bands");
                for (var s = 1; s < tones.Length; s++) Assert.True(Luma(tones[s]) >= Luma(tones[s - 1]) - 0.5f, $"{option.Label} {option.Names[i]}");
            }
        }
    }

    private static float Luma(Rgb c) => c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;

    private static (int Left, int Top, int Right, int Bottom) Bounds(Func<int, int, bool> solid)
    {
        var (left, top, right, bottom) = (W, H, -1, -1);
        for (var y = 0; y < H; y++)
        {
            for (var x = 0; x < W; x++)
            {
                if (!solid(x, y)) continue;
                (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
            }
        }
        return (left, top, right, bottom);
    }
}
