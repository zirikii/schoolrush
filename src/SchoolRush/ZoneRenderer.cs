using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Renders all Willow Creek Act 1 zones at 32px logical tile scale using the bespoke
/// act1-tiles.png, act1-props.png, act1-characters.png, and act1-vfx.png atlases,
/// with foot-line Y-sorting and warm golden-hour / curfew time-of-day tinting.
/// </summary>
public sealed class ZoneRenderer
{
    private const int T = Constants.TileSize;

    // Classic indoor props from Content/props.png for homeroom desks, lockers, trophy case, etc.
    private static readonly Rectangle PropDoor = new(0, 0, 32, 64);
    private static readonly Rectangle PropTeacherDesk = new(64, 0, 64, 48);
    private static readonly Rectangle PropCubby = new(0, 64, 64, 48);
    private static readonly Rectangle PropTrophy = new(64, 64, 64, 48);
    private static readonly Rectangle PropEasel = new(128, 64, 64, 48);
    private static readonly Rectangle PropNotice = new(192, 64, 64, 48);
    private static readonly Rectangle PropLamp = new(96, 112, 32, 48);
    private static readonly Rectangle PropGlobe = new(128, 112, 32, 48);
    private static Rectangle PropLocker(int idx) => new((idx & 1) * 32, 112, 32, 48);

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
                DrawActor(captured.SpriteRow, captured.Facing, captured.WalkPhase, captured.WorldX, captured.WorldY, ox, oy, captured.Name, hasQuest, isPlayer: false, combatPoseCol: null, time)));
        }

        if (state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == zone.Id)
        {
            // Danny Okafor is row 4 on act1-characters.png
            draws.Add((WorldGeometry.ActorSortY(state.Sidekick.WorldY), draws.Count, () =>
                DrawActor(4, state.Sidekick.Facing, state.Sidekick.WalkPhase, state.Sidekick.WorldX, state.Sidekick.WorldY, ox, oy, "Danny", false, isPlayer: false, combatPoseCol: null, time)));
        }

        combatRenderer?.AddWorldActorDraws(state, zone.Id, ox, oy, time, draws);

        foreach (var p in state.Players)
        {
            if (!p.IsConnected || p.Zone != zone.Id) continue;
            var captured = p;
            var combatPose = ResolvePlayerCombatPose(state, captured);
            draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () =>
                DrawActor(captured.SpriteRow, captured.Facing, captured.WalkPhase, captured.WorldX, captured.WorldY, ox, oy, captured.Name, false, isPlayer: true, combatPose, time)));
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
            var py = oy + (int)MathF.Round(prompt.WorldY * T) - 44 + (int)MathF.Round(MathF.Sin(time * 5f) * 2f);
            if (_art.Act1Vfx != null && prompt.NpcId != null)
            {
                var qCol = ((int)(time * 3f) & 1) == 0 ? 2 : 3;
                _batch.Draw(_art.Act1Vfx, new Rectangle(px - 10, py - 10, 20, 20), Act1Atlas.VfxRect(qCol, 2), Color.White);
            }
            else
            {
                Fill(px - 7, py - 7, 14, 14, new Color(42, 24, 16));
                Fill(px - 6, py - 6, 12, 12, new Color(255, 244, 196));
                DrawPixelText(prompt.NpcId != null ? "?" : "E", px - 3, py - 5, new Color(46, 118, 62));
            }
        }

        DrawCallouts(state, zone.Id, ox, oy);
        DrawTimeOfDayTint(state, zone);
        overlay?.DrawCurfewWorldExtras(state, zone, ox, oy, time);
    }

    private static int? ResolvePlayerCombatPose(GameState state, PlayerState player)
    {
        if (state.Combat is not { Active: true } combat || combat.Zone != player.Zone) return null;
        var pc = combat.GetOrCreatePlayerCombat(player.PlayerId);
        if (pc.Downed || pc.HurtFlashTimer > 0.04f) return 22;
        if (pc.DodgeTimer > 0f) return player.Facing == Direction.W ? 21 : 20;
        if (pc.AttackTimer > 0f) return player.Facing == Direction.W ? 17 : 16;
        if (pc.IsBlocking) return player.Facing is Direction.W or Direction.N ? 19 : 18;
        return null;
    }

    private void DrawTiles(ZoneDefinition zone, int ox, int oy, float time)
    {
        for (var y = 0; y < zone.Height; y++)
        {
            for (var x = 0; x < zone.Width; x++)
            {
                var dest = new Rectangle(ox + x * T, oy + y * T, T, T);
                var kind = zone.TileAt(x, y);
                DrawTile(zone, kind, x, y, dest, time);
            }
        }
    }

    private void DrawTile(ZoneDefinition zone, ZoneTileKind kind, int x, int y, Rectangle dest, float time)
    {
        var hasAct1 = _art.Act1Tiles != null;
        switch (kind)
        {
            case ZoneTileKind.DormFloor:
                if (hasAct1) BlitAct1Tile(1 + ((x + y) & 1), 0, dest);
                else BlitTile((x + y) % 4, dest, new Color(242, 224, 198));
                break;

            case ZoneTileKind.DormRug:
                if (hasAct1)
                {
                    BlitAct1Tile(3, 0, dest);
                }
                else
                {
                    Fill(dest.X, dest.Y, T, T, new Color(156, 74, 58));
                    Fill(dest.X + 2, dest.Y + 2, T - 4, T - 4, new Color(184, 98, 72));
                }
                break;

            case ZoneTileKind.DormWall:
                if (hasAct1) BlitAct1Tile(y == 1 ? 5 : 4, 1, dest);
                else BlitTile(6, dest, new Color(236, 220, 196));
                break;

            case ZoneTileKind.ClassroomPlank:
                if (hasAct1) BlitAct1Tile(1 + ((x * 3 + y) & 1), 0, dest);
                else BlitTile(y % 4 == 0 ? 1 + (x % 3) : (x + y) % 4, dest, Color.White);
                break;

            case ZoneTileKind.HallwayTile:
                BlitTile(4 + ((x + y) & 1), dest, Color.White);
                break;

            case ZoneTileKind.IndoorWall:
                if (hasAct1) BlitAct1Tile(4, 1, dest);
                else BlitTile(6, dest, Color.White);
                break;

            case ZoneTileKind.IndoorWainscot:
                if (hasAct1) BlitAct1Tile(5, 1, dest);
                else BlitTile(7, dest, Color.White);
                break;

            case ZoneTileKind.Grass:
                if (hasAct1) BlitAct1Tile(4 + (((x * 3 + y * 5) % 5 == 0) ? 1 : 0), 0, dest);
                else DrawGrassTile(dest, x, y, autumnLeaves: false);
                break;

            case ZoneTileKind.GrassLeaves:
                if (hasAct1) BlitAct1Tile(6 + ((x + y) & 1), 0, dest);
                else DrawGrassTile(dest, x, y, autumnLeaves: true);
                break;

            case ZoneTileKind.CobblePath:
                if (hasAct1) BlitAct1Tile(8 + ((x * 2 + y) % 3), 0, dest);
                else BlitTile(4 + ((x + y) & 1), dest, new Color(216, 200, 174));
                break;

            case ZoneTileKind.BrickWall:
                if (hasAct1) BlitAct1Tile((x % 4 == 1 && y == 1) ? 7 : 6, 1, dest);
                else BlitTile(15, dest, new Color(214, 152, 134));
                break;

            case ZoneTileKind.HedgeWall:
                if (hasAct1) BlitAct1Tile(14, 1, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(46, 84, 42));
                break;

            case ZoneTileKind.RoofConcrete:
                if (hasAct1) BlitAct1Tile(12 + ((x * 3 + y * 7) & 3), 0, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(146, 154, 166));
                break;

            case ZoneTileKind.RoofSparringLine:
                if (hasAct1)
                {
                    var leftIsLine = x > 0 && zone.TileAt(x - 1, y) == ZoneTileKind.RoofSparringLine;
                    var rightIsLine = x + 1 < zone.Width && zone.TileAt(x + 1, y) == ZoneTileKind.RoofSparringLine;
                    var upIsLine = y > 0 && zone.TileAt(x, y - 1) == ZoneTileKind.RoofSparringLine;
                    var downIsLine = y + 1 < zone.Height && zone.TileAt(x, y + 1) == ZoneTileKind.RoofSparringLine;
                    if (leftIsLine && rightIsLine && !upIsLine && !downIsLine)
                    {
                        BlitAct1Tile(1, 2, dest);
                    }
                    else if (upIsLine && downIsLine && !leftIsLine && !rightIsLine)
                    {
                        BlitAct1Tile(2, 2, dest);
                    }
                    else if (!leftIsLine && !upIsLine && rightIsLine && downIsLine)
                    {
                        BlitAct1Tile(0, 2, dest);
                    }
                    else if (!leftIsLine && !rightIsLine && !upIsLine && !downIsLine)
                    {
                        BlitAct1Tile(3, 2, dest);
                    }
                    else
                    {
                        // Top-right, bottom-left, bottom-right chalk corners cleanly drawn over concrete
                        BlitAct1Tile(12, 0, dest);
                        var chalk = new Color(246, 238, 214);
                        if (leftIsLine) Fill(dest.X, dest.Y + 6, 8, 2, chalk);
                        if (rightIsLine) Fill(dest.X + 6, dest.Y + 6, T - 6, 2, chalk);
                        if (upIsLine) Fill(dest.X + 6, dest.Y, 2, 8, chalk);
                        if (downIsLine) Fill(dest.X + 6, dest.Y + 6, 2, T - 6, chalk);
                    }
                }
                else
                {
                    Fill(dest.X, dest.Y, T, T, new Color(144, 152, 164));
                    Fill(dest.X + 2, dest.Y + 2, T - 4, T - 4, new Color(238, 228, 206) * 0.55f);
                }
                break;

            case ZoneTileKind.RoofParapet:
                if (hasAct1) BlitAct1Tile(y == 0 ? 9 : 8, 1, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(96, 104, 118));
                break;

            case ZoneTileKind.ShedConcrete:
                if (hasAct1)
                {
                    var oil = (x * 7 + y * 13) % 11 == 0;
                    var col = oil ? 1 : ((x + y) % 3 == 0 ? 2 : ((x + y) % 3 == 1 ? 0 : 3));
                    BlitAct1Tile(col, 1, dest);
                }
                else
                {
                    Fill(dest.X, dest.Y, T, T, new Color(94, 88, 86));
                }
                break;

            case ZoneTileKind.ShedWall:
                if (hasAct1) BlitAct1Tile((x % 5 == 2 && y == 1) ? 11 : 10, 1, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(64, 52, 48));
                break;

            case ZoneTileKind.StairsUp:
                if (hasAct1) BlitAct1Tile(12, 1, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(168, 122, 76));
                break;

            case ZoneTileKind.StairsDown:
                if (hasAct1) BlitAct1Tile(13, 1, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(128, 92, 56));
                break;

            case ZoneTileKind.PortalMat:
                if (hasAct1) BlitAct1Tile(3, 0, dest);
                else BlitTile(4, dest, new Color(224, 198, 148));
                var pulse = 0.25f + 0.2f * MathF.Sin(time * 4f);
                Fill(dest.X + 4, dest.Y + 4, T - 8, T - 8, new Color(246, 212, 118) * pulse);
                Stroke(dest.X + 4, dest.Y + 4, T - 8, T - 8, new Color(103, 42, 19));
                break;

            case ZoneTileKind.FairGround:
                if (hasAct1)
                {
                    var fairCol = y == 2 ? 6 : (((x * 5 + y * 3) % 7 == 0) ? 5 : (((x + y) % 5 == 0) ? 7 : 4));
                    BlitAct1Tile(fairCol, 2, dest);
                }
                else
                {
                    Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(164, 128, 86) : new Color(152, 118, 78));
                }
                break;

            case ZoneTileKind.MirrorWall:
                Fill(dest.X, dest.Y, T, T, new Color(96, 142, 178));
                Fill(dest.X + 3, dest.Y + 3, T - 6, T - 6, new Color(184, 224, 246));
                Fill(dest.X + 6, dest.Y + 6, 8, T - 12, new Color(244, 252, 255) * 0.85f);
                Stroke(dest.X, dest.Y, T, T, new Color(164, 112, 48));
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }

    private void DrawGrassTile(Rectangle dest, int x, int y, bool autumnLeaves)
    {
        Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(98, 144, 72) : new Color(90, 136, 66));
        if (autumnLeaves)
        {
            Fill(dest.X + 5, dest.Y + 8, 5, 4, new Color(216, 132, 54));
            Fill(dest.X + 18, dest.Y + 16, 5, 4, new Color(234, 178, 66));
        }
    }

    private void DrawWallDecor(ZoneDefinition zone, int ox, int oy)
    {
        switch (zone.Id)
        {
            case ZoneId.DormRoom:
                DrawWarmWindow(ox + 6 * T, oy + 6);
                BlitTile(13, new Rectangle(ox + 10 * T, oy + 4, T, T), Color.White);
                break;
            case ZoneId.ClassroomsHallway:
                DrawWarmWindow(ox + 2 * T, oy + 6);
                DrawWarmWindow(ox + 8 * T, oy + 6);
                BlitTile(13, new Rectangle(ox + 16 * T, oy + 4, T, T), Color.White);
                BlitTile(10, new Rectangle(ox + 1 * T, oy + 20, T, T), Color.White);
                break;
            case ZoneId.Courtyard:
                for (var wx = 2; wx <= 20; wx += 4)
                {
                    if (wx == 10) continue;
                    DrawWarmWindow(ox + wx * T, oy + 6);
                }
                break;
            case ZoneId.Rooftop:
            case ZoneId.GangHangout:
                break;
            case ZoneId.SchoolFairMaze:
                if (_art.Act1Tiles != null)
                {
                    for (var bx = 2; bx < zone.Width - 2; bx += 2)
                        BlitAct1Tile(6, 2, new Rectangle(ox + bx * T, oy + T, T, T));
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(zone.Id), zone.Id, null);
        }
    }

    private void DrawWarmWindow(int x, int y)
    {
        // Framed golden-hour boarding school window (2x1.5 tiles)
        const int w = 2 * T - 4;
        const int h = 44;
        Fill(x + 2, y, w, h, new Color(103, 56, 30));
        Fill(x + 6, y + 4, w - 8, h - 8, new Color(252, 224, 152));
        Fill(x + 6, y + 4, w - 8, 12, new Color(184, 218, 242) * 0.72f);
        // Wood mullions
        Fill(x + 2 + w / 2 - 2, y + 4, 4, h - 8, new Color(103, 56, 30));
        Fill(x + 6, y + h / 2 - 2, w - 8, 4, new Color(103, 56, 30));
        Stroke(x + 2, y, w, h, new Color(42, 24, 16));
    }

    private void DrawPortals(GameState state, ZoneDefinition zone, int ox, int oy, float time)
    {
        foreach (var portal in zone.Portals)
        {
            var x = ox + portal.TileX * T;
            var y = oy + portal.TileY * T;
            var locked = CombatSystem.ExitsClosed(state, zone.Id) ||
                         portal.RequiredFlag != null && !state.WorldFlags.Contains(portal.RequiredFlag);
            if (zone.IsIndoor && portal.TileX is 1 or 14)
            {
                _batch.Draw(_art.Props, new Rectangle(x, y - 8, 32, 64), PropDoor, Color.White);
            }
            var tagColor = locked ? new Color(255, 130, 118) : new Color(255, 244, 196);
            var bounce = (int)MathF.Round(MathF.Sin(time * 3.5f) * 1.5f);
            Fill(x + 4, y + 6 + bounce, portal.TileW * T - 8, 12, new Color(42, 24, 16) * 0.78f);
            DrawPixelText(locked ? "LOCK" : "GO", x + 8, y + 8 + bounce, tagColor);
        }
    }

    private void DrawProp(GameState state, ZoneProp prop, int ox, int oy, float time)
    {
        var x = ox + prop.TileX * T;
        var y = oy + prop.TileY * T;
        var w = prop.TileW * T;
        var h = prop.TileH * T;
        var act1Props = _art.Act1Props;

        // Soft floor shadow
        Fill(x + 4, y + h - 6, w - 8, 6, new Color(30, 18, 12) * 0.25f);

        switch (prop.Kind)
        {
            case PropKind.Bed:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x, y + h - 64, 64, 64), Act1Atlas.PropDormBed, Color.White);
                else
                    Fill(x + 2, y + 4, w - 4, h - 6, new Color(103, 42, 19));
                break;

            case PropKind.StudyDesk:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x, y + h - 48, 64, 48), Act1Atlas.PropStudyDesk, Color.White);
                else
                    _batch.Draw(_art.Props, new Rectangle(x + 8, y - 6, 48, 36), PropTeacherDesk, Color.White);
                break;

            case PropKind.PunchingBag:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 32) / 2, y + h - 60, 32, 64), Act1Atlas.PropPunchingBag, Color.White);
                else
                    Fill(x + 8, y, 16, 26, new Color(176, 52, 46));
                break;

            case PropKind.ClueCorkboard:
                if (state.Dorm.CorkboardDisguised)
                {
                    // Disguised as indie rock band poster! Clearly distinct from detective clue board.
                    if (act1Props != null)
                        _batch.Draw(act1Props, new Rectangle(x, y - 16, 64, 48), Act1Atlas.PropClubSignboard, new Color(214, 232, 255));
                    Fill(x + 8, y - 10, w - 16, 12, new Color(46, 84, 134) * 0.92f);
                    DrawPixelText("BAND!", x + 15, y - 9, new Color(255, 236, 138));
                }
                else if (act1Props != null)
                {
                    _batch.Draw(act1Props, new Rectangle(x, y - 16, 64, 48), Act1Atlas.PropClueCorkboard, Color.White);
                }
                else
                {
                    Fill(x + 2, y - 14, w - 4, 40, new Color(198, 152, 98));
                }
                break;

            case PropKind.SecretStash:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 48) / 2, y + h - 32, 48, 32), Act1Atlas.PropSecretStash, Color.White);
                else
                    Fill(x + 6, y + 4, w - 12, 24, new Color(118, 64, 34));
                break;

            case PropKind.DormPoster:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x - 8, y - 16, 48, 36), Act1Atlas.PropClubSignboard, Color.White);
                else
                    _batch.Draw(_art.Props, new Rectangle(x, y - 10, 32, 40), PropNotice, Color.White);
                break;

            case PropKind.Wardrobe:
                _batch.Draw(_art.Props, new Rectangle(x + 8, y - 8, 48, 36), PropCubby, Color.White);
                break;

            case PropKind.HomeroomDesk:
                _batch.Draw(_art.Furniture, new Rectangle(x, y - 16, 32, 48), new Rectangle(0, 0, 32, 48), Color.White);
                break;

            case PropKind.TeacherPodium:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x, y + h - 48, 64, 48), Act1Atlas.PropStudyDesk, Color.White);
                else
                    _batch.Draw(_art.Props, new Rectangle(x + 8, y - 6, 48, 36), PropTeacherDesk, Color.White);
                _batch.Draw(_art.Props, new Rectangle(x + 38, y - 18, 22, 30), PropGlobe, Color.White);
                break;

            case PropKind.StudentLockers:
                for (var ly = 0; ly < prop.TileH; ly++)
                    _batch.Draw(_art.Props, new Rectangle(x, y + ly * T - 16, 32, 48), PropLocker(prop.TileY + ly), Color.White);
                break;

            case PropKind.JanitorCloset:
                if (act1Props != null)
                {
                    _batch.Draw(act1Props, new Rectangle(x, y + h - 62, 48, 64), Act1Atlas.PropJanitorDoor, Color.White);
                    _batch.Draw(act1Props, new Rectangle(x + 38, y + h - 30, 32, 32), Act1Atlas.PropMopBucket, Color.White);
                }
                else
                {
                    _batch.Draw(_art.Props, new Rectangle(x + 4, y - 24, 32, 56), PropDoor, Color.White);
                }
                break;

            case PropKind.ClubSignboard:
            case PropKind.NoticeBoard:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 64) / 2, y + h - 46, 64, 48), Act1Atlas.PropClubSignboard, Color.White);
                else
                    _batch.Draw(_art.Props, new Rectangle(x + 12, y - 12, 40, 44), PropNotice, Color.White);
                break;

            case PropKind.TrophyCase:
                _batch.Draw(_art.Props, new Rectangle(x + 8, y - 8, 48, 36), PropTrophy, Color.White);
                if (!CaseBoard.HasClue(state.CaseBoard, "chalk_dust_case") && _art.Act1Vfx != null)
                {
                    var spCol = ((int)(time * 4f) & 1) == 0 ? 4 : 5;
                    _batch.Draw(_art.Act1Vfx, new Rectangle(x + 22, y - 12, 20, 20), Act1Atlas.VfxRect(spCol, 2), Color.White);
                }
                break;

            case PropKind.VendingStash:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 48) / 2, y + h - 62, 48, 64), Act1Atlas.PropVendingMachine, Color.White);
                else
                    _batch.Draw(_art.Furniture, new Rectangle(x + 4, y - 16, 32, 48), new Rectangle(2 * 32, 4 * 48, 32, 48), Color.White);
                break;

            case PropKind.FairgroundArch:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 128) / 2, y + h - 76, 128, 80), Act1Atlas.PropFairgroundArch, Color.White);
                else
                    Fill(x + 2, y - 28, w - 4, 16, new Color(206, 64, 56));
                break;

            case PropKind.TrainingBench:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 96) / 2, y + h - 60, 96, 64), Act1Atlas.PropBleachersStash, Color.White);
                else
                    _batch.Draw(_art.Furniture, new Rectangle(x, y - 16, 32, 48), new Rectangle(2 * 32, 7 * 48, 32, 48), Color.White);
                break;

            case PropKind.WillowTree:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 96) / 2, y + h - 106, 96, 112), Act1Atlas.PropWillowTree, Color.White);
                else
                    Fill(x - 6, y - 38, w + 12, 40, new Color(196, 134, 48));
                break;

            case PropKind.ShedGate:
                if (_art.Act1Tiles != null)
                {
                    for (var gy = 0; gy < prop.TileH; gy++)
                        BlitAct1Tile(15, 1, new Rectangle(x, y + gy * T, T, T));
                }
                else
                {
                    Fill(x + 8, y - 6, 16, h + 4, new Color(76, 82, 92));
                }
                break;

            case PropKind.FlowerPlanter:
                _batch.Draw(_art.Furniture, new Rectangle(x, y - 16, 32, 48), new Rectangle(2 * 32, 3 * 48, 32, 48), Color.White);
                break;

            case PropKind.SparringMat:
                Fill(x + 2, y + 2, w - 4, h - 4, new Color(196, 74, 58) * 0.85f);
                Stroke(x + 2, y + 2, w - 4, h - 4, new Color(255, 246, 228));
                DrawPixelText("SPAR", x + w / 2 - 14, y + h / 2 - 5, new Color(255, 246, 228));
                break;

            case PropKind.LookoutRail:
                if (_art.Act1Tiles != null)
                {
                    for (var rx = 0; rx < prop.TileW; rx++)
                        BlitAct1Tile(9, 1, new Rectangle(x + rx * T, y, T, T));
                }
                else
                {
                    Fill(x, y + 8, w, 12, new Color(118, 128, 142));
                }
                break;

            case PropKind.AirVent:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 48) / 2, y + h - 46, 48, 48), Act1Atlas.PropAirVent, Color.White);
                else
                    Fill(x + 6, y - 4, w - 12, 32, new Color(128, 138, 150));
                break;

            case PropKind.WaterTower:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 96) / 2, y + h - 92, 96, 96), Act1Atlas.PropWaterTower, Color.White);
                else
                    Fill(x + 8, y - 24, w - 16, h + 20, new Color(138, 92, 56));
                break;

            case PropKind.BadgeLockbox:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 48) / 2, y + h - 44, 48, 48), Act1Atlas.PropBadgeLockbox, Color.White);
                else
                    Fill(x + 8, y, w - 16, 28, new Color(56, 62, 74));
                if (_art.Act1Vfx != null)
                {
                    var starCol = ((int)(time * 5f)) % 4;
                    _batch.Draw(_art.Act1Vfx, new Rectangle(x + w / 2 - 10, y - 24, 20, 20), Act1Atlas.VfxRect(starCol, 3), Color.White);
                }
                break;

            case PropKind.RedChalkGraffiti:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 64) / 2, y - 14, 64, 48), Act1Atlas.PropRedChalkBanner, Color.White);
                else
                    Fill(x + 4, y - 10, w - 8, 34, new Color(56, 44, 42));
                break;

            case PropKind.CrateBarricade:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 64) / 2, y + h - 46, 64, 48), Act1Atlas.PropWoodenCrates, Color.White);
                else
                    Fill(x + 4, y - 4, w - 8, 32, new Color(148, 96, 52));
                break;

            case PropKind.BoilerConsole:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 64) / 2, y + h - 76, 64, 80), Act1Atlas.PropBoilerFurnace, Color.White);
                else
                    Fill(x + 4, y - 16, w - 8, h + 12, new Color(82, 88, 96));
                break;

            case PropKind.CottonCandyStall:
                if (act1Props != null)
                    _batch.Draw(act1Props, new Rectangle(x + (w - 96) / 2, y + h - 74, 96, 80), Act1Atlas.PropFairBoothTent, Color.White);
                else
                    Fill(x + 2, y - 14, w - 4, 22, new Color(232, 92, 118));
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
                if (_art.Act1Vfx != null)
                {
                    var sp = ((int)(time * 4f) & 1) == 0 ? 4 : 5;
                    _batch.Draw(_art.Act1Vfx, new Rectangle(x + w / 2 - 10, y - 16, 20, 20), Act1Atlas.VfxRect(sp, 2), Color.White);
                }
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
        int? combatPoseCol,
        float time)
    {
        var rect = WorldGeometry.ActorRect(worldX, worldY);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);

        // Ground shadow under feet
        Fill(dest.X + 7, dest.Bottom - 6, 18, 5, new Color(30, 18, 12) * 0.30f);

        var sheet = _art.Act1Characters ?? _art.Characters;
        var hasAct1Chars = _art.Act1Characters != null;
        var safeRow = Math.Clamp(row, 0, hasAct1Chars ? 9 : Math.Max(0, sheet.Height / WorldGeometry.ActorHeight - 1));

        Rectangle src;
        if (hasAct1Chars && combatPoseCol.HasValue)
        {
            src = new Rectangle(
                combatPoseCol.Value * WorldGeometry.ActorWidth,
                (20 + safeRow) * WorldGeometry.ActorHeight,
                WorldGeometry.ActorWidth,
                WorldGeometry.ActorHeight);
        }
        else
        {
            var dir = facing switch
            {
                Direction.N => 0,
                Direction.E => 1,
                Direction.S => 2,
                Direction.W => 3,
                _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
            };
            var moving = walkPhase > 0.01f;
            var frame = moving ? 2 + ((int)walkPhase % 4) : (((int)(time * 1.5f) + safeRow) % 2);
            src = new Rectangle(
                (dir * 7 + frame) * WorldGeometry.ActorWidth,
                safeRow * WorldGeometry.ActorHeight,
                WorldGeometry.ActorWidth,
                WorldGeometry.ActorHeight);
        }

        _batch.Draw(sheet, dest, src, Color.White);

        if (hasQuest)
        {
            var by = dest.Y - 14 + (int)MathF.Round(MathF.Sin(time * 5f) * 2f);
            if (_art.Act1Vfx != null)
            {
                var qCol = ((int)(time * 3f) & 1) == 0 ? 1 : 0;
                _batch.Draw(_art.Act1Vfx, new Rectangle(dest.X + 6, by - 4, 20, 20), Act1Atlas.VfxRect(qCol, 2), Color.White);
            }
            else
            {
                Fill(dest.X + 9, by, 14, 14, new Color(42, 24, 16));
                Fill(dest.X + 10, by + 1, 12, 12, new Color(246, 212, 118));
                DrawPixelText("!", dest.X + 13, by + 2, new Color(180, 48, 38));
            }
        }

        // Crisp miniature nameplate under character
        var label = isPlayer ? name : ShortNpcName(name);
        var lw = label.Length * 7;
        var lx = dest.X + dest.Width / 2 - lw / 2;
        var ly = dest.Bottom + 1;
        Fill(lx - 3, ly - 1, lw + 6, 11, new Color(42, 24, 16) * 0.68f);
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
        // Stagger nearby callouts vertically so labels like BONK / CONFETTI STUN never overlap!
        var placed = new List<(int X, int Y, int W)>();
        foreach (var fx in state.Callouts)
        {
            if (fx.Zone != zoneId) continue;
            var fade = Math.Clamp(1f - fx.Age / Math.Max(0.2f, fx.Duration), 0f, 1f);
            var w = fx.Text.Length * 7;
            var px = Math.Clamp(ox + (int)MathF.Round(fx.WorldX * T) - w / 2, 8, Constants.LogicalWidth - w - 8);
            var py = Math.Clamp(oy + (int)MathF.Round((fx.WorldY - 1.15f - fx.Age * 0.65f) * T), 12, Constants.LogicalHeight - 20);
            for (var tries = 0; tries < 5; tries++)
            {
                if (!placed.Any(p => Math.Abs(p.Y - py) < 12 && px < p.X + p.W + 4 && px + w + 4 > p.X)) break;
                py = Math.Max(10, py - 12);
            }
            placed.Add((px, py, w));

            var color = ParseColor(fx.ColorHex) * fade;
            Fill(px - 2, py - 1, w + 4, 11, new Color(42, 24, 16) * (0.55f * fade));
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

    private void BlitAct1Tile(int col, int row, Rectangle dest) =>
        _batch.Draw(_art.Act1Tiles!, dest, Act1Atlas.TileRect(col, row), Color.White);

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
