using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>Cells of act1-crops.png, as laid out by tools/build_crop_art.py.</summary>
public static class CropArt
{
    public const int CellW = 32;
    public const int CellH = 48;
    /// <summary>The row of a cell where a plant meets the soil.</summary>
    public const int Ground = 44;
    /// <summary>How much of the bottom of a cell an icon takes up.</summary>
    public const int IconH = 36;

    private const int ProduceColumn = 4;
    private const int PacketColumn = 5;
    private const int PantryRow = 6;

    public static readonly Rectangle WateringCan = Icon(3, PantryRow);
    public static readonly Rectangle Hay = Icon(2, PantryRow);

    public static Rectangle Plant(CropKind crop, CropStage stage) => new((int)stage * CellW, (int)crop * CellH, CellW, CellH);

    public static Rectangle Packet(CropKind crop) => Icon(PacketColumn, (int)crop);

    /// <summary>What something from the garden looks like in the basket.</summary>
    public static Rectangle Good(string itemId) => itemId switch
    {
        GardenShop.EggId => Icon(0, PantryRow),
        GardenShop.CloverId => Icon(1, PantryRow),
        _ => Icon(ProduceColumn, (int)GardenSystem.Crops.First(c => c.ItemId == itemId).Kind)
    };

    private static Rectangle Icon(int column, int row) => new(column * CellW, row * CellH + CellH - IconH, CellW, IconH);
}

/// <summary>Cells of act1-animals.png, as laid out by tools/build_animal_art.py.</summary>
public static class AnimalArt
{
    public const int Cell = 32;
    /// <summary>The row of a cell just under the feet.</summary>
    public const int Feet = 30;

    private const int Standing = 0, StepA = 1, StepB = 2, HeadDown = 3, Asleep = 12;

    /// <summary>The picture for what an animal is doing, whether it is mirrored, and how far off the ground it is in pixels.</summary>
    public static (Rectangle Source, bool Mirrored, int Lift) Frame(SchoolAnimal animal, float time)
    {
        var row = AnimalSystem.Roster.ToList().FindIndex(a => a.Id == animal.Id);
        var isHen = AnimalSystem.Roster[row].Kind == AnimalKind.Hen;
        var side = animal.Facing switch
        {
            Direction.E or Direction.W => 0,
            Direction.S => 4,
            Direction.N => 8,
            _ => throw new ArgumentOutOfRangeException(nameof(animal), animal.Facing, null)
        };
        var (column, lift) = animal.Pose switch
        {
            AnimalPose.Standing => (side + Standing, 0),
            AnimalPose.Walking when isHen => (side + ((int)animal.WalkPhase % 4) switch { 1 => StepA, 3 => StepB, _ => Standing }, 0),
            // It gathers itself, stretches out through the air and lands gathered again.
            AnimalPose.Walking => animal.WalkPhase is >= 1f and < 3f
                ? (side + StepA, (int)MathF.Round(MathF.Sin((animal.WalkPhase - 1f) * MathF.PI / 2f) * 7f))
                : (side + StepB, 0),
            // Hens look up between pecks. Bunnies don't.
            AnimalPose.Nibbling => (side + (isHen && (int)(time * 3.2f + row * 1.7f) % 5 >= 3 ? Standing : HeadDown), 0),
            AnimalPose.Sleeping => (Asleep, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(animal), animal.Pose, null)
        };
        return (new Rectangle(column * Cell, row * Cell, Cell, Cell), animal.Facing == Direction.W, lift);
    }
}

/// <summary>
/// Draws what lives and grows in the School Garden: plants, wet soil, running water, the greenhouse floor, the hens and
/// the bunnies. <see cref="ZoneRenderer"/> draws the props and decides the order.
/// </summary>
public sealed class GardenRenderer(WorldBatch batch, ContentBank art)
{
    private const int T = Constants.TileSize;
    private const float PourSeconds = 0.75f;
    private const float PuffSeconds = 0.4f;
    private const float HeartSeconds = 1.3f;

    /// <summary>The soil of each square, in pixels from the top left of the bed's picture.</summary>
    private static readonly int[] SoilLeft = [6, 34, 61];
    private static readonly int[] SoilWidth = [27, 26, 27];
    private static readonly int[] SoilTop = [9, 29];
    private const int SoilHeight = 19;
    private static readonly int[] RootY = [25, 46];

