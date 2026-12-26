using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// The normal and material maps that go with each sheet, made from the art when the game starts. A sheet that is painted
/// while the game runs, like the clothes a player picks, gets new ones whenever it changes.
/// </summary>
public sealed class MaterialBank : IDisposable
{
    public readonly record struct Maps(Texture2D Normal, Texture2D Material);

    private const int T = Constants.TileSize;
    private readonly GraphicsDevice _device;
    private readonly Dictionary<Texture2D, Maps> _maps = [];
    private readonly Maps _flat;

    public MaterialBank(GraphicsDevice device, ContentBank art)
    {
        _device = device;
        _flat = new Maps(Solid(MaterialBaker.PackNormal(0f, 0f, 1f)), Solid(MaterialBaker.Pack(new SurfaceMaterial(0.7f, 0.05f))));

        BakeRegions(art.Tiles, new SurfaceMaterial(0.8f), TileRegions());
        BakeRegions(art.Act1Tiles, new SurfaceMaterial(0.8f), Act1TileRegions());
        BakeRegions(art.Fixtures, MaterialCatalog.Wood, [.. FixtureRegions(), .. MaterialCatalog.RegionsOf(PropSheet.Act1Fixtures)]);
        BakeRegions(art.Furniture, MaterialCatalog.Wood, MaterialCatalog.RegionsOf(PropSheet.Furniture));
        BakeRegions(art.Act1Props, MaterialCatalog.Wood, MaterialCatalog.RegionsOf(PropSheet.Act1Props));
        BakeRegions(art.Act1Facings, MaterialCatalog.Wood, MaterialCatalog.RegionsOf(PropSheet.Act1Facings));
        BakeRegions(art.Garden, MaterialCatalog.Wood, MaterialCatalog.RegionsOf(PropSheet.Garden));
        BakeRegions(art.Music, MaterialCatalog.Wood, MaterialCatalog.RegionsOf(PropSheet.Music));
        BakeRegions(art.Cozy, MaterialCatalog.Wood, MaterialCatalog.RegionsOf(PropSheet.Cozy));
        BakeCells(art.Crops, CropArt.CellW, CropArt.CellH, MaterialCatalog.Leaf);
        BakeCells(art.Animals, AnimalArt.Cell, AnimalArt.Cell, MaterialCatalog.Fur);
        foreach (var people in new[] { art.Characters, art.Act1Characters, art.Act1Crew, art.Act1Romance }) BakeCells(people, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight, MaterialCatalog.Skin);
        BakeCells(art.Act1Story, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight, MaterialCatalog.Skin);
    }

    /// <summary>The maps of a texture. Anything that was never baked, like the single pixel lines are drawn with, is flat and plain.</summary>
    public Maps For(Texture2D texture) => _maps.GetValueOrDefault(texture, _flat);

    /// <summary>Bakes a sheet of people from the pixels it was just painted with.</summary>
    public void Repaint(Texture2D texture, uint[] pixels) =>
        Store(texture, MaterialBaker.Bake(pixels, texture.Width, texture.Height, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight, MaterialCatalog.Skin));

    /// <summary>Gives a texture made of something else than paint its maps.</summary>
    public void Set(Texture2D texture, uint[] normals, uint[] materials) => Store(texture, (normals, materials));

    private void BakeCells(Texture2D? sheet, int cellW, int cellH, SurfaceMaterial material)
    {
        if (sheet != null) Store(sheet, MaterialBaker.Bake(Read(sheet), sheet.Width, sheet.Height, cellW, cellH, material));
    }

    private void BakeRegions(Texture2D? sheet, SurfaceMaterial rest, IReadOnlyList<MaterialRegion> regions)
    {
        if (sheet != null) Store(sheet, MaterialBaker.Bake(Read(sheet), sheet.Width, sheet.Height, T, T, rest, regions: regions));
    }

    private static uint[] Read(Texture2D sheet)
    {
        var pixels = new uint[sheet.Width * sheet.Height];
        sheet.GetData(pixels);
        return pixels;
    }

    private void Store(Texture2D sheet, (uint[] Normals, uint[] Materials) baked)
    {
        if (!_maps.TryGetValue(sheet, out var maps))
        {
            maps = new Maps(new Texture2D(_device, sheet.Width, sheet.Height), new Texture2D(_device, sheet.Width, sheet.Height));
            _maps[sheet] = maps;
        }
        maps.Normal.SetData(baked.Normals);
        maps.Material.SetData(baked.Materials);
    }

    private Texture2D Solid(uint value)
    {
        var texture = new Texture2D(_device, 1, 1);
        texture.SetData([value]);
        return texture;
    }

