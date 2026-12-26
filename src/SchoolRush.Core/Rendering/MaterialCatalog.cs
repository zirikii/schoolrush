namespace SchoolRush.Core;

/// <summary>
/// How a surface answers light. Shine is the mirror strength of something that isn't metal: 0 is plain, 1 is water or wax.
/// Metal, when it is set, takes its reflections' colour from the art. Glow is how much of it gives light by itself: up to
/// 0.5 only keeps it out of the dark, and past that it is a lamp.
/// </summary>
public readonly record struct SurfaceMaterial(float Roughness, float Shine = 0f, bool Metal = false, float Translucency = 0f, float Glow = 0f, float Relief = 1f);

/// <summary>What the parts of a picture are made of, told by their colour, over what the picture is made of as a whole.</summary>
public enum MaterialRule
{
    None,
    /// <summary>Yellow and gold parts are brass.</summary>
    BrassTrim,
    /// <summary>Green parts are leaves that let light through.</summary>
    Leaves,
    /// <summary>Everything that isn't a dark trunk is leaves.</summary>
    Canopy,
    /// <summary>Blue parts are water.</summary>
    Water,
    /// <summary>See-through and pale blue parts are panes.</summary>
    Panes,
    /// <summary>The brightest warm parts are lit.</summary>
    LitBulbs,
    /// <summary>Orange and yellow parts are fire.</summary>
    Fire,
    /// <summary>Pale grey parts are a mirror.</summary>
    Mirror
}

/// <summary>One picture in a sheet and what it is made of.</summary>
public readonly record struct MaterialRegion(int X, int Y, int W, int H, SurfaceMaterial Material, MaterialRule Rule = MaterialRule.None);

/// <summary>
/// What everything in the world is made of. A sheet has a material for all of it, and regions where something else is
/// drawn. Props are listed by the names in the sprite tables, so a new sprite with a known kind of name needs no entry.
/// </summary>
public static class MaterialCatalog
{
    public static readonly SurfaceMaterial
        Wood = new(0.52f, 0.16f),
        PolishedWood = new(0.30f, 0.42f),
        Cloth = new(0.92f, Relief: 0.8f),
        Paper = new(0.80f, Relief: 0.4f),
        PaintedMetal = new(0.30f, 0.50f),
        Iron = new(0.42f, Metal: true),
        Brass = new(0.26f, Metal: true),
        Stone = new(0.78f, 0.05f),
        Brick = new(0.86f, 0.03f, Relief: 1.3f),
        Plaster = new(0.88f, 0.02f, Relief: 0.4f),
        Glass = new(0.06f, 0.75f, Relief: 0.25f),
        Mirror = new(0.03f, Metal: true, Relief: 0.1f),
        Water = new(0.05f, 0.85f, Relief: 0.6f),
        Leaf = new(0.58f, 0.10f, Translucency: 0.75f, Relief: 1.25f),
        Soil = new(0.95f, Relief: 1.2f),
        Straw = new(0.85f, Translucency: 0.25f),
        Skin = new(0.66f, 0.06f, Translucency: 0.10f, Relief: 1.05f),
        Fur = new(0.88f, 0.02f, Translucency: 0.22f, Relief: 1.1f),
        Lacquer = new(0.16f, 0.60f);

    /// <summary>Name parts of props and what they mean, first match first.</summary>
    private static readonly (string Part, SurfaceMaterial Material, MaterialRule Rule)[] Named =
    [
        ("greenhouse", PaintedMetal with { Roughness = 0.45f, Shine = 0.25f }, MaterialRule.Panes),
        ("trophy_case", PolishedWood, MaterialRule.Panes),
        ("trophy_stand", PolishedWood, MaterialRule.BrassTrim),
        ("vending", PaintedMetal, MaterialRule.Panes),
        ("dunk_tank", PaintedMetal with { Roughness = 0.4f }, MaterialRule.Water),
        ("water_barrel", Wood, MaterialRule.Water),
        ("brass_pump", Brass, MaterialRule.Water),
        ("auto_feeder", Wood, MaterialRule.BrassTrim),
        ("drip_", Brass with { Roughness = 0.35f }, MaterialRule.None),
        ("mist_pipe", Brass, MaterialRule.None),
        ("vane_", Brass, MaterialRule.None),
        ("funhouse_mirror", PolishedWood, MaterialRule.Mirror),
        ("stage_lamp", Iron, MaterialRule.LitBulbs),
        ("spotlight", Iron, MaterialRule.LitBulbs),
        ("fairy_lights", Cloth, MaterialRule.LitBulbs),
        ("lamp", Brass, MaterialRule.LitBulbs),
        ("boiler", Iron, MaterialRule.Fire),
        ("lockbox", PaintedMetal, MaterialRule.BrassTrim),
        ("locker", PaintedMetal with { Roughness = 0.40f, Shine = 0.24f }, MaterialRule.None),
        ("air_vent", PaintedMetal with { Roughness = 0.45f }, MaterialRule.None),
        ("shed_gate", Iron, MaterialRule.None),
        ("confetti_cannon", PaintedMetal, MaterialRule.BrassTrim),
        ("mic_stand", Iron with { Roughness = 0.25f }, MaterialRule.None),
        ("glockenspiel", PolishedWood, MaterialRule.BrassTrim),
        ("drum_kit", Lacquer, MaterialRule.BrassTrim),
        ("upright_piano", Lacquer, MaterialRule.None),
        ("guitar", Lacquer with { Roughness = 0.22f }, MaterialRule.None),
        ("instrument_cases", new SurfaceMaterial(0.42f, 0.3f), MaterialRule.None),
        ("camp_stool", Cloth, MaterialRule.None),
        ("stool", PolishedWood, MaterialRule.None),
        ("stage_boards", PolishedWood, MaterialRule.None),
        ("stage_", PolishedWood, MaterialRule.None),
        ("music_board", new SurfaceMaterial(0.55f, 0.14f), MaterialRule.None),
        ("ribbon_shelf", PolishedWood, MaterialRule.BrassTrim),
        ("honor_", PolishedWood, MaterialRule.BrassTrim),
        ("ribbon", Cloth, MaterialRule.BrassTrim),
        ("curtain", Cloth with { Roughness = 0.75f, Shine = 0.05f, Relief = 1.4f }, MaterialRule.None),
        ("pelmet", Cloth, MaterialRule.BrassTrim),
        ("banner", Cloth, MaterialRule.None),
        ("rug", Cloth, MaterialRule.None),
        ("sparring_mat", new SurfaceMaterial(0.6f, 0.12f), MaterialRule.None),
        ("bed_", Cloth, MaterialRule.None),
        ("bag_", new SurfaceMaterial(0.42f, 0.28f), MaterialRule.None),
        ("punching_bag", new SurfaceMaterial(0.42f, 0.28f), MaterialRule.None),
        ("cushion", Cloth, MaterialRule.None),
        ("picnic_blanket", Cloth, MaterialRule.None),
        ("picnic_basket", Straw, MaterialRule.None),
        ("herbarium_easel", Wood, MaterialRule.None),
        ("song_stand", PolishedWood, MaterialRule.None),
        ("tea_crate", Wood, MaterialRule.None),
        ("poster", Paper, MaterialRule.None),
        ("willow", Leaf, MaterialRule.Canopy),
        ("clover", Straw, MaterialRule.Leaves),
        ("planter", Wood, MaterialRule.Leaves),
        ("chamomile", Stone, MaterialRule.Leaves),
        ("gate_", Wood, MaterialRule.Leaves),
        ("pavilion", Wood, MaterialRule.None),
        ("coop", Wood, MaterialRule.None),
        ("hay_", Straw, MaterialRule.None),
        ("straw", Straw, MaterialRule.None),
        ("staked_ground", Soil, MaterialRule.None),
        ("scarecrow", Cloth, MaterialRule.None),
        ("mop_bucket", PaintedMetal, MaterialRule.Water),
        ("tool_rack", Wood, MaterialRule.None),
        ("fence_", Wood, MaterialRule.None)
    ];