    /// <summary>How far the soil in a bed is above the ground.</summary>
    private const float SoilHigh = 8f;
    private static readonly SurfaceMaterial WetSoil = new(0.24f, 0.42f);
    private static readonly Color Water = new(126, 200, 232);
    private static readonly Color WaterLight = new(224, 246, 255);

    private readonly bool[] _wasWatered = new bool[GardenSystem.PlotCount];
    private readonly CropKind?[] _grew = new CropKind?[GardenSystem.PlotCount];
    private readonly float[] _pouredAt = Never();
    private readonly float[] _dugAt = Never();
    private readonly Dictionary<string, (bool Petted, float At)> _petted = [];
    private float _lastTime = float.NegativeInfinity;

    private static float[] Never() => [.. Enumerable.Repeat(float.NegativeInfinity, GardenSystem.PlotCount)];

    /// <summary>Notices what has changed since the last frame, so that water can fall and earth can fly.</summary>
    private void Watch(GameState state, float time)
    {
        // After a while away nobody has just done anything.
        var isFresh = time - _lastTime is >= 0f and < 0.5f;
        _lastTime = time;
        for (var i = 0; i < GardenSystem.PlotCount; i++)
        {
            var plot = state.Garden.Plots[i];
            if (isFresh && plot.Watered && !_wasWatered[i] && plot.Crop != null) _pouredAt[i] = time;
            if (isFresh && plot.Crop != _grew[i]) _dugAt[i] = time;
            (_wasWatered[i], _grew[i]) = (plot.Watered, plot.Crop);
        }
        foreach (var animal in state.Animals.Animals)
        {
            var before = _petted.GetValueOrDefault(animal.Id, (animal.PettedToday, float.NegativeInfinity));
            _petted[animal.Id] = (animal.PettedToday, isFresh && animal.PettedToday && !before.Item1 ? time : before.Item2);
        }
    }

