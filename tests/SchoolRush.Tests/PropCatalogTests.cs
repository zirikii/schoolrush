using System.Text.Json;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class PropCatalogTests
{
    private static readonly PropKind[] Kinds = Enum.GetValues<PropKind>();

    private static IEnumerable<(PropDefinition Prop, Direction Facing, PropView View)> AllViews() =>
        from kind in Kinds
        let prop = PropCatalog.Get(kind)
        from pair in prop.Views.Concat(prop.HigherTiers.SelectMany(tier => tier))
        select (prop, pair.Key, pair.Value);

    private static string FileFor(PropSheet sheet) => sheet switch
    {
        PropSheet.Furniture => "furniture.png",
        PropSheet.Act1Props => "act1-props.png",
        PropSheet.Act1Facings => "act1-prop-facings.png",
        PropSheet.Act1Fixtures => "act1-fixtures.png",
        PropSheet.Garden => "act1-garden.png",
        PropSheet.Music => "act1-music.png",
        PropSheet.Cozy => "act1-cozy-props.png",
        PropSheet.Keepsakes => "act1-keepsakes.png",
        _ => throw new ArgumentOutOfRangeException(nameof(sheet), sheet, null)
    };

    private static readonly Dictionary<PropSheet, PngImage> Sheets =
        Enum.GetValues<PropSheet>().ToDictionary(s => s, s => PngImage.Load(FileFor(s)));

    [Fact]
    public void EveryPropAndFacingHasSpriteFootprintAndDepthAnchor()
    {
        foreach (var (prop, facing, view) in AllViews())
        {
            var name = $"{prop.Kind} {facing}";
            Assert.True(prop.Has(Direction.S), $"{prop.Kind} has no front view");
            Assert.True(view.TileW > 0 && view.TileH > 0, $"{name} has no footprint");
            Assert.True(view.Parts.Count > 0, $"{name} has no sprite");
            foreach (var part in view.Parts)
            {
                var image = Sheets[part.Sprite.Sheet];
                var s = part.Sprite;
                Assert.True(s.X >= 0 && s.Y >= 0 && s.X + s.W <= image.Width && s.Y + s.H <= image.Height, $"{name} sprite is off its sheet");
                Assert.True(OpaqueColumns(s, 0, s.H).Any(), $"{name} sprite is blank");
                Assert.True(part.Anchor >= 0f && part.Anchor <= view.TileH, $"{name} depth anchor {part.Anchor} is outside its footprint");
                if (prop.Mount == PropMount.Floor) Assert.True(part.Anchor > 0f, $"{name} stands on the floor without a depth anchor");
            }
            foreach (var solid in view.Solids)
            {
                Assert.True(solid.X >= 0 && solid.Y >= 0 && solid.Right <= view.TileW + 0.001f && solid.Bottom <= view.TileH + 0.001f,
                    $"{name} solid box leaves its footprint");
            }
            Assert.True(prop.Mount == PropMount.Floor || view.Solids.Count == 0, $"{name} should not be solid");
        }
    }

    [Fact]
    public void FacingSpriteTableMatchesTheArtPipelineAndHoldsWholeSprites()
    {
        using var bounds = JsonDocument.Parse(File.ReadAllText(PngImage.ContentPath("act1-art-bounds.json")));
        var listed = bounds.RootElement.GetProperty("propFacings").EnumerateArray().ToDictionary(
            e => e.GetProperty("key").GetString()!,
            e => e.GetProperty("rect"));
        Assert.Equal(listed.Count, PropSprites.Facings.Count);

        var image = Sheets[PropSheet.Act1Facings];
        foreach (var (key, s) in PropSprites.Facings)
        {
            var rect = listed[key];
            Assert.Equal((rect.GetProperty("x").GetInt32(), rect.GetProperty("y").GetInt32(), rect.GetProperty("w").GetInt32(), rect.GetProperty("h").GetInt32()), (s.X, s.Y, s.W, s.H));

            var columns = OpaqueColumns(s, 0, s.H).ToList();
            var rows = Enumerable.Range(0, s.H).Where(y => Enumerable.Range(0, s.W).Any(x => image.IsOpaque(s.X + x, s.Y + y))).ToList();
            Assert.True(columns.Min() <= 1 && columns.Max() >= s.W - 2 && rows.Min() <= 1 && rows.Max() == s.H - 1, $"{key} has loose bounds, so it would float or sit off centre");
            for (var x = s.X - 1; x <= s.X + s.W; x++)
            {
                Assert.False(x >= 0 && x < image.Width && s.Y > 0 && image.IsOpaque(x, s.Y - 1), $"{key} is cut off at the top");
                Assert.False(x >= 0 && x < image.Width && s.Y + s.H < image.Height && image.IsOpaque(x, s.Y + s.H), $"{key} is cut off at the bottom");
            }
        }
    }

    [Fact]
    public void SolidBoxesMatchTheWidthOfTheArtWhereItMeetsTheFloor()
    {
        foreach (var (prop, facing, view) in AllViews())
        {
            if (view.Solids.Count != 1 || view.Parts.Count != 1) continue;
            // Parts that hang over open ground aren't solid: the willow's leaves, the dunk tank's target and the scarecrow's coat.
            if (prop.Kind is PropKind.WillowTree or PropKind.DunkTank or PropKind.Scarecrow) continue;
            var sprite = view.Parts[0].Sprite;
            var columns = OpaqueColumns(sprite, sprite.H * 3 / 4, sprite.H).ToList();
            var artWidth = columns.Max() - columns.Min() + 1;
            var solidWidth = view.Solids[0].W * Constants.TileSize;
            Assert.True(Math.Abs(artWidth - solidWidth) <= 6f, $"{prop.Kind} {facing}: art is {artWidth} px wide at the floor but its solid box is {solidWidth} px");
        }
    }

    [Fact]
    public void NobodyCanStandOnTheFarEndOfADeepProp()
    {
        foreach (var (prop, facing, view) in AllViews())
        {
            if (prop.Mount != PropMount.Floor || view.TileH < 2 || view.Solids.Count != 1) continue;
            var artTop = view.Parts.Min(p => p.Anchor * Constants.TileSize + p.OffsetY - p.Sprite.H) / Constants.TileSize;
            var solid = view.Solids[0];
            for (var foot = 0f; foot < view.TileH; foot += 1f / 64f)
            {
                var clear = !WorldGeometry.FootBox(solid.X + solid.W / 2, WorldGeometry.WorldYForFoot(foot)).Intersects(solid);
                Assert.False(clear && foot > Math.Max(0f, artTop) + 0.001f, $"{prop.Kind} {facing}: someone can stand {foot * Constants.TileSize:0} px inside its footprint");
            }
        }
    }

    [Fact]
    public void WestFacingIsTheEastFacingMirrored()
    {
        foreach (var kind in Kinds)
        {
            var prop = PropCatalog.Get(kind);
            if (!prop.Has(Direction.W)) continue;
            var east = prop.View(Direction.E);
            var west = prop.View(Direction.W);
            Assert.Equal((east.TileW, east.TileH), (west.TileW, west.TileH));
            for (var i = 0; i < east.Solids.Count; i++) Assert.Equal(east.TileW - east.Solids[i].Right, west.Solids[i].X);
            if (kind != PropKind.HomeroomChair) Assert.True(east.Parts.Zip(west.Parts).All(p => p.First.Sprite.Mirrored != p.Second.Sprite.Mirrored), $"{kind} west view is not mirrored");
        }
    }

    [Fact]
    public void PeopleSortInFrontWhenSouthOfAPropAndBehindWhenNorthOfIt()
    {
        foreach (var (prop, facing, view) in AllViews())
        {
            var placed = new ZoneProp { Id = "test", Kind = prop.Kind, TileX = 5, TileY = 5, Facing = facing };
            var solids = placed.Colliders.ToList();
            for (var i = 0; i < solids.Count; i++)
            {
                var parts = view.Parts.Count == solids.Count ? [view.Parts[i]] : view.Parts;
                var x = solids[i].X + solids[i].W / 2;
                var south = WorldGeometry.WorldYForFoot(solids[i].Bottom + WorldGeometry.FootDepth + 0.01f);
                var north = WorldGeometry.WorldYForFoot(solids[i].Y - 0.01f);
                Assert.False(WorldGeometry.FootBox(x, south).Intersects(solids[i]) || WorldGeometry.FootBox(x, north).Intersects(solids[i]), "test spots should be clear");
                foreach (var part in parts)
                {
                    Assert.True(WorldGeometry.ActorSortY(south) >= placed.SortY(part), $"{prop.Kind} {facing} covers someone standing in front of it");
                    Assert.True(WorldGeometry.ActorSortY(north) < placed.SortY(part), $"{prop.Kind} {facing} is drawn under someone standing behind it");
                }
            }
        }
    }

    [Fact]
    public void TallPropsFadeOnlyForPeopleTheyCover()
    {
        var wardrobe = new ZoneProp { Id = "test", Kind = PropKind.Wardrobe, TileX = 5, TileY = 6 };
        var x = wardrobe.CenterX;
        Assert.True(PropLayout.Hides(wardrobe, x, WorldGeometry.WorldYForFoot(5.9f)), "someone behind the wardrobe should show through");
        Assert.False(PropLayout.Hides(wardrobe, x, WorldGeometry.WorldYForFoot(7.3f)), "someone in front of the wardrobe is not covered");
        Assert.False(PropLayout.Hides(wardrobe, x + 3f, WorldGeometry.WorldYForFoot(5.9f)), "someone off to the side is not covered");
    }

    private static IEnumerable<int> OpaqueColumns(PropSprite s, int fromRow, int toRow) =>
        Enumerable.Range(0, s.W).Where(x => Enumerable.Range(fromRow, toRow - fromRow).Any(y => Sheets[s.Sheet].IsOpaque(s.X + x, s.Y + y)));
}
