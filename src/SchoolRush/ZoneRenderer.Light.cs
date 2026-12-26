using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// How everything in a zone stands, what shines in it, and what floats in its air. All of it is only for
/// <see cref="WorldPipeline"/>: with simple graphics nothing here draws anything.
/// </summary>
public sealed partial class ZoneRenderer
{
    /// <summary>Keys for <see cref="WorldBatch.Follow"/>, far enough apart for everyone.</summary>
    internal const int Players = 100, Npcs = 1000, Passing = 2000, Enemies = 3000, OnStage = 4000, Animals = 5000;

    /// <summary>Marks on the ground that have to be seen in any light.</summary>
    internal static readonly Surface SelfLit = Surface.Floor(new SurfaceMaterial(0.9f), 0.5f);

    private static readonly (int X, int Y)[] Stars = [(8, 5), (19, 11), (36, 4), (45, 14), (13, 22), (40, 24)];
    private const float WallHigh = 2 * T, HedgeHigh = T, TopCasts = 44f;
    private static readonly Vector3 WarmLamp = new(1.0f, 0.70f, 0.38f);
    private static readonly Vector3 CeilingLamp = new(1.0f, 0.82f, 0.58f);
    private static readonly SurfaceMaterial WindowGlass = MaterialCatalog.Glass with { Roughness = 0.05f };
    private static readonly SurfaceMaterial Puddle = new(0.045f, 0.80f);

    private SceneLight _sceneLight = SceneLighting.At(ZoneId.Courtyard, false, 12 * 60f);
    private Texture2D? _puddles;
    private ZoneDefinition _zone = WillowCreekWorld.GetZone(ZoneId.Courtyard);

    /// <summary>The light the last zone was drawn for.</summary>
    public SceneLight Light => _sceneLight;

    private void BeginLight(GameState state, ZoneDefinition zone)
    {
        _zone = zone;
        if (!_batch.Recording) return;
        _sceneLight = SceneLighting.At(zone.Id, zone.IsIndoor, state.Clock.MinuteOfDay);
        _batch.HasReflections = true;
        _batch.Surface = Surface.Floor(MaterialCatalog.ForFloor(ZoneTileKind.PaintedGround));
    }

    /// <summary>The first row of floor below a wall tile, which is the row the wall stands on.</summary>
    private static int FootRow(ZoneDefinition zone, int x, int y)
    {
        for (var below = 1; below <= 3; below++) if (IsFloor(zone, x, y + below)) return y + below;
        return y + 1;
    }

    private static Surface SurfaceOf(ZoneDefinition zone, ZoneTileKind kind, int x, int y, int oy)
    {
        if (!WillowCreekWorld.IsWallTile(kind) || kind == ZoneTileKind.MirrorWall) return Surface.Floor();
        // Indoors the light comes in through the walls, so they can't be in its way.
        var casts = !zone.IsIndoor;
        if (IsWallTop(zone, kind, x, y)) return Surface.Raised(kind == ZoneTileKind.HedgeWall ? HedgeHigh : TopCasts) with { Casts = casts };
        return Surface.Standing(oy + FootRow(zone, x, y) * T) with { Casts = casts };
    }

    /// <summary>What is drawn next hangs on the wall along the top of the zone.</summary>
    private void HangOnWall(ZoneDefinition zone, int x, int oy) =>
        _batch.Surface = Surface.Standing(oy + FootRow(zone, x, 0) * T) with { Casts = false };