    /// <summary>The brick floor of the greenhouse, under everything else.</summary>
    public void DrawGround(GameState state, int ox, int oy, float time)
    {
        Watch(state, time);
        if (CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) < GardenSystem.DripTier) return;
        var floor = SchoolGarden.Greenhouse;
        var (left, top, width, height) = (ox + (int)(floor.X * T), oy + (int)(floor.Y * T), (int)(floor.W * T), (int)(floor.H * T));
        const int brickW = 16, brickH = 8;
        batch.Surface = Surface.Floor(new SurfaceMaterial(0.34f, 0.36f));
        Fill(left, top, width, height, new Color(148, 112, 88));
        for (var row = 0; row * brickH < height; row++)
        {
            for (var x = row % 2 == 0 ? 0 : -brickW / 2; x < width; x += brickW)
            {
                var (from, to) = (Math.Max(0, x), Math.Min(width, x + brickW - 1));
                var tone = 0.94f + (row * 7 + x / 8 * 5) % 4 * 0.035f;
                Fill(left + from, top + row * brickH, to - from, brickH - 1, new Color((int)(202 * tone), (int)(158 * tone), (int)(124 * tone)));
            }
        }
        // The school wall still keeps the light off the floor at its foot.
        batch.Surface = Surface.Underfoot;
        Fill(left, top, width, 3, new Color(30, 18, 12) * 0.30f);
        Fill(left, top + 3, width, 4, new Color(30, 18, 12) * 0.14f);
    }

    /// <summary>Everything that stands or moves, handed over with its depth line.</summary>
    /// <param name="roofAlpha">How solid the greenhouse roof is just now, for the pipe that hangs under it.</param>
    public void AddDraws(GameState state, int ox, int oy, float time, float roofAlpha, List<(float Y, int Order, Action Draw)> draws)
    {
        var tier = CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds);
        for (var bed = 0; bed < SchoolGarden.Beds.Count; bed++)
        {
            var spot = SchoolGarden.Beds[bed];
            if (tier < spot.FromTier) continue;
            var number = bed;
            // With the bed and after it, so a plant is always on its soil.
            draws.Add((spot.TileY + GardenSystem.BedHeight, draws.Count, () => DrawBed(state, number, ox, oy, time)));
            if (GardenSystem.IsUnderGlass(state, bed * GardenSystem.PlotsPerBed))
                draws.Add((SchoolGarden.GreenhouseFrontY - 0.01f, draws.Count, () => DrawPipe(state, number, ox, oy, time, roofAlpha)));
        }
        foreach (var animal in AnimalSystem.Residents(state))
        {
            var captured = animal;
            draws.Add((WorldGeometry.ActorSortY(animal.WorldY), draws.Count, () => DrawAnimal(captured, ox, oy, time)));
        }
    }

    private static (int Left, int Top) PictureOf(int bed, int ox, int oy)
    {
        var (spot, picture) = (SchoolGarden.Beds[bed], GardenArt.Cells["bed"]);
        return (ox + spot.TileX * T + (GardenSystem.BedWidth * T - picture.W) / 2, oy + (spot.TileY + GardenSystem.BedHeight) * T - picture.H);
    }

    private static Rectangle SoilOf(int plot, int ox, int oy)
    {
        var (left, top) = PictureOf(plot / GardenSystem.PlotsPerBed, ox, oy);
        var (row, column) = Math.DivRem(plot % GardenSystem.PlotsPerBed, GardenSystem.BedWidth);
        return new(left + SoilLeft[column], top + SoilTop[row], SoilWidth[column], SoilHeight);
    }

    private void DrawBed(GameState state, int bed, int ox, int oy, float time)
    {
        var (left, top) = PictureOf(bed, ox, oy);
        var plots = Enumerable.Range(bed * GardenSystem.PlotsPerBed, GardenSystem.PlotsPerBed).ToList();
        foreach (var i in plots.Where(i => state.Garden.Plots[i].Watered))
        {
            var soil = SoilOf(i, ox, oy);
            batch.Surface = Surface.Raised(SoilHigh) with { Casts = false, Material = WetSoil };
            Fill(soil.X, soil.Y, soil.Width, soil.Height, new Color(26, 14, 18) * (batch.Recording ? 0.5f : 0.44f));
            for (var drop = 0; drop < 3; drop++) Fill(soil.X + 4 + drop * 8, soil.Y + 4 + (drop * 7 + i * 3) % 11, 2, 1, new Color(150, 190, 214) * 0.5f);
        }
        var isPiped = CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) >= GardenSystem.DripTier;
        batch.Surface = Surface.Raised(SoilHigh) with { Casts = false };
        if (isPiped) DrawCell("drip_hoses", left, top, 1f);

        foreach (var i in plots)
        {
            var soil = SoilOf(i, ox, oy);
            var middle = soil.X + soil.Width / 2;
            var root = top + RootY[i % GardenSystem.PlotsPerBed / GardenSystem.BedWidth];
            if (state.Garden.Plots[i].Crop is { } crop)
            {
                var stage = GardenSystem.StageOf(state, i);
                // Ripe plants nod in the breeze, one after another along the row.
                var sway = stage == CropStage.Ready && MathF.Sin(time * 1.6f + soil.X * 0.05f) > 0.72f ? 1 : 0;
                var source = CropArt.Plant(crop, stage);
                const int bend = 24;
                batch.Surface = Surface.Standing(root);
                batch.Draw(art.Crops, new Rectangle(middle - CropArt.CellW / 2 + sway, root - CropArt.Ground, CropArt.CellW, bend), source with { Height = bend }, Color.White);
                batch.Draw(art.Crops, new Rectangle(middle - CropArt.CellW / 2, root - CropArt.Ground + bend, CropArt.CellW, CropArt.CellH - bend), new Rectangle(source.X, source.Y + bend, source.Width, CropArt.CellH - bend), Color.White);
                batch.Surface = Surface.InAir;
                if (stage == CropStage.Ready) DrawTwinkle(middle, root - 26, time + i * 0.7f);
            }
            batch.Surface = Surface.InAir;
            DrawPuff(middle, root, time - _dugAt[i]);
            if (isPiped && !GardenSystem.IsUnderGlass(state, i)) DrawSpray(middle, root + 1, time + i * 0.21f, IsRunning(state, time));
            DrawPour(middle, root, time - _pouredAt[i], isPiped);
        }
    }

    /// <summary>Full on for the first two hours of the day, and a short turn every few seconds after that.</summary>
    private static bool IsRunning(GameState state, float time) => state.Clock.Hour < 9 || time % 7f < 2.2f;

    /// <summary>A brass dripper throwing little arcs to both sides, or only letting a drop go now and then.</summary>
    private void DrawSpray(int x, int y, float time, bool isRunning)
    {
        if (!isRunning)
        {
            var fall = time * 0.9f % 1f;
            if (fall < 0.5f) Fill(x + 3, y - 1 + (int)(fall * 8f), 1, 2, Water);
            return;
        }
        const int drops = 5;
        for (var i = 0; i < drops; i++)
        {
            var along = (time * 1.5f + i / (float)drops) % 1f;
            var up = (int)(MathF.Sin(along * MathF.PI) * 11f);
            foreach (var side in new[] { -1, 1 })
            {
                var dropX = x + side * (int)(2f + along * 11f);
                Fill(dropX, y - 2 - up, 2, 2, Water);
                Fill(dropX, y - 2 - up, 1, 1, WaterLight);
            }
        }
    }

    private void DrawPipe(GameState state, int bed, int ox, int oy, float time, float alpha)
    {
        const int above = 30, roses = 3;
        var (left, top) = PictureOf(bed, ox, oy);
        DrawCell("mist_pipe", left, top - above, alpha);
        batch.Surface = Surface.InAir;
        if (!IsRunning(state, time)) return;
        for (var rose = 0; rose < roses; rose++)
        {
            for (var i = 0; i < 9; i++)
            {
                var along = (time * 1.3f + i * 0.111f + rose * 0.05f) % 1f;
                var aside = (i - 4) * (1f + along * 2.4f);
                Fill(left + 20 + rose * 27 + (int)aside, top - above + 13 + (int)(along * 58f), 1, 3, (i % 2 == 0 ? Water : WaterLight) * 0.85f);
            }
        }
    }

    /// <summary>The can tips over a plant and a dozen drops fall from it. Where there are hoses, they do it without the can.</summary>
    private void DrawPour(int x, int root, float age, bool isPiped)
    {
        if (age is < 0f or > PourSeconds) return;
        var life = age / PourSeconds;
        for (var i = 0; i < 12; i++)
        {
            var fall = life * 2.2f - i * 0.1f;
            if (fall is < 0f or > 1f) continue;
            Fill(x - 8 + i * 7 % 17, root - 30 + (int)(fall * fall * 28f), 2, 3, i % 3 == 0 ? WaterLight : Water);
        }
        if (isPiped) return;
        var fade = Math.Min(1f, (1f - life) * 4f);
        batch.Draw(art.Crops, new Vector2(x - 12, root - 32), CropArt.WateringCan, Color.White * fade, 0.62f, new Vector2(CropArt.CellW / 2f, CropArt.IconH / 2f), 0.8f, SpriteEffects.None, 0f);
    }

    private void DrawPuff(int x, int root, float age)
    {
        if (age is < 0f or > PuffSeconds) return;
        var life = age / PuffSeconds;
        for (var i = 0; i < 8; i++)
        {
            var angle = MathF.PI * (i + 0.5f) / 8f;
            var far = 4f + life * 13f;
            Fill(x + (int)(MathF.Cos(angle) * far), root - (int)(MathF.Sin(angle) * far * 0.8f), 3 - i % 2, 2, (i % 2 == 0 ? new Color(128, 82, 52) : new Color(84, 50, 34)) * (1f - life));
        }
    }

    private void DrawTwinkle(int x, int y, float time)
    {
        var at = time * 0.55f % 1f;
        if (at > 0.22f) return;
        var arm = at is > 0.06f and < 0.16f ? 2 : 1;
        var (starX, starY) = (x + 7, y - (int)(time * 0.55f) % 3 * 4);
        Fill(starX - arm, starY, arm * 2 + 1, 1, new Color(255, 250, 220));
        Fill(starX, starY - arm, 1, arm * 2 + 1, new Color(255, 250, 220));
    }

    private void DrawAnimal(SchoolAnimal animal, int ox, int oy, float time)
    {
        var (source, mirrored, lift) = AnimalArt.Frame(animal, time);
        var x = ox + (int)MathF.Round(animal.WorldX * T);
        var foot = oy + (int)MathF.Round(WorldGeometry.FootY(animal.WorldY) * T);
        var shade = 24 - lift;
        batch.Follow(ZoneRenderer.Animals + AnimalSystem.Roster.ToList().FindIndex(a => a.Id == animal.Id), x, foot - lift);
        Act1Fixtures.DrawShadow(batch, art, new Rectangle(x - shade / 2, foot - 6, shade, 10), 0.85f - lift * 0.04f);
        batch.Draw(art.Animals, new Rectangle(x - AnimalArt.Cell / 2, foot - AnimalArt.Feet - lift, AnimalArt.Cell, AnimalArt.Cell), source, Color.White, 0f, Vector2.Zero, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);

        batch.Surface = Surface.InAir;
        if (animal.Pose == AnimalPose.Sleeping)
        {
            for (var i = 0; i < 2; i++)
            {
                var rise = (time * 0.4f + i * 0.5f + animal.WorldX) % 1f;
                DrawZ(x + 8 + (int)(rise * 6f), foot - 20 - (int)(rise * 14f), 3 + (int)(rise * 2f), new Color(236, 240, 255) * (1f - rise));
            }
        }
        var age = time - _petted.GetValueOrDefault(animal.Id, (false, float.NegativeInfinity)).Item2;
        if (age is < 0f or > HeartSeconds || art.Act1Vfx == null) return;
        var life = age / HeartSeconds;
        batch.Draw(art.Act1Vfx, new Rectangle(x - 10, foot - 48 - (int)(life * 12f), 20, 20), Act1Atlas.VfxRect(6 + ((int)(age * 5f) & 1), 2), Color.White * Math.Min(1f, (1f - life) * 3f));
    }

    private void DrawZ(int x, int y, int size, Color color)
    {
        Fill(x, y, size, 1, color);
        Fill(x, y + size - 1, size, 1, color);
        for (var i = 1; i < size - 1; i++) Fill(x + size - 1 - i, y + i, 1, 1, color);
    }

    /// <summary>The picture for a prop that shows what is in it.</summary>
    public static PropSprite SpriteFor(GameState state, ZoneProp prop, PropSprite usual) => prop.Kind switch
    {
        PropKind.HayTrough when !state.Animals.TroughFilled => GardenArt.Cells["hay_trough_empty"],
        PropKind.EggBasket when state.Animals.EggsWaiting > 0 => GardenArt.Cells["egg_basket_full"],
        PropKind.CloverBasket when state.Animals.CloverWaiting > 0 => GardenArt.Cells["clover_basket_full"],
        _ => usual
    };

    /// <summary>The brass hen on the pavilion's roof. She looks one way for a while, then changes her mind.</summary>
    public void DrawWeathervane(Rectangle pavilion, float time, float alpha)
    {
        int[] turns = [0, 0, 0, 0, 1, 2, 2, 2, 2, 3];
        var vane = GardenArt.Cells[$"vane_{turns[(int)(time * 2.4f) % turns.Length]}"];
        DrawCell($"vane_{turns[(int)(time * 2.4f) % turns.Length]}", pavilion.Center.X - vane.W / 2, pavilion.Y + 4 - vane.H, alpha);
    }

    /// <summary>Four corners round the square a player is about to work on.</summary>
    public void DrawTarget(int plot, int ox, int oy, float time, bool hasWork)
    {
        const int arm = 7;
        var soil = SoilOf(plot, ox, oy);
        soil.Inflate(1 + (int)MathF.Round(MathF.Sin(time * 5f) * 0.5f + 0.5f), 1);
        var color = hasWork ? new Color(255, 236, 158) : new Color(232, 220, 200) * 0.75f;
        foreach (var (grow, tone) in new[] { (1, new Color(42, 24, 16)), (0, color) })
        {
            foreach (var right in new[] { false, true })
            {
                foreach (var bottom in new[] { false, true })
                {
                    var (x, y) = (right ? soil.Right - 2 : soil.X, bottom ? soil.Bottom - 2 : soil.Y);
                    Fill((right ? soil.Right - arm : soil.X) - grow, y - grow, arm + grow * 2, 2 + grow * 2, tone);
                    Fill(x - grow, (bottom ? soil.Bottom - arm : soil.Y) - grow, 2 + grow * 2, arm + grow * 2, tone);
                }
            }
        }
    }

    private void DrawCell(string cell, int x, int y, float alpha)
    {
        var picture = GardenArt.Cells[cell];
        batch.Draw(art.Garden, new Vector2(x, y), new Rectangle(picture.X, picture.Y, picture.W, picture.H), Color.White * alpha);
    }

    private void Fill(int x, int y, int w, int h, Color color) => batch.Draw(art.Pixel, new Rectangle(x, y, w, h), color);
}