    public static (SurfaceMaterial Material, MaterialRule Rule) ForProp(string name)
    {
        foreach (var (part, material, rule) in Named)
            if (name.Contains(part, StringComparison.Ordinal)) return (material, rule);
        return (Wood, MaterialRule.BrassTrim);
    }

    /// <summary>Every named sprite on one of the prop sheets, with its material.</summary>
    public static IReadOnlyList<MaterialRegion> RegionsOf(PropSheet sheet) =>
        [.. AllSprites().Where(s => s.Sprite.Sheet == sheet).Select(s =>
        {
            var (material, rule) = ForProp(s.Name);
            // The garden's bed is a box of soil, and the ones in the dorm have covers on.
            if (s.Name == "bed") material = Soil;
            return new MaterialRegion(s.Sprite.X, s.Sprite.Y, s.Sprite.W, s.Sprite.H, material, rule);
        })];

    public static IEnumerable<(string Name, PropSprite Sprite)> AllSprites()
    {
        foreach (var table in new[] { PropSprites.Facings, PropSprites.Act1, MusicArt.Cells, GardenArt.Cells, CozyArt.Cells, KeepsakeArt.Cells })
            foreach (var (name, sprite) in table) yield return (name, sprite);
        yield return ("planter", PropSprites.Planter);
        yield return ("water_tower", PropSprites.WaterTower);
        foreach (var facing in Enum.GetValues<Direction>()) yield return ("chair", PropSprites.Chair(facing));
    }

    /// <summary>What a floor is made of. How wet or waxed it is decides what can be seen in it.</summary>
    public static SurfaceMaterial ForFloor(ZoneTileKind kind) => kind switch
    {
        ZoneTileKind.HallwayTile => new(0.11f, 0.70f, Relief: 0.45f),
        ZoneTileKind.StageBoards => new(0.14f, 0.66f, Relief: 0.7f),
        ZoneTileKind.ClassroomPlank => new(0.20f, 0.52f, Relief: 0.7f),
        ZoneTileKind.DormFloor => new(0.28f, 0.40f, Relief: 0.7f),
        ZoneTileKind.DormRug or ZoneTileKind.PortalMat => Cloth,
        ZoneTileKind.Grass or ZoneTileKind.GrassLeaves => new(0.90f, 0.02f, Translucency: 0.30f, Relief: 1.2f),
        ZoneTileKind.CobblePath => new(0.66f, 0.12f, Relief: 1.35f),
        ZoneTileKind.RoofConcrete or ZoneTileKind.RoofSparringLine => new(0.70f, 0.10f, Relief: 0.8f),
        ZoneTileKind.ShedConcrete => new(0.48f, 0.24f, Relief: 0.8f),
        ZoneTileKind.StairsUp or ZoneTileKind.StairsDown => Wood,
        ZoneTileKind.FairGround => Soil with { Relief = 0.9f },
        ZoneTileKind.PaintedGround or ZoneTileKind.PaintedWall => new(0.9f, Relief: 0.3f),
        ZoneTileKind.DormWall or ZoneTileKind.IndoorWall => Plaster,
        ZoneTileKind.IndoorWainscot => PolishedWood,
        ZoneTileKind.BrickWall => Brick,
        ZoneTileKind.HedgeWall => Leaf,
        ZoneTileKind.RoofParapet => Stone,
        ZoneTileKind.ShedWall => Wood,
        ZoneTileKind.MirrorWall => Mirror,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