    private void PlaceProp(ZoneProp prop, Rectangle dest, int ox, int oy)
    {
        if (!_batch.Recording) return;
        var bottom = oy + (prop.TileY + prop.TileH) * T;
        _batch.Surface = prop.Definition.Mount switch
        {
            PropMount.Flat => Surface.Floor(),
            PropMount.Wall => Surface.Standing(MathF.Max(dest.Bottom, oy + FootRow(_zone, prop.TileX, prop.TileY) * T)) with { Casts = false },
            PropMount.Floor => Standing(),
            _ => throw new ArgumentOutOfRangeException(nameof(prop), prop.Definition.Mount, null)
        };

        Surface Standing()
        {
            var foot = Math.Abs(dest.Bottom - bottom) <= 14 ? dest.Bottom : bottom;
            var depth = prop.Colliders.Select(c => c.H * T).DefaultIfEmpty(0f).Max();
            var isSolidBlock = dest.Width >= 22 && depth >= 10f && prop.Kind is not (PropKind.WillowTree or PropKind.WaterTower or PropKind.FlowerPlanter or PropKind.FairgroundArch
                or PropKind.GardenGate or PropKind.PenGate or PropKind.TimberFence or PropKind.TimberFenceCorner or PropKind.Scarecrow or PropKind.GreenhouseSide or PropKind.GreenhouseFront or PropKind.ShedGate
                or PropKind.HerbariumEasel or PropKind.SignedSongStand);
            // The far edge of the top is as far back as the thing is deep, but a picture that is mostly front stays that.
            var top = isSolidBlock ? MathF.Min(depth, dest.Height * (depth > T ? 0.8f : 0.4f)) : 0f;
            return Surface.Standing(foot, isSolidBlock ? dest.Height - top : 0f);
        }
    }

    /// <summary>
    /// The lamps on the ceiling, which is above the picture. They throw the pools of light down the middle of the bigger rooms.
    /// </summary>
    private void LightCeiling(ZoneDefinition zone, int ox, int oy)
    {
        if (!_batch.Recording || !zone.IsIndoor || zone.Id is ZoneId.DormRoom or ZoneId.GangHangout) return;
        // The picture ends below the top of the wall, and up there is a row of tall windows.
        var foot = oy + FootRow(zone, zone.Width / 2, 0) * T;
        for (var x = 2; x < zone.Width - 2; x += 5) _batch.Windows.Add(new WindowLight(new Rectangle(ox + x * T, foot - 152, 66, 74), foot));
        const int across = 7, down = 6;
        for (var y = 4; y < zone.Height - 1; y += down)
        {
            for (var x = 4; x < zone.Width - 1; x += across)
            {
                if (IsFloor(zone, x, y)) _batch.AddLight(ox + (x + 0.5f) * T, oy + (y + 0.5f) * T, 84f, 176f, CeilingLamp * (0.40f + 0.62f * _sceneLight.Lamps));
            }
        }
    }

    /// <summary>The lamps, fires and lit cases among the furniture.</summary>
    private void LightProp(ZoneProp prop, Rectangle dest, int oy, float time, float alpha)
    {
        var (x, foot) = ((float)dest.Center.X, (float)dest.Bottom);
        var lamps = _sceneLight.Lamps;
        switch (prop.Kind)
        {
            case PropKind.DormLamp:
                var breath = 1f + 0.03f * MathF.Sin(time * 3f);
                _batch.AddLight(x, foot + 4f, dest.Height - 10f, 190f, WarmLamp * ((0.7f + 1.9f * lamps) * breath * alpha));
                Glow(dest.Center.X, dest.Y + 12, 64, 56, new Color(255, 206, 112, 0) * ((0.12f + 0.22f * lamps) * alpha));
                break;
            case PropKind.StageLamp:
                _batch.AddLight(x, foot + 12f, dest.Height - 14f, 120f, WarmLamp * (0.5f + 0.9f * lamps));
                break;
            case PropKind.VendingStash:
                _batch.AddLight(x, foot + 14f, 34f, 84f, new Vector3(0.72f, 0.86f, 1.0f) * (0.20f + 0.75f * lamps));
                break;
            case PropKind.TrophyCase:
                _batch.AddLight(x, foot + 12f, 36f, 78f, new Vector3(1.0f, 0.80f, 0.48f) * (0.30f + 0.45f * lamps));
                break;
            case PropKind.BoilerConsole:
                var flicker = 0.86f + 0.09f * MathF.Sin(time * 9f) + 0.05f * MathF.Sin(time * 23f);
                _batch.AddLight(x, foot + 12f, 18f, 170f, new Vector3(1.0f, 0.46f, 0.16f) * (2.1f * flicker));
                break;
            case PropKind.GreenhouseFront:
                for (var i = -1; i <= 1; i++) _batch.AddLight(x + i * dest.Width * 0.3f, foot - 30f, 46f, 110f, new Vector3(1.0f, 0.78f, 0.46f) * (0.85f * lamps));
                break;
            case PropKind.HenCoop or PropKind.PavilionCoop or PropKind.CottonCandyStall:
                _batch.AddLight(x, foot + 8f, 34f, 100f, WarmLamp * (0.9f * lamps));
                break;
        }
    }

