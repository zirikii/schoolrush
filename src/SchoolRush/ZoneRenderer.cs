using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Renders any of the 5 Willow Creek zones onto the 800x480 world target on the 32px grid,
/// with foot-line Y-sorting, warm time-of-day tinting, and clean fallbacks ready for Slice 4 art.
/// </summary>
public sealed class ZoneRenderer
{
    private const int T = WorldGeometry.Tile;

    private static readonly Rectangle PropDoor = new(128, 0, 32, 64);
    private static readonly Rectangle PropNotice = new(192, 0, 32, 48);
    private static readonly Rectangle PropTrophy = new(0, 64, 48, 36);
    private static readonly Rectangle PropGlobe = new(48, 64, 24, 32);
    private static readonly Rectangle PropLamp = new(72, 64, 24, 36);
    private static readonly Rectangle PropTeacherDesk = new(96, 64, 48, 36);
    private static readonly Rectangle PropCubby = new(176, 64, 48, 36);
    private static readonly Rectangle PropEasel = new(0, 128, 64, 48);
    private static readonly Rectangle TileWindow = new(32, 32, 64, 64);
    private static Rectangle PropLocker(int idx) => new((idx % 4) * 32, 0, 32, 48);

    private readonly SpriteBatch _batch;
    private readonly ContentBank _art;

    public ZoneRenderer(SpriteBatch batch, ContentBank art)
    {
        _batch = batch;
        _art = art;
    }