    private static MaterialRegion Tile(int column, int row, SurfaceMaterial material, MaterialRule rule = MaterialRule.None) => new(column * T, row * T, T, T, material, rule);

    private static List<MaterialRegion> TileRegions()
    {
        var regions = new List<MaterialRegion>();
        for (var i = 0; i < 4; i++) regions.Add(Tile(i, 0, MaterialCatalog.ForFloor(ZoneTileKind.ClassroomPlank)));
        for (var i = 4; i < 6; i++) regions.Add(Tile(i, 0, MaterialCatalog.ForFloor(ZoneTileKind.HallwayTile)));
        for (var i = 6; i < 16; i++) regions.Add(Tile(i, 0, MaterialCatalog.Paper));
        return regions;
    }

    private static List<MaterialRegion> Act1TileRegions()
    {
        (ZoneTileKind Kind, int From, int To)[][] rows =
        [
            [(ZoneTileKind.DormFloor, 0, 2), (ZoneTileKind.DormRug, 3, 3), (ZoneTileKind.Grass, 4, 7), (ZoneTileKind.CobblePath, 8, 11), (ZoneTileKind.RoofConcrete, 12, 15)],
            [(ZoneTileKind.ShedConcrete, 0, 3), (ZoneTileKind.IndoorWall, 4, 4), (ZoneTileKind.IndoorWainscot, 5, 5), (ZoneTileKind.BrickWall, 6, 7), (ZoneTileKind.RoofParapet, 8, 9), (ZoneTileKind.ShedWall, 10, 11), (ZoneTileKind.StairsUp, 12, 13), (ZoneTileKind.HedgeWall, 14, 14)],
            [(ZoneTileKind.RoofSparringLine, 0, 3), (ZoneTileKind.FairGround, 4, 7)]
        ];
        var regions = new List<MaterialRegion>();
        for (var row = 0; row < rows.Length; row++)
            foreach (var (kind, from, to) in rows[row])
                for (var column = from; column <= to; column++) regions.Add(Tile(column, row, MaterialCatalog.ForFloor(kind), kind == ZoneTileKind.BrickWall ? MaterialRule.Leaves : MaterialRule.None));
        regions.Add(Tile(15, 1, MaterialCatalog.Iron with { Metal = false, Shine = 0.4f }, MaterialRule.Leaves));
        return regions;
    }

    private static IEnumerable<MaterialRegion> FixtureRegions()
    {
        yield return Of(Act1Fixtures.WallUpper, MaterialCatalog.Plaster);
        yield return Of(Act1Fixtures.WallLower, MaterialCatalog.PolishedWood);
        yield return Of(Act1Fixtures.CapWood, MaterialCatalog.Wood);
        yield return Of(Act1Fixtures.CapShed, MaterialCatalog.Wood);
        yield return Of(Act1Fixtures.CapHedge, MaterialCatalog.Leaf);
        yield return Of(Act1Fixtures.CapStone, MaterialCatalog.Stone);
        foreach (var leaves in new[] { Act1Fixtures.LeavesThick, Act1Fixtures.LeavesThin, Act1Fixtures.LeavesStray, Act1Fixtures.GrassFringe }) yield return Of(leaves, MaterialCatalog.Leaf with { Relief = 0.7f });
        yield return Of(Act1Fixtures.MirrorTop, MaterialCatalog.Cloth);
        yield return Of(Act1Fixtures.MirrorWall, MaterialCatalog.PolishedWood, MaterialRule.Mirror);
        yield return Of(Act1Fixtures.Clock, MaterialCatalog.Paper with { Shine = 0.3f, Roughness = 0.25f });
        yield return Of(Act1Fixtures.Bunting, MaterialCatalog.Cloth);
        yield return Of(Act1Fixtures.Chalkboard, new SurfaceMaterial(0.55f, 0.14f));
        yield return Of(Act1Fixtures.DoubleDoor, MaterialCatalog.PolishedWood, MaterialRule.BrassTrim);
        yield return Of(Act1Fixtures.InsideExit, MaterialCatalog.PolishedWood);
        yield return Of(Act1Fixtures.StairsUp, MaterialCatalog.PolishedWood);
        yield return Of(Act1Fixtures.StairsDown, MaterialCatalog.Stone);

        static MaterialRegion Of(Rectangle r, SurfaceMaterial material, MaterialRule rule = MaterialRule.None) => new(r.X, r.Y, r.Width, r.Height, material, rule);
    }

    public void Dispose()
    {
        foreach (var maps in _maps.Values.Append(_flat))
        {
            maps.Normal.Dispose();
            maps.Material.Dispose();
        }
    }
}