    /// <summary>
    /// The glass of a window. By day it mirrors the sky from outside and glows from inside. After dark it is the other way
    /// round: from the courtyard the school is warm and awake.
    /// </summary>
    private void DrawPanes(Rectangle pane, bool night)
    {
        var wall = _batch.Surface;
        var lamps = _sceneLight.Lamps;
        if (_sceneLight.Indoors)
        {
            _batch.Windows.Add(new WindowLight(pane, wall.Foot));
            _batch.Surface = wall with { Material = WindowGlass, Glow = night ? 0.5f : 0.62f };
            if (night)
            {
                Fill(pane.X, pane.Y, pane.Width, pane.Height, new Color(34, 44, 88));
                Fill(pane.X, pane.Bottom - 10, pane.Width, 10, new Color(58, 66, 116));
                _batch.Surface.Glow = 0.8f;
                foreach (var (x, y) in Stars) Fill(pane.X + x, pane.Y + y, 2, 2, new Color(248, 240, 204));
                return;
            }
            Fill(pane.X, pane.Y, pane.Width, pane.Height, new Color(252, 224, 152));
            Fill(pane.X, pane.Y, pane.Width, 12, new Color(184, 218, 242) * 0.72f);
            return;
        }

        _batch.Surface = wall with { Material = WindowGlass, Glow = 0.62f * MathF.Max(0f, lamps - 0.2f) };
        Fill(pane.X, pane.Y, pane.Width, pane.Height, Color.Lerp(new Color(92, 124, 152), new Color(255, 196, 104), lamps));
        // Curtains, and the light catching the top of the glass.
        var cloth = Color.Lerp(new Color(120, 132, 140), new Color(226, 138, 74), lamps);
        Fill(pane.X, pane.Y, 7, pane.Height, cloth);
        Fill(pane.Right - 7, pane.Y, 7, pane.Height, cloth);
        Fill(pane.X, pane.Y, pane.Width, 3, cloth);
        if (lamps <= 0.2f) return;
        _batch.AddLight(pane.Center.X, wall.Foot + 30f, 38f, 132f, new Vector3(1.0f, 0.62f, 0.28f) * (1.75f * (lamps - 0.2f)));
    }

    /// <summary>Rain that is still lying in the dips of the paving. It is only there to be looked at.</summary>
    private void DrawPuddles(ZoneDefinition zone, int ox, int oy)
    {
        if (!_batch.Recording || zone.IsIndoor || zone.Id is ZoneId.SchoolGate or ZoneId.CivicDay) return;
        _puddles ??= PaintPuddles(_batch.GraphicsDevice);
        _batch.Surface = Surface.Floor(Puddle);
        for (var y = 1; y < zone.Height - 2; y++)
        {
            for (var x = 1; x < zone.Width - 2; x++)
            {
                if (Scatter(x * 7 + 3, y * 11 + 5) >= 6 || !IsPaved(x, y) || !IsPaved(x + 1, y)) continue;
                var shape = Scatter(x + 17, y + 29) % PuddleShapes;
                _batch.Draw(_puddles, new Rectangle(ox + x * T + 4, oy + y * T + 6, PuddleW, PuddleH), new Rectangle(0, shape * PuddleH, PuddleW, PuddleH), Color.White);
            }
        }

        bool IsPaved(int x, int y) => zone.TileAt(x, y) is ZoneTileKind.CobblePath or ZoneTileKind.RoofConcrete or ZoneTileKind.FairGround;
    }