    public void DrawZone(
        GameState state,
        ZoneDefinition zone,
        float camX,
        float camY,
        float time,
        InteractablePrompt? prompt,
        MinigameOverlay? overlay = null,
        CombatRenderer? combatRenderer = null)
    {
        var ox = -(int)MathF.Round(camX);
        var oy = -(int)MathF.Round(camY);

        DrawTiles(zone, ox, oy, time);
        DrawWallDecor(zone, ox, oy);
        DrawPortals(state, zone, ox, oy, time);
        overlay?.DrawDormWorldExtras(state, zone, ox, oy, time);
        combatRenderer?.DrawWorldGroundEffects(state, zone.Id, ox, oy, time);

        var draws = new List<(float Y, int Order, Action Draw)>();

        foreach (var prop in zone.Props)
        {
            if (prop.UnlocksOnFlag != null && state.WorldFlags.Contains(prop.UnlocksOnFlag)) continue;
            var captured = prop;
            var sortY = prop.Solid ? WorldGeometry.PropSortY(prop.TileY, prop.TileH) : prop.TileY + 0.05f;
            draws.Add((sortY, draws.Count, () => DrawProp(state, captured, ox, oy, time)));
        }

        var inZoneCombat = state.Combat is { Active: true } activeC && activeC.Zone == zone.Id;
        foreach (var npc in state.Npcs)
        {
            if (npc.Zone != zone.Id) continue;
            if (npc.Id == state.Sidekick.NpcId && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following)
                continue;
            // Hide peaceful NPC duplicate when that boss is currently fighting in this zone
            if (inZoneCombat && (npc.Id == NpcId.Rocco && state.Combat!.EncounterId is CombatEncounterId.EarlyBullyAmbush or CombatEncounterId.RooftopShowdown
                || npc.Id == NpcId.ViperCrane))
                continue;
            var captured = npc;
            var hasQuest = HasActiveMilestoneFor(state, npc.Id);
            draws.Add((WorldGeometry.ActorSortY(npc.WorldY), draws.Count, () =>
                DrawActor(captured.SpriteRow, captured.Facing, captured.WalkPhase, captured.WorldX, captured.WorldY, ox, oy, captured.Name, hasQuest, isPlayer: false, time)));
        }

        if (state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == zone.Id)
        {
            draws.Add((WorldGeometry.ActorSortY(state.Sidekick.WorldY), draws.Count, () =>
                DrawActor(3, state.Sidekick.Facing, state.Sidekick.WalkPhase, state.Sidekick.WorldX, state.Sidekick.WorldY, ox, oy, "Danny", false, isPlayer: false, time)));
        }

        combatRenderer?.AddWorldActorDraws(state, zone.Id, ox, oy, time, draws);

        foreach (var p in state.Players)
        {
            if (!p.IsConnected || p.Zone != zone.Id) continue;
            var captured = p;
            draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () =>
                DrawActor(captured.SpriteRow, captured.Facing, captured.WalkPhase, captured.WorldX, captured.WorldY, ox, oy, captured.Name, false, isPlayer: true, time)));
        }

        draws.Sort((a, b) =>
        {
            var c = a.Y.CompareTo(b.Y);
            return c != 0 ? c : a.Order.CompareTo(b.Order);
        });
        foreach (var entry in draws) entry.Draw();

        combatRenderer?.DrawWorldForegroundEffects(state, zone.Id, ox, oy, time);

        if (prompt != null && (prompt.NpcId == null || !HasActiveMilestoneFor(state, prompt.NpcId.Value)))
        {
            var px = ox + (int)MathF.Round(prompt.WorldX * T);
            var py = oy + (int)MathF.Round(prompt.WorldY * T) - 42 + (int)MathF.Round(MathF.Sin(time * 5f) * 2f);
            Fill(px - 7, py - 7, 14, 14, new Color(42, 24, 16));
            Fill(px - 6, py - 6, 12, 12, new Color(255, 244, 196));
            DrawPixelText(prompt.NpcId != null ? "?" : "E", px - 3, py - 5, new Color(46, 118, 62));
        }

        DrawCallouts(state, zone.Id, ox, oy);
        DrawTimeOfDayTint(state, zone);
        overlay?.DrawCurfewWorldExtras(state, zone, ox, oy, time);
    }

    private void DrawTiles(ZoneDefinition zone, int ox, int oy, float time)
    {
        for (var y = 0; y < zone.Height; y++)
        {
            for (var x = 0; x < zone.Width; x++)
            {
                var dest = new Rectangle(ox + x * T, oy + y * T, T, T);
                var kind = zone.TileAt(x, y);
                DrawTile(kind, x, y, dest, time);
            }
        }
    }

    private void DrawTile(ZoneTileKind kind, int x, int y, Rectangle dest, float time)
    {
        switch (kind)
        {
            case ZoneTileKind.DormFloor:
                BlitTile((x + y) % 4, dest, new Color(242, 224, 198));
                break;
            case ZoneTileKind.DormRug:
                Fill(dest.X, dest.Y, T, T, new Color(156, 74, 58));
                Fill(dest.X + 2, dest.Y + 2, T - 4, T - 4, new Color(184, 98, 72));
                if ((x + y) % 2 == 0) Fill(dest.X + 10, dest.Y + 10, 12, 12, new Color(232, 184, 84) * 0.65f);
                break;
            case ZoneTileKind.DormWall:
                BlitTile(6, dest, new Color(236, 220, 196));
                break;
            case ZoneTileKind.ClassroomPlank:
                BlitTile(y % 4 == 0 ? 1 + (x % 3) : (x + y) % 4, dest, Color.White);
                break;
            case ZoneTileKind.HallwayTile:
                BlitTile(4 + ((x + y) & 1), dest, Color.White);
                break;
            case ZoneTileKind.IndoorWall:
                BlitTile(6, dest, Color.White);
                break;
            case ZoneTileKind.IndoorWainscot:
                BlitTile(7, dest, Color.White);
                break;
            case ZoneTileKind.Grass:
                DrawGrassTile(dest, x, y, autumnLeaves: false);
                break;
            case ZoneTileKind.GrassLeaves:
                DrawGrassTile(dest, x, y, autumnLeaves: true);
                break;
            case ZoneTileKind.CobblePath:
                BlitTile(4 + ((x + y) & 1), dest, new Color(216, 200, 174));
                Fill(dest.X, dest.Y, T, 1, new Color(148, 126, 98) * 0.45f);
                break;
            case ZoneTileKind.BrickWall:
                BlitTile(15, dest, new Color(214, 152, 134));
                Fill(dest.X, dest.Bottom - 3, T, 3, new Color(72, 42, 32));
                break;
            case ZoneTileKind.HedgeWall:
                Fill(dest.X, dest.Y, T, T, new Color(46, 84, 42));
                Fill(dest.X + 2, dest.Y + 2, T - 4, T - 8, new Color(68, 114, 54));
                Fill(dest.X + 5, dest.Y + 4, 10, 8, new Color(96, 146, 68));
                Fill(dest.X + 16, dest.Y + 10, 10, 8, new Color(84, 132, 60));
                break;
            case ZoneTileKind.RoofConcrete:
                Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(146, 154, 166) : new Color(138, 146, 158));
                Fill(dest.X, dest.Y, T, 1, new Color(112, 120, 132));
                Fill(dest.X, dest.Y, 1, T, new Color(112, 120, 132));
                break;
            case ZoneTileKind.RoofSparringLine:
                Fill(dest.X, dest.Y, T, T, new Color(144, 152, 164));
                Fill(dest.X + 2, dest.Y + 2, T - 4, T - 4, new Color(238, 228, 206) * 0.55f);
                Fill(dest.X + 6, dest.Y + 6, T - 12, T - 12, new Color(144, 152, 164));
                break;
            case ZoneTileKind.RoofParapet:
                Fill(dest.X, dest.Y, T, T, new Color(96, 104, 118));
                Fill(dest.X, dest.Y + 4, T, 6, new Color(172, 180, 192));
                for (var fx = 4; fx < T; fx += 8) Fill(dest.X + fx, dest.Y, 2, T, new Color(68, 76, 88) * 0.6f);
                break;
            case ZoneTileKind.ShedConcrete:
                Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(94, 88, 86) : new Color(86, 80, 78));
                if ((x * 7 + y * 13) % 9 == 0) Fill(dest.X + 6, dest.Y + 14, 12, 4, new Color(62, 54, 52));
                break;
            case ZoneTileKind.ShedWall:
                Fill(dest.X, dest.Y, T, T, new Color(64, 52, 48));
                for (var rx = 0; rx < T; rx += 8) Fill(dest.X + rx, dest.Y, 4, T, new Color(82, 68, 62));
                Fill(dest.X, dest.Bottom - 3, T, 3, new Color(42, 28, 24));
                break;
            case ZoneTileKind.StairsUp:
            case ZoneTileKind.StairsDown:
                Fill(dest.X, dest.Y, T, T, new Color(168, 122, 76));
                for (var sy = 2; sy < T; sy += 6) Fill(dest.X + 2, dest.Y + sy, T - 4, 3, new Color(114, 74, 42));
                Fill(dest.X + 10, dest.Y + 10, 12, 12, new Color(246, 212, 118) * (0.45f + 0.25f * MathF.Sin(time * 4f)));
                break;
            case ZoneTileKind.PortalMat:
                BlitTile(4, dest, new Color(224, 198, 148));
                var pulse = 0.45f + 0.25f * MathF.Sin(time * 4f);
                Fill(dest.X + 4, dest.Y + 4, T - 8, T - 8, new Color(232, 184, 84) * pulse);
                Stroke(dest.X + 4, dest.Y + 4, T - 8, T - 8, new Color(103, 42, 19));
                break;
            case ZoneTileKind.FairGround:
                Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(164, 128, 86) : new Color(152, 118, 78));
                if ((x + y) % 4 == 0) Fill(dest.X + 6, dest.Y + 6, 8, 4, new Color(228, 88, 76) * 0.65f);
                if ((x + y) % 4 == 2) Fill(dest.X + 16, dest.Y + 18, 8, 4, new Color(246, 212, 118) * 0.65f);
                break;
            case ZoneTileKind.MirrorWall:
                Fill(dest.X, dest.Y, T, T, new Color(96, 142, 178));
                Fill(dest.X + 3, dest.Y + 3, T - 6, T - 6, new Color(184, 224, 246));
                Fill(dest.X + 6, dest.Y + 6, 8, T - 12, new Color(244, 252, 255) * 0.8f);
                Stroke(dest.X, dest.Y, T, T, new Color(164, 112, 48));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }

    private void DrawGrassTile(Rectangle dest, int x, int y, bool autumnLeaves)
    {
        Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(98, 144, 72) : new Color(90, 136, 66));
        if ((x * 5 + y * 3) % 4 == 0) Fill(dest.X + 6, dest.Y + 10, 4, 2, new Color(122, 170, 86));
        if ((x * 3 + y * 7) % 5 == 0) Fill(dest.X + 18, dest.Y + 22, 4, 2, new Color(74, 114, 54));
        if (autumnLeaves)
        {
            Fill(dest.X + 5, dest.Y + 8, 5, 4, new Color(216, 132, 54));
            Fill(dest.X + 18, dest.Y + 16, 5, 4, new Color(234, 178, 66));
            Fill(dest.X + 11, dest.Y + 24, 4, 3, new Color(196, 86, 48));
        }
    }

    private void DrawWallDecor(ZoneDefinition zone, int ox, int oy)
    {
        switch (zone.Id)
        {
            case ZoneId.DormRoom:
                _batch.Draw(_art.Tiles, new Rectangle(ox + 6 * T, oy + 4, 2 * T, 2 * T), TileWindow, Color.White);
                BlitTile(13, new Rectangle(ox + 10 * T, oy + 4, T, T), Color.White);
                break;
            case ZoneId.ClassroomsHallway:
                _batch.Draw(_art.Tiles, new Rectangle(ox + 2 * T, oy + 4, 2 * T, 2 * T), TileWindow, Color.White);
                _batch.Draw(_art.Tiles, new Rectangle(ox + 8 * T, oy + 4, 2 * T, 2 * T), TileWindow, Color.White);
                BlitTile(13, new Rectangle(ox + 16 * T, oy + 4, T, T), Color.White);
                BlitTile(10, new Rectangle(ox + 1 * T, oy + 20, T, T), Color.White);
                break;
            case ZoneId.Courtyard:
                for (var wx = 2; wx <= 20; wx += 4)
                {
                    if (wx == 10) continue;
                    _batch.Draw(_art.Tiles, new Rectangle(ox + wx * T, oy + 4, 2 * T, 2 * T), TileWindow, Color.White);
                }
                break;
            case ZoneId.Rooftop:
            case ZoneId.GangHangout:
                break;
            case ZoneId.SchoolFairMaze:
                // Festive red & gold autumn fairground bunting along top brick wall
                for (var bx = 2; bx < zone.Width - 2; bx += 2)
                {
                    Fill(ox + bx * T + 4, oy + T + 6, T - 8, 10, (bx / 2) % 2 == 0 ? new Color(214, 68, 58) : new Color(246, 206, 86));
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(zone.Id), zone.Id, null);
        }
    }

    private void DrawPortals(GameState state, ZoneDefinition zone, int ox, int oy, float time)
    {
        foreach (var portal in zone.Portals)
        {
            var x = ox + portal.TileX * T;
            var y = oy + portal.TileY * T;
            var locked = portal.RequiredFlag != null && !state.WorldFlags.Contains(portal.RequiredFlag);
            if (zone.IsIndoor && portal.TileX is 1 or 14)
            {
                _batch.Draw(_art.Props, new Rectangle(x, y - 8, 32, 64), PropDoor, Color.White);
            }
            var tagColor = locked ? new Color(196, 56, 48) : new Color(255, 244, 196);
            var bounce = (int)MathF.Round(MathF.Sin(time * 3.5f) * 1.5f);
            Fill(x + 4, y + 6 + bounce, portal.TileW * T - 8, 12, new Color(42, 24, 16) * 0.72f);
            DrawPixelText(locked ? "LOCK" : "GO", x + 8, y + 8 + bounce, tagColor);
        }
    }

    private void DrawProp(GameState state, ZoneProp prop, int ox, int oy, float time)
    {
        var x = ox + prop.TileX * T;
        var y = oy + prop.TileY * T;
        var w = prop.TileW * T;
        var h = prop.TileH * T;

        // Soft floor shadow
        Fill(x + 4, y + h - 6, w - 8, 6, new Color(30, 18, 12) * 0.25f);

        switch (prop.Kind)
        {
            case PropKind.Bed:
                Fill(x + 2, y + 4, w - 4, h - 6, new Color(103, 42, 19));
                Fill(x + 6, y + 8, w - 12, 14, new Color(255, 246, 228));
                Fill(x + 6, y + 22, w - 12, h - 30, new Color(72, 114, 158));
                Fill(x + 6, y + 22, w - 12, 6, new Color(232, 184, 84));
                Stroke(x + 2, y + 4, w - 4, h - 6, new Color(42, 24, 16));
                break;

            case PropKind.StudyDesk:
                _batch.Draw(_art.Props, new Rectangle(x + 8, y - 6, 48, 36), PropTeacherDesk, Color.White);
                _batch.Draw(_art.Props, new Rectangle(x + 4, y - 10, 20, 28), PropLamp, Color.White);
                break;

            case PropKind.PunchingBag:
                Fill(x + 15, y - 14, 2, 16, new Color(84, 88, 96));
                Fill(x + 8, y, 16, 26, new Color(176, 52, 46));
                Fill(x + 11, y + 3, 5, 18, new Color(216, 86, 72));
                Stroke(x + 8, y, 16, 26, new Color(42, 24, 16));
                break;

            case PropKind.ClueCorkboard:
                Fill(x + 2, y - 14, w - 4, 40, new Color(103, 42, 19));
                if (state.Dorm.CorkboardDisguised)
                {
                    // Disguised as colorful indie rock band poster!
                    Fill(x + 6, y - 10, w - 12, 32, new Color(46, 84, 134));
                    Fill(x + 8, y - 8, w - 16, 12, new Color(242, 184, 68));
                    DrawPixelText("BAND", x + 16, y - 6, new Color(42, 24, 16));
                    DrawPixelText("LIVE!", x + 12, y + 8, new Color(255, 246, 228));
                }
                else
                {
                    Fill(x + 6, y - 10, w - 12, 32, new Color(198, 152, 98));
                    // Polaroids & red detective string
                    Fill(x + 10, y - 6, 12, 10, new Color(255, 246, 228));
                    Fill(x + 38, y - 4, 14, 11, new Color(255, 246, 228));
                    Fill(x + 22, y + 6, 14, 10, new Color(255, 246, 228));
                    Fill(x + 15, y - 2, 24, 2, new Color(204, 48, 44));
                    Fill(x + 24, y - 2, 2, 12, new Color(204, 48, 44));
                }
                Stroke(x + 2, y - 14, w - 4, 40, new Color(42, 24, 16));
                break;

            case PropKind.SecretStash:
                Fill(x + 6, y + 4, w - 12, 24, new Color(118, 64, 34));
                Fill(x + 6, y + 12, w - 12, 4, new Color(232, 184, 84));
                Fill(x + w / 2 - 4, y + 10, 8, 8, new Color(246, 212, 118));
                Stroke(x + 6, y + 4, w - 12, 24, new Color(42, 24, 16));
                break;

            case PropKind.DormPoster:
                _batch.Draw(_art.Props, new Rectangle(x, y - 10, 32, 40), PropNotice, Color.White);
                break;

            case PropKind.Wardrobe:
                _batch.Draw(_art.Props, new Rectangle(x + 8, y - 8, 48, 36), PropCubby, Color.White);
                break;

            case PropKind.HomeroomDesk:
                _batch.Draw(_art.Furniture, new Rectangle(x, y - 16, 32, 48), new Rectangle(0, 0, 32, 48), Color.White);
                break;

            case PropKind.TeacherPodium:
                _batch.Draw(_art.Props, new Rectangle(x + 8, y - 6, 48, 36), PropTeacherDesk, Color.White);
                _batch.Draw(_art.Props, new Rectangle(x + 36, y - 14, 24, 32), PropGlobe, Color.White);
                break;

            case PropKind.StudentLockers:
                for (var ly = 0; ly < prop.TileH; ly++)
                    _batch.Draw(_art.Props, new Rectangle(x, y + ly * T - 16, 32, 48), PropLocker(prop.TileY + ly), Color.White);
                break;

            case PropKind.JanitorCloset:
                _batch.Draw(_art.Props, new Rectangle(x + 4, y - 24, 32, 56), PropDoor, Color.White);
                // Mop bucket beside the door
                Fill(x + 38, y + 10, 18, 16, new Color(92, 134, 176));
                Fill(x + 46, y - 8, 3, 22, new Color(188, 146, 92));
                Stroke(x + 38, y + 10, 18, 16, new Color(42, 24, 16));
                break;

            case PropKind.ClubSignboard:
            case PropKind.NoticeBoard:
                _batch.Draw(_art.Props, new Rectangle(x + 12, y - 12, 40, 44), PropNotice, Color.White);
                break;

            case PropKind.TrophyCase:
                _batch.Draw(_art.Props, new Rectangle(x + 8, y - 8, 48, 36), PropTrophy, Color.White);
                if (!CaseBoard.HasClue(state.CaseBoard, "chalk_dust_case"))
                {
                    var glint = 0.5f + 0.5f * MathF.Sin(time * 6f);
                    Fill(x + 28, y + 2, 6, 6, new Color(255, 110, 96) * glint);
                }
                break;

            case PropKind.VendingStash:
                _batch.Draw(_art.Furniture, new Rectangle(x + 4, y - 16, 32, 48), new Rectangle(2 * 32, 4 * 48, 32, 48), Color.White);
                _batch.Draw(_art.Furniture, new Rectangle(x + 32, y - 16, 32, 48), new Rectangle(2 * 32, 2 * 48, 32, 48), Color.White);
                break;

            case PropKind.FairgroundArch:
                Fill(x + 4, y - 24, 10, 56, new Color(156, 68, 44));
                Fill(x + w - 14, y - 24, 10, 56, new Color(156, 68, 44));
                Fill(x + 2, y - 28, w - 4, 16, new Color(206, 64, 56));
                Fill(x + 6, y - 24, w - 12, 8, new Color(246, 212, 118));
                Stroke(x + 2, y - 28, w - 4, 16, new Color(42, 24, 16));
                DrawPixelText("FAIR", x + w / 2 - 14, y - 24, new Color(42, 24, 16));
                break;

            case PropKind.TrainingBench:
                _batch.Draw(_art.Furniture, new Rectangle(x, y - 16, 32, 48), new Rectangle(2 * 32, 7 * 48, 32, 48), Color.White);
                _batch.Draw(_art.Furniture, new Rectangle(x + 32, y - 16, 32, 48), new Rectangle(2 * 32, 7 * 48, 32, 48), Color.White);
                break;

            case PropKind.WillowTree:
                // Trunk + golden-autumn willow canopy
                Fill(x + w / 2 - 7, y - 4, 14, 34, new Color(103, 56, 30));
                Fill(x - 6, y - 38, w + 12, 40, new Color(196, 134, 48));
                Fill(x, y - 44, w, 28, new Color(232, 178, 66));
                Fill(x + 10, y - 40, w - 20, 14, new Color(248, 208, 96));
                Stroke(x - 6, y - 38, w + 12, 40, new Color(62, 34, 18));
                break;

            case PropKind.ShedGate:
                Fill(x + 8, y - 6, 16, h + 4, new Color(76, 82, 92));
                for (var gy = 0; gy < h; gy += 10) Fill(x + 6, y + gy, 20, 3, new Color(52, 56, 64));
                Fill(x + 12, y + h / 2 - 4, 8, 8, new Color(216, 66, 56));
                Stroke(x + 8, y - 6, 16, h + 4, new Color(42, 24, 16));
                break;

            case PropKind.FlowerPlanter:
                _batch.Draw(_art.Furniture, new Rectangle(x, y - 16, 32, 48), new Rectangle(2 * 32, 3 * 48, 32, 48), Color.White);
                break;

            case PropKind.SparringMat:
                Fill(x + 2, y + 2, w - 4, h - 4, new Color(196, 74, 58) * 0.85f);
                Stroke(x + 2, y + 2, w - 4, h - 4, new Color(255, 246, 228));
                DrawPixelText("SPAR", x + 16, y + 11, new Color(255, 246, 228));
                break;

            case PropKind.LookoutRail:
                Fill(x, y + 8, w, 12, new Color(118, 128, 142));
                Stroke(x, y + 8, w, 12, new Color(42, 24, 16));
                break;

            case PropKind.AirVent:
                Fill(x + 6, y - 4, w - 12, 32, new Color(128, 138, 150));
                for (var vy = 4; vy < 24; vy += 6) Fill(x + 12, y + vy, w - 24, 3, new Color(56, 62, 72));
                Stroke(x + 6, y - 4, w - 12, 32, new Color(42, 24, 16));
                break;

            case PropKind.WaterTower:
                Fill(x + 8, y - 24, w - 16, h + 20, new Color(138, 92, 56));
                Fill(x + 8, y - 6, w - 16, 6, new Color(72, 78, 88));
                Fill(x + 8, y + 16, w - 16, 6, new Color(72, 78, 88));
                Stroke(x + 8, y - 24, w - 16, h + 20, new Color(42, 24, 16));
                break;

            case PropKind.BadgeLockbox:
                Fill(x + 8, y, w - 16, 28, new Color(56, 62, 74));
                Fill(x + 8, y + 10, w - 16, 4, new Color(232, 184, 84));
                Fill(x + w / 2 - 4, y + 8, 8, 8, new Color(255, 224, 108));
                Stroke(x + 8, y, w - 16, 28, new Color(42, 24, 16));
                break;

            case PropKind.RedChalkGraffiti:
                Fill(x + 4, y - 10, w - 8, 34, new Color(56, 44, 42));
                Stroke(x + 4, y - 10, w - 8, 34, new Color(206, 56, 52));
                DrawPixelText("RED CHALK", x + 14, y + 2, new Color(232, 86, 76));
                break;

            case PropKind.CrateBarricade:
                Fill(x + 4, y - 4, w - 8, 32, new Color(148, 96, 52));
                Fill(x + 4, y + 10, w - 8, 4, new Color(103, 58, 28));
                Stroke(x + 4, y - 4, w - 8, 32, new Color(42, 24, 16));
                break;

            case PropKind.BoilerConsole:
                Fill(x + 4, y - 16, w - 8, h + 12, new Color(82, 88, 96));
                Fill(x + 14, y + 16, w - 28, 18, new Color(224, 104, 42));
                Fill(x + 18, y + 20, w - 36, 10, new Color(255, 204, 84));
                Stroke(x + 4, y - 16, w - 8, h + 12, new Color(42, 24, 16));
                break;

            case PropKind.CottonCandyStall:
                Fill(x + 2, y - 14, w - 4, 22, new Color(232, 92, 118));
                for (var sx = 4; sx < w - 6; sx += 12) Fill(x + sx, y - 14, 6, 22, new Color(255, 246, 228));
                Fill(x + 6, y + 8, w - 12, h - 10, new Color(164, 108, 62));
                Stroke(x + 2, y - 14, w - 4, h + 12, new Color(42, 24, 16));
                DrawPixelText("CANDY", x + 12, y + 16, new Color(255, 246, 228));
                break;

            case PropKind.FunhouseMirror:
                Fill(x + 2, y - 18, w - 4, h + 16, new Color(176, 126, 52));
                Fill(x + 6, y - 14, w - 12, h + 8, new Color(184, 228, 248));
                Fill(x + 10, y - 10, 10, h, new Color(245, 252, 255) * 0.85f);
                Stroke(x + 2, y - 18, w - 4, h + 16, new Color(42, 24, 16));
                break;

            case PropKind.DunkTank:
                Fill(x + 4, y - 4, w - 8, h + 4, new Color(76, 168, 212));
                Fill(x + 8, y, w - 16, h - 4, new Color(138, 216, 242));
                Fill(x + w - 16, y - 6, 12, 12, new Color(224, 58, 52));
                Stroke(x + 4, y - 4, w - 8, h + 4, new Color(42, 24, 16));
                DrawPixelText("DUNK", x + 10, y + 8, new Color(42, 24, 16));
                break;

            case PropKind.ConfettiCannon:
                Fill(x + 8, y + 4, w - 16, 22, new Color(196, 54, 48));
                Fill(x + 12, y + 8, w - 24, 14, new Color(246, 206, 86));
                Stroke(x + 8, y + 4, w - 16, 22, new Color(42, 24, 16));
                DrawPixelText("BOOM", x + 16, y + 10, new Color(42, 24, 16));
                break;

            default:
                _batch.Draw(_art.Props, new Rectangle(x, y - 12, 48, 40), PropEasel, Color.White);
                break;
        }
    }

    private void DrawActor(
        int row,
        Direction facing,
        float walkPhase,
        float worldX,
        float worldY,
        int ox,
        int oy,
        string name,
        bool hasQuest,
        bool isPlayer,
        float time)
    {
        var rect = WorldGeometry.ActorRect(worldX, worldY);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);

        // Ground shadow under feet
        Fill(dest.X + 7, dest.Bottom - 6, 18, 5, new Color(30, 18, 12) * 0.30f);

        var dir = facing switch
        {
            Direction.N => 0,
            Direction.E => 1,
            Direction.S => 2,
            Direction.W => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
        };
        var moving = walkPhase > 0.01f;
        var frame = moving ? 2 + ((int)walkPhase % 4) : (((int)(time * 1.5f) + row) % 2);
        var sheet = _art.Act1Characters ?? _art.Characters;
        var safeRow = Math.Clamp(row, 0, Math.Max(0, sheet.Height / WorldGeometry.ActorHeight - 1));
        var src = new Rectangle((dir * 7 + frame) * WorldGeometry.ActorWidth, safeRow * WorldGeometry.ActorHeight, WorldGeometry.ActorWidth, WorldGeometry.ActorHeight);
        _batch.Draw(sheet, dest, src, Color.White);

        if (hasQuest)
        {
            var by = dest.Y - 12 + (int)MathF.Round(MathF.Sin(time * 5f) * 2f);
            Fill(dest.X + 9, by, 14, 14, new Color(42, 24, 16));
            Fill(dest.X + 10, by + 1, 12, 12, new Color(246, 212, 118));
            DrawPixelText("!", dest.X + 13, by + 2, new Color(180, 48, 38));
        }

        // Crisp miniature nameplate under character
        var label = isPlayer ? name : ShortNpcName(name);
        var lw = label.Length * 7;
        var lx = dest.X + dest.Width / 2 - lw / 2;
        var ly = dest.Bottom + 1;
        Fill(lx - 3, ly - 1, lw + 6, 11, new Color(42, 24, 16) * 0.65f);
        DrawPixelText(label, lx, ly, isPlayer ? new Color(255, 244, 196) : new Color(246, 232, 210));
    }

    private static string ShortNpcName(string fullName)
    {
        if (fullName.StartsWith("Ms. ", StringComparison.Ordinal))
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 ? $"Ms. {parts[^1]}" : fullName;
        }
        if (fullName.StartsWith("Mr. ", StringComparison.Ordinal))
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 ? $"Mr. {parts[^1]}" : fullName;
        }
        if (fullName.StartsWith("Uncle ", StringComparison.Ordinal)) return "Uncle Lou";
        var first = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
        return first;
    }

    private void DrawCallouts(GameState state, ZoneId zoneId, int ox, int oy)
    {
        foreach (var fx in state.Callouts)
        {
            if (fx.Zone != zoneId) continue;
            var fade = Math.Clamp(1f - fx.Age / Math.Max(0.2f, fx.Duration), 0f, 1f);
            var px = ox + (int)MathF.Round(fx.WorldX * T) - fx.Text.Length * 7 / 2;
            var py = oy + (int)MathF.Round((fx.WorldY - 0.8f - fx.Age * 0.6f) * T);
            var color = ParseColor(fx.ColorHex) * fade;
            DrawPixelText(fx.Text, px + 1, py + 1, new Color(42, 24, 16) * fade);
            DrawPixelText(fx.Text, px, py, color);
        }
    }

    private void DrawTimeOfDayTint(GameState state, ZoneDefinition zone)
    {
        if (state.Clock.IsCurfew)
        {
            Fill(0, 0, Constants.LogicalWidth, Constants.LogicalHeight, new Color(24, 34, 72) * (zone.IsIndoor ? 0.16f : 0.28f));
        }
        else if (state.Clock.Hour >= 17)
        {
            Fill(0, 0, Constants.LogicalWidth, Constants.LogicalHeight, new Color(224, 128, 56) * (zone.IsIndoor ? 0.06f : 0.13f));
        }
    }

    private static bool HasActiveMilestoneFor(GameState state, NpcId id)
    {
        var active = CaseBoard.ActiveMilestone(state.CaseBoard);
        if (active.Completed) return false;
        return active.Id switch
        {
            MilestoneId.HandlerBriefing => id == NpcId.UncleLou,
            MilestoneId.CaughtCheating => id == NpcId.MsMercer,
            MilestoneId.CoverForSidekick => id == NpcId.Danny,
            MilestoneId.EarlyBullyBeatdown => id == NpcId.Rocco,
            MilestoneId.RooftopShowdown => id == NpcId.Rocco,
            MilestoneId.SchoolFairFinale => id == NpcId.ViperCrane,
            MilestoneId.TransferArrival or MilestoneId.TrainAndLevelUp or MilestoneId.GangLeaderLead => false,
            _ => throw new ArgumentOutOfRangeException(nameof(active.Id), active.Id, null)
        };
    }

    private void BlitTile(int index, Rectangle dest, Color tint) =>
        _batch.Draw(_art.Tiles, dest, new Rectangle((index % 16) * T, (index / 16) * T, T, T), tint);

    private void Fill(int x, int y, int w, int h, Color color) =>
        _batch.Draw(_art.Pixel, new Rectangle(x, y, w, h), color);

    private void Stroke(int x, int y, int w, int h, Color color)
    {
        Fill(x, y, w, 1, color);
        Fill(x, y + h - 1, w, 1, color);
        Fill(x, y, 1, h, color);
        Fill(x + w - 1, y, 1, h, color);
    }

    private void DrawPixelText(string text, int x, int y, Color color)
    {
        var cx = x;
        foreach (var ch in text)
        {
            var code = ch < 32 || ch > 127 ? 63 : ch;
            var i = code - 32;
            var src = new Rectangle((i % 16) * 8, (i / 16) * 10, 8, 10);
            _batch.Draw(_art.Font, new Rectangle(cx, y, 8, 10), src, color);
            cx += 7;
        }
    }

    private static Color ParseColor(string hex)
    {
        if (hex.StartsWith('#') && hex.Length >= 7)
        {
            return new Color(
                Convert.ToInt32(hex[1..3], 16),
                Convert.ToInt32(hex[3..5], 16),
                Convert.ToInt32(hex[5..7], 16));
        }
        return Color.White;
    }
}