    private const int PuddleW = 56, PuddleH = 20, PuddleShapes = 4;

    private static Texture2D PaintPuddles(GraphicsDevice device)
    {
        var pixels = new Color[PuddleW * PuddleH * PuddleShapes];
        for (var shape = 0; shape < PuddleShapes; shape++)
        {
            for (var y = 0; y < PuddleH; y++)
            {
                for (var x = 0; x < PuddleW; x++)
                {
                    // Two overlapping ovals with a wavering edge.
                    var (px, py) = (x / 2 * 2 + 1f, y / 2 * 2 + 1f);
                    var wobble = MathF.Sin(px * 0.45f + shape * 2.1f) * 0.10f + MathF.Sin(py * 0.9f + shape) * 0.08f;
                    var first = CombatSystem.Hypot((px - 21f - shape * 2) / 19f, (py - 9f) / 8f);
                    var second = CombatSystem.Hypot((px - 38f + shape * 3) / 14f, (py - 12f) / 6.5f);
                    var edge = MathF.Min(first, second) + wobble;
                    if (edge >= 1f) continue;
                    pixels[(shape * PuddleH + y) * PuddleW + x] = edge > 0.84f ? new Color(58, 50, 48) * 0.62f : new Color(44, 52, 64) * 0.80f;
                }
            }
        }
        var texture = new Texture2D(device, PuddleW, PuddleH * PuddleShapes);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>
    /// What floats about: dust that shows in the beams of a window, pollen and seeds in the sun, and fireflies when it gets
    /// dark. Near ones are bigger and go further when the view moves, which is what gives the air its depth.
    /// </summary>
    private void DrawMotes(ZoneDefinition zone, int ox, int oy, float time)
    {
        if (!_batch.Recording) return;
        var (w, h) = (zone.Width * T, zone.Height * T);
        var lamps = _sceneLight.Lamps;
        var fireflies = !zone.IsIndoor && lamps > 0.6f;
        var count = zone.IsIndoor ? 70 : fireflies ? 44 : 54;
        for (var i = 0; i < count; i++)
        {
            var (a, b, c) = (Scatter(i * 3 + 1, 7) / 100f, Scatter(5, i * 5 + 2) / 100f, Scatter(i * 11, i + 40) / 100f);
            var near = i % 3 == 0;
            var up = 12f + c * 62f;
            var drift = near ? 1.35f : 1f;
            var x = Wrap(a * w + MathF.Sin(time * (0.21f + b * 0.2f) + i) * 22f + time * (zone.IsIndoor ? 1.6f : 5.5f) * (0.5f + c), w);
            var y = Wrap(b * h + MathF.Cos(time * (0.17f + a * 0.2f) + i * 2f) * 14f + time * (zone.IsIndoor ? -0.9f : 1.7f), h);
            var (sx, sy) = (ox * drift + x, oy + y - up);
            var twinkle = 0.55f + 0.45f * MathF.Sin(time * (1.1f + a) + i * 1.9f);
            if (fireflies)
            {
                var lit = MathF.Max(0f, MathF.Sin(time * (0.7f + a * 0.5f) + i * 2.4f));
                if (lit < 0.08f) continue;
                _batch.Surface = Surface.InAir with { Lift = up, Glow = 0.95f };
                Fill((int)sx, (int)sy, 2, 2, new Color(214, 255, 120) * lit);
                Glow((int)sx + 1, (int)sy + 1, 22, 22, new Color(176, 230, 70, 0) * (0.42f * lit));
                if (i % 4 == 0) _batch.AddLight(sx, oy + y, up * 0.5f, 46f, new Vector3(0.62f, 0.86f, 0.26f) * (0.55f * lit));
                continue;
            }
            _batch.Surface = Surface.InAir with { Lift = up, Glow = 1.35f };
            var size = near && !zone.IsIndoor ? 2 : 1;
            Fill((int)sx, (int)sy, size, size, new Color(255, 236, 190) * ((zone.IsIndoor ? 0.55f : 0.62f) * twinkle));
        }

        static float Wrap(float at, float size) => (at % size + size) % size;
    }
}
