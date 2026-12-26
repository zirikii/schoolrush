using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// Renders all Willow Creek Act 1 zones at 32px logical tile scale using the bespoke
/// act1-tiles.png, act1-characters.png, and act1-vfx.png atlases, with props drawn from the shared
/// <see cref="PropCatalog"/>, foot-line Y-sorting, and warm golden-hour / curfew time-of-day tinting.
/// </summary>
public sealed partial class ZoneRenderer
{
    private const int T = Constants.TileSize;
    private const int NightHour = 20;

    private readonly WorldBatch _batch;
    private readonly ContentBank _art;
    private readonly PlayerSprites _players;
    private readonly GardenRenderer _garden;
    private readonly List<(string Text, int CenterX, int Y, Color Color)> _nameplates = [];
    private Texture2D? _glow;

    public ZoneRenderer(WorldBatch batch, ContentBank art, PlayerSprites players)
    {
        _batch = batch;
        _art = art;
        _players = players;
        _garden = new GardenRenderer(batch, art);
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

        BeginLight(state, zone);
        if (zone.Id == ZoneId.SchoolGate) _batch.Draw(_art.Act1Title ?? _art.Title, new Rectangle(ox, oy, zone.Width * T, zone.Height * T), Color.White);
        DrawTiles(zone, ox, oy, time);
        DrawPuddles(zone, ox, oy);
        HangOnWall(zone, 1, oy);
        DrawWallDecor(state, zone, ox, oy, state.Clock.Hour >= NightHour);
        if (zone.Id == ZoneId.ClassroomsHallway) DrawFairPosters(state, ox, oy);
        _batch.Surface = Surface.Floor();
        if (zone.Id == ZoneId.SchoolGarden) _garden.DrawGround(state, ox, oy, time);
        _batch.Surface = SelfLit;
        if (state.Scene == null) DrawPortals(state, zone, ox, oy, time);
        combatRenderer?.DrawWorldGroundEffects(state, zone.Id, ox, oy, time);

        _nameplates.Clear();
        var draws = new List<(float Y, int Order, Action Draw)>();
        var props = PropLayout.For(zone, state);
        var heldId = zone.Id == ZoneId.DormRoom ? SchoolLifeSystems.GetSession(state, state.LocalPlayerId)?.DormHeldId : null;

        foreach (var prop in props.OrderBy(p => p.Definition.Mount == PropMount.Flat ? 0 : 1))
        {
            if (prop.Definition.Mount == PropMount.Floor) continue;
            foreach (var part in prop.View.Parts) DrawPropPart(state, prop, part, ox, oy, time, AlphaFor(prop, heldId, []));
        }
        HangOnWall(zone, 5, oy);
        DrawHungRibbons();
        if (zone.Id == ZoneId.MusicRoom) DrawStagePool(state, ox, oy);
        foreach (var prop in props)
        {
            foreach (var solid in prop.Colliders)
            {
                var (left, bottom, width) = (ox + (int)(solid.X * T), oy + (int)(solid.Bottom * T), (int)(solid.W * T));
                var depth = Math.Clamp((int)(solid.H * T), 12, 26);
                // Leaves shade far more ground than the trunk stands on.
                if (prop.Kind == PropKind.WillowTree) Act1Fixtures.DrawShadow(_batch, _art, new Rectangle(left + width / 2 - 52, bottom - 24, 104, 34), 0.8f);
                Act1Fixtures.DrawShadow(_batch, _art, new Rectangle(left - 6, bottom - depth, width + 12, depth + 5));
            }
        }

        for (var y = 0; y < zone.Height; y++)
        {
            for (var x = 0; x < zone.Width; x++)
            {
                if (zone.TileAt(x, y) != ZoneTileKind.MirrorWall) continue;
                var (tileX, tileY) = (x, y);
                draws.Add((y + 1f, draws.Count, () => DrawMirrorWall(zone, tileX, tileY, ox, oy)));
            }
        }

        var people = PeopleIn(state, zone.Id);
        foreach (var prop in props)
        {
            if (prop.Definition.Mount != PropMount.Floor) continue;
            var captured = prop;
            var alpha = AlphaFor(prop, heldId, people);
            foreach (var part in prop.View.Parts)
                draws.Add((prop.SortY(part), draws.Count, () => DrawPropPart(state, captured, part, ox, oy, time, alpha)));
        }

        if (zone.Id == ZoneId.SchoolGarden)
        {
            var roofAlpha = props.Where(p => p.Kind == PropKind.GreenhouseFront).Select(p => AlphaFor(p, heldId, people)).FirstOrDefault(1f);
            _garden.AddDraws(state, ox, oy, time, roofAlpha, draws);
        }

        foreach (var student in WillowCreekWorld.SeatedClassmates(zone.Id, state))
        {
            draws.Add((WorldGeometry.ActorSortY(student.WorldY), draws.Count, () => DrawClassmate(student, ox, oy, time)));
        }

        for (var i = 0; i < state.Passersby.Count; i++)
        {
            var (passer, key) = (state.Passersby[i], Passing + i);
            if (passer.Zone != zone.Id) continue;
            draws.Add((WorldGeometry.ActorSortY(passer.WorldY), draws.Count, () =>
                DrawActor(key, passer.SpriteRow, passer.Facing, passer.WalkPhase, passer.WorldX, passer.WorldY, ox, oy, "", hasQuest: false, isPlayer: false, combatPoseCol: null, time, sheet: _players.SheetOf(new CastLook(CastSheet.School, passer.SpriteRow)))));
        }

        var inZoneCombat = state.Combat is { Active: true } activeC && activeC.Zone == zone.Id;
        foreach (var npc in state.Npcs)
        {
            if (npc.Zone != zone.Id || state.Scene?.Hides(npc.Id) == true) continue;
            if (npc.Id == state.Sidekick.NpcId && state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following)
                continue;
            // Hide peaceful NPC duplicate when that boss is currently fighting in this zone
            if (inZoneCombat && (npc.Id == NpcId.Rocco && state.Combat!.EncounterId is CombatEncounterId.EarlyBullyAmbush or CombatEncounterId.RooftopShowdown
                || npc.Id == NpcId.ViperCrane))
                continue;
            var captured = npc;
            var hasQuest = state.Music.Recital == null && StoryPlan.IsWaitingToTalk(state, npc.Id) || npc.Id == NpcId.Nadia && Recitals.IsCalling(state);
            var hasHeartEvent = RomanceEvents.IsWaiting(state, state.LocalPlayerId, npc.Id);
            var (name, _, look) = SceneCast.KnownAs(state, npc);
            draws.Add((WorldGeometry.ActorSortY(npc.WorldY), draws.Count, () =>
                DrawActor(Npcs + (int)captured.Id, captured.SpriteRow, captured.Facing, captured.WalkPhase, captured.WorldX, captured.WorldY - Clapping(state, captured, time), ox, oy, ShortNpcName(name), hasQuest, isPlayer: false, combatPoseCol: null, time, captured.Seated, look.Sheet == CastSheet.Act1 ? null : _players.SheetOf(look), hasHeartEvent)));
        }

        var scene = state.Scene;
        var targets = SceneDirector.TalkTargets(state);
        var onStage = 0;
        foreach (var actor in scene?.Actors ?? [])
        {
            var (captured, key) = (actor, OnStage + onStage++);
            if (actor.Look.Sheet == CastSheet.Unseen) continue;
            var underfoot = actor.Look == SceneCast.LookOf(SetPiece.ChalkArrow) || actor.Look == SceneCast.LookOf(SetPiece.ChalkSnake) || actor.Look == SceneCast.LookOf(SetPiece.ChalkTally);
            draws.Add((underfoot ? float.MinValue : WorldGeometry.ActorSortY(actor.Y), draws.Count, () =>
            {
                if (underfoot) _batch.Surface = Surface.Floor();
                if (captured.Look.Sheet == CastSheet.SetPiece) DrawSetPiece((SetPiece)captured.Look.Row, captured.X, captured.Y, ox, oy);
                else DrawActor(key, captured.Look.Row, captured.Facing, captured.WalkPhase, captured.X, captured.Y, ox, oy, captured.Npc == null ? captured.Name : ShortNpcName(captured.Name), targets.Contains(captured), isPlayer: false, combatPoseCol: null, time, captured.Seated, _players.SheetOf(captured.Look));
            }));
        }

        if (state.Mode == MultiplayerMode.Solo && state.Sidekick.Recruited && state.Sidekick.Following && state.Sidekick.Zone == zone.Id && scene?.Hides(NpcId.Danny) != true)
        {
            // Danny Okafor is row 4 on act1-characters.png
            draws.Add((WorldGeometry.ActorSortY(state.Sidekick.WorldY), draws.Count, () =>
                DrawActor(Npcs + (int)NpcId.Danny, 4, state.Sidekick.Facing, state.Sidekick.WalkPhase, state.Sidekick.WorldX, state.Sidekick.WorldY, ox, oy, "Danny", scene == null && IsDannyWaiting(state, zone.Id), isPlayer: false, combatPoseCol: null, time)));
        }

        combatRenderer?.AddWorldActorDraws(state, zone.Id, ox, oy, time, draws);

        foreach (var p in state.Players)
        {
            if (!p.IsConnected || p.Zone != zone.Id) continue;
            var captured = p;
            if (scene is { PlayersFallen: true })
            {
                draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () => 
                {
                    if (scene.Costume == SceneCostume.Mascot) DrawSetPiece(SetPiece.FallenMascot, captured.WorldX, captured.WorldY, ox, oy);
                    else DrawFallenPlayer(captured, ox, oy);
                }));
                continue;
            }
            if (scene is { LeaderSits: true } && p.PlayerId == scene.LeaderId)
            {
                draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () => DrawPlayerSittingWithUs(state, captured, ox, oy, time)));
                continue;
            }
            if (scene is { PlayersSeated: true })
            {
                draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () => DrawSeatedPlayer(captured, ox, oy, time)));
                continue;
            }
            var combatPose = ResolvePlayerCombatPose(state, captured);
            if (combatPose == null && PlaysWithBothHands(p))
            {
                draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () => DrawPlayerAtInstrument(captured, ox, oy)));
                draws.Add((MathF.Max(WorldGeometry.ActorSortY(p.WorldY), HandsSortY(p)), draws.Count, () => DrawPlayingHands(captured, ox, oy)));
                continue;
            }
            var sheet = scene is { Costume: SceneCostume.Mascot } ? _players.SheetOf(SceneCast.Mascot) : _players.Sheet(p.PlayerId);
            // A name under the feet would lie right across the instrument of whoever plays, or the plants of whoever is working on a bed.
            var hasBusyFeet = p.Performance is { InPlace: true } || zone.Id == ZoneId.SchoolGarden && RpgSimulation.FindNearbyInteractable(state, p.PlayerId)?.Plot != null;
            var name = hasBusyFeet ? "" : SceneCast.NameOf(state, captured);
            draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () =>
                DrawActor(Players + captured.PlayerId, captured.SpriteRow, captured.Facing, captured.WalkPhase, captured.WorldX, captured.WorldY, ox, oy, name, false, isPlayer: true, combatPose, time, sheet: sheet)));
            if (HoldsGuitar(captured)) draws.Add((WorldGeometry.ActorSortY(p.WorldY), draws.Count, () => DrawHeldGuitar(captured, ox, oy)));
        }

        draws.Sort((a, b) =>
        {
            var c = a.Y.CompareTo(b.Y);
            return c != 0 ? c : a.Order.CompareTo(b.Order);
        });
        foreach (var entry in draws)
        {
            // Whatever is drawn stands on the line it is sorted by, unless it says something else.
            _batch.Surface = Surface.Standing(oy + entry.Y * T);
            _batch.Rest();
            entry.Draw();
        }
        _batch.Rest();
        _batch.Surface = Surface.OnTop;
        // Six people side by side have no room for their names, and in the dark nobody needs one.
        if (zone.Id != ZoneId.MusicRoom || state.Music.Recital == null) DrawNameplates();

        overlay?.DrawDormEditorPreview(state, zone, ox, oy, time, this);
        combatRenderer?.DrawWorldForegroundEffects(state, zone.Id, ox, oy, time);
        _batch.Surface = Surface.OnTop;

        if (scene != null)
        {
            foreach (var target in targets.Where(t => t.Look.Sheet is CastSheet.Unseen or CastSheet.SetPiece))
                DrawQuestMark(ox + (int)MathF.Round(target.X * T), oy + (int)MathF.Round(target.Y * T) - 26, time);
            _batch.Surface = Surface.InAir;
            DrawSceneEffects(scene, ox, oy);
        }
        else if (prompt?.Plot is { } plot)
        {
            _garden.DrawTarget(plot, ox, oy, time, GardenSystem.TaskAt(state, state.LocalPlayer, plot) is PlotTask.Plant or PlotTask.Water or PlotTask.Harvest);
        }
        else if (prompt != null && (prompt.NpcId is not { } nearby || !StoryPlan.IsWaitingToTalk(state, nearby)))
        {
            var px = ox + (int)MathF.Round(prompt.WorldX * T);
            var py = oy + (int)MathF.Round(prompt.WorldY * T) - (prompt.AnimalId != null ? 26 : 44) + (int)MathF.Round(MathF.Sin(time * 5f) * 2f);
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

        _batch.Surface = Surface.OnTop;
        DrawCallouts(state, zone.Id, ox, oy);
        if (!_batch.Recording) DrawTimeOfDayTint(state, zone, ox, oy);
        DrawLanterns(state, zone.Id, ox, oy, time, people);
        if (zone.Id == ZoneId.MusicRoom) DrawMusicAir(state, zone, ox, oy, time);
        DrawFairyLight(state, zone, ox, oy, time);
        LightCeiling(zone, ox, oy);
        DrawMotes(zone, ox, oy, time);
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
                _batch.Surface = SurfaceOf(zone, kind, x, y, oy);
                if (IsWallTop(zone, kind, x, y)) DrawWallTop(zone, kind, x, y, dest);
                else DrawTile(zone, kind, x, y, dest, time);
                if (kind is ZoneTileKind.PaintedGround || WillowCreekWorld.IsWallTile(kind)) continue;
                DrawPathEdges(zone, kind, x, y, dest);
                DrawLeaves(zone, x, y, dest);
                // The foot of a wall keeps the light off the floor in front of it.
                if (!WillowCreekWorld.IsWallTile(zone.TileAt(x, y - 1)) || zone.TileAt(x, y - 1) == ZoneTileKind.MirrorWall) continue;
                _batch.Surface = Surface.Underfoot;
                Fill(dest.X, dest.Y, T, 3, new Color(30, 18, 12) * 0.30f);
                Fill(dest.X, dest.Y + 3, T, 4, new Color(30, 18, 12) * 0.14f);
            }
        }
    }

    /// <summary>
    /// The camera looks down from the south, so a wall shows its face only where there is floor below it, and its top
    /// everywhere else. A face is as tall as the wall: two tiles for buildings, one for a hedge.
    /// </summary>
    private static bool IsWallTop(ZoneDefinition zone, ZoneTileKind kind, int x, int y)
    {
        if (!WillowCreekWorld.IsWallTile(kind) || kind is ZoneTileKind.PaintedWall or ZoneTileKind.MirrorWall or ZoneTileKind.BrickWall) return false;
        if (IsFloor(zone, x, y + 1)) return false;
        return kind == ZoneTileKind.HedgeWall || !IsFloor(zone, x, y + 2);
    }

    private static bool IsFloor(ZoneDefinition zone, int x, int y) =>
        x >= 0 && y >= 0 && x < zone.Width && y < zone.Height && !WillowCreekWorld.IsWallTile(zone.TileAt(x, y));

    private void DrawWallTop(ZoneDefinition zone, ZoneTileKind kind, int x, int y, Rectangle dest)
    {
        var (top, edge) = kind switch
        {
            ZoneTileKind.HedgeWall => (Act1Fixtures.CapHedge, new Color(112, 118, 52)),
            ZoneTileKind.RoofParapet => (Act1Fixtures.CapStone, new Color(196, 190, 178)),
            ZoneTileKind.ShedWall => (Act1Fixtures.CapShed, new Color(112, 96, 88)),
            _ => (Act1Fixtures.CapWood, new Color(150, 94, 52))
        };
        _batch.Draw(_art.Fixtures, dest, top, Color.White);
        var ink = new Color(42, 24, 16);
        if (IsFloor(zone, x + 1, y))
        {
            Fill(dest.Right - 3, dest.Y, 2, T, edge);
            Fill(dest.Right - 1, dest.Y, 1, T, ink);
        }
        if (IsFloor(zone, x - 1, y))
        {
            Fill(dest.X + 1, dest.Y, 2, T, edge);
            Fill(dest.X, dest.Y, 1, T, ink);
        }
        if (IsFloor(zone, x, y - 1))
        {
            Fill(dest.X, dest.Y + 1, T, 2, edge);
            Fill(dest.X, dest.Y, T, 1, ink);
        }
    }

    /// <summary>Grass leans over the edge of a path, so the join isn't a ruled line.</summary>
    private void DrawPathEdges(ZoneDefinition zone, ZoneTileKind kind, int x, int y, Rectangle dest)
    {
        if (kind is not (ZoneTileKind.CobblePath or ZoneTileKind.FairGround)) return;
        var fringe = Act1Fixtures.GrassFringe;
        if (IsGrass(zone, x, y - 1)) _batch.Draw(_art.Fixtures, new Vector2(dest.X, dest.Y), fringe, Color.White);
        if (IsGrass(zone, x, y + 1)) _batch.Draw(_art.Fixtures, new Vector2(dest.X, dest.Bottom - fringe.Height), fringe, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.FlipVertically, 0f);
        if (IsGrass(zone, x - 1, y)) _batch.Draw(_art.Fixtures, new Vector2(dest.X, dest.Bottom), fringe, Color.White, -MathF.PI / 2f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        if (IsGrass(zone, x + 1, y)) _batch.Draw(_art.Fixtures, new Vector2(dest.Right, dest.Y), fringe, Color.White, MathF.PI / 2f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
    }

    private static bool IsGrass(ZoneDefinition zone, int x, int y) => zone.TileAt(x, y) is ZoneTileKind.Grass or ZoneTileKind.GrassLeaves;

    /// <summary>Fallen leaves, thick in the middle of a patch and thinning out past its edge.</summary>
    private void DrawLeaves(ZoneDefinition zone, int x, int y, Rectangle dest)
    {
        var around = 0;
        for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dy != 0) && zone.TileAt(x + dx, y + dy) == ZoneTileKind.GrassLeaves) around++;
        var here = zone.TileAt(x, y) == ZoneTileKind.GrassLeaves;
        if (!here && around == 0) return;
        var region = !here ? Act1Fixtures.LeavesStray : around >= 5 ? Act1Fixtures.LeavesThick : Act1Fixtures.LeavesThin;
        var flip = (SpriteEffects)(Scatter(x, y) % 3);
        _batch.Draw(_art.Fixtures, dest, region, Color.White, 0f, Vector2.Zero, flip, 0f);
    }

    /// <summary>A fixed number from 0 to 99 for a tile. A sum of its coordinates would lay variants out in stripes.</summary>
    private static int Scatter(int x, int y)
    {
        var h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return (int)((h ^ (h >> 16)) % 100);
    }

    private void DrawDroppedConfetti(int x, int y, Rectangle dest)
    {
        Color[] paper = [new(206, 84, 62), new(74, 126, 168), new(250, 238, 206), new(92, 144, 74)];
        for (var i = 0; i < 4; i++)
        {
            var at = Scatter(x * 5 + i, y * 7 - i);
            if (at < 45) Fill(dest.X + at * 13 % (T - 2), dest.Y + at * 29 % (T - 2), 2, 1 + at % 2, paper[at % paper.Length]);
        }
    }

    /// <summary>One frame round a whole patch of floor covering, however many tiles it is made of.</summary>
    private void DrawFramed(ZoneDefinition zone, int x, int y, Rectangle dest)
    {
        const int half = T / 2;
        var kind = zone.TileAt(x, y);
        var (left, right, up, down) = (zone.TileAt(x - 1, y) != kind, zone.TileAt(x + 1, y) != kind, zone.TileAt(x, y - 1) != kind, zone.TileAt(x, y + 1) != kind);
        var mat = Act1Atlas.TileRect(3, 0);
        for (var qy = 0; qy < 2; qy++)
        {
            for (var qx = 0; qx < 2; qx++)
            {
                var srcX = qx == 0 && left ? 0 : qx == 1 && right ? half : half / 2;
                var srcY = qy == 0 && up ? 0 : qy == 1 && down ? half : half / 2;
                _batch.Draw(_art.Act1Tiles!, new Rectangle(dest.X + qx * half, dest.Y + qy * half, half, half), new Rectangle(mat.X + srcX, mat.Y + srcY, half, half), Color.White);
            }
        }
    }

    /// <summary>
    /// A length of the mirror maze. Its top is drawn as far up the screen as the wall is tall, so people behind it
    /// are hidden to the waist and the solid tile is exactly the ground it stands on.
    /// </summary>
    private void DrawMirrorWall(ZoneDefinition zone, int x, int y, int ox, int oy)
    {
        var face = Act1Fixtures.MirrorWall;
        var bottom = oy + (y + 1) * T;
        var front = _batch.Surface;
        _batch.Surface = Surface.Raised(face.Height);
        _batch.Draw(_art.Fixtures, new Rectangle(ox + x * T, bottom - face.Height - T, T, T), Act1Fixtures.MirrorTop, Color.White);
        if (zone.TileAt(x, y - 1) != ZoneTileKind.MirrorWall) Fill(ox + x * T, bottom - face.Height - T, T, 1, new Color(42, 24, 16));
        if (zone.TileAt(x - 1, y) != ZoneTileKind.MirrorWall) Fill(ox + x * T, bottom - face.Height - T, 1, T, new Color(42, 24, 16));
        if (zone.TileAt(x + 1, y) != ZoneTileKind.MirrorWall) Fill(ox + (x + 1) * T - 1, bottom - face.Height - T, 1, T, new Color(42, 24, 16));
        _batch.Surface = front;
        if (zone.TileAt(x, y + 1) != ZoneTileKind.MirrorWall) _batch.Draw(_art.Fixtures, new Rectangle(ox + x * T, bottom - face.Height, T, face.Height), face, Color.White);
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
                    DrawFramed(zone, x, y, dest);
                }
                else
                {
                    Fill(dest.X, dest.Y, T, T, new Color(156, 74, 58));
                    Fill(dest.X + 2, dest.Y + 2, T - 4, T - 4, new Color(184, 98, 72));
                }
                break;

            case ZoneTileKind.DormWall:
            case ZoneTileKind.IndoorWall:
            case ZoneTileKind.IndoorWainscot:
                _batch.Draw(_art.Fixtures, dest, IsFloor(zone, x, y + 1) ? Act1Fixtures.WallLower : Act1Fixtures.WallUpper, Color.White);
                break;

            case ZoneTileKind.ClassroomPlank:
                if (hasAct1) BlitAct1Tile(1 + ((x * 3 + y) & 1), 0, dest);
                else BlitTile(y % 4 == 0 ? 1 + (x % 3) : (x + y) % 4, dest, Color.White);
                break;

            case ZoneTileKind.StageBoards:
                DrawStage(zone, x, y, dest);
                break;

            case ZoneTileKind.HallwayTile:
                BlitTile(4 + ((x + y) & 1), dest, Color.White);
                break;

            case ZoneTileKind.Grass:
                if (hasAct1) BlitAct1Tile(4 + (((x * 3 + y * 5) % 5 == 0) ? 1 : 0), 0, dest);
                else DrawGrassTile(dest, x, y, autumnLeaves: false);
                break;

            case ZoneTileKind.GrassLeaves:
                if (hasAct1) BlitAct1Tile(4, 0, dest);
                else DrawGrassTile(dest, x, y, autumnLeaves: true);
                break;

            case ZoneTileKind.CobblePath:
                if (hasAct1) BlitAct1Tile(Scatter(x, y) < 12 ? 9 : 8, 0, dest);
                else BlitTile(4 + ((x + y) & 1), dest, new Color(216, 200, 174));
                break;

            case ZoneTileKind.BrickWall:
                if (hasAct1) BlitAct1Tile(HasIvyArch(zone, x, y) ? 7 : 6, 1, dest);
                else BlitTile(15, dest, new Color(214, 152, 134));
                break;

            case ZoneTileKind.HedgeWall:
                if (hasAct1) BlitAct1Tile(14, 1, dest);
                else Fill(dest.X, dest.Y, T, T, new Color(46, 84, 42));
                break;

            case ZoneTileKind.RoofConcrete:
                if (hasAct1) BlitAct1Tile(Scatter(x, y) is var worn && worn < 8 ? 14 : worn < 40 ? 13 : 12, 0, dest);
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
                    var spot = Scatter(x, y);
                    BlitAct1Tile(spot < 3 ? 1 : spot < 50 ? 0 : 3, 1, dest);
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
                // DrawWallDecor puts one whole staircase over these.
                BlitTile(4 + ((x + y) & 1), dest, Color.White);
                break;

            case ZoneTileKind.StairsDown:
                Fill(dest.X, dest.Y, T, T, new Color(42, 24, 16));
                break;

            case ZoneTileKind.PortalMat:
                if (hasAct1) DrawFramed(zone, x, y, dest);
                else BlitTile(4, dest, new Color(224, 198, 148));
                Fill(dest.X, dest.Y, T, T, new Color(246, 212, 118) * (0.14f + 0.12f * MathF.Sin(time * 4f)));
                break;

            case ZoneTileKind.FairGround:
                if (hasAct1)
                {
                    BlitAct1Tile(4, 2, dest);
                    DrawDroppedConfetti(x, y, dest);
                }
                else
                {
                    Fill(dest.X, dest.Y, T, T, (x + y) % 2 == 0 ? new Color(164, 128, 86) : new Color(152, 118, 78));
                }
                break;

            case ZoneTileKind.MirrorWall:
                // It stands up with the people, so DrawMirrorWall draws it in depth order. This is the ground under it.
                BlitAct1Tile(4, 2, dest);
                break;

            case ZoneTileKind.PaintedGround:
            case ZoneTileKind.PaintedWall:
                // The picture behind the zone already shows these.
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

    private void DrawWallDecor(GameState state, ZoneDefinition zone, int ox, int oy, bool night)
    {
        switch (zone.Id)
        {
            case ZoneId.DormRoom:
                DrawWindow(ox + 6 * T, oy + 6, night);
                DrawFixture(Act1Fixtures.Clock, ox + 10 * T, oy + 8);
                break;
            case ZoneId.ClassroomsHallway:
                DrawWindow(ox + 2 * T, oy + 6, night);
                DrawWindow(ox + 8 * T, oy + 6, night);
                DrawFixture(Act1Fixtures.Clock, ox + 16 * T, oy + 8);
                DrawFixture(Act1Fixtures.Chalkboard, ox + 6 * T - Act1Fixtures.Chalkboard.Width / 2, oy + 6);
                _batch.Draw(_art.Tiles, new Rectangle(ox + 10 * T + 14, oy + 12, T - 4, T - 4), new Rectangle(11 * T + 2, 2, T - 4, T - 4), Color.White);
                _batch.Surface = Surface.Standing(oy + 4 * T);
                DrawFixture(Act1Fixtures.StairsUp, ox + 22 * T, oy + 4 * T - Act1Fixtures.StairsUp.Height);
                _batch.Surface = Surface.Floor();
                DrawFixture(Act1Fixtures.InsideExit, ox + 15 * T, oy + 15 * T, night ? new Color(92, 104, 150) : null);
                break;
            case ZoneId.Courtyard:
                // The vending machine, the notice board and the doors take the rest of the wall.
                foreach (var wx in new[] { 8, 14, 18 }) DrawWindow(ox + wx * T, oy + 6, night);
                DrawFixture(Act1Fixtures.DoubleDoor, ox + 12 * T - Act1Fixtures.DoubleDoor.Width / 2, oy + 2 * T - Act1Fixtures.DoubleDoor.Height);
                // The path runs on through the fair arch, so the hedge behind it has a gate.
                _batch.Surface = Surface.Floor();
                for (var gx = 11; gx <= 12; gx++) BlitAct1Tile(15, 1, new Rectangle(ox + gx * T, oy + 15 * T, T, T));
                break;
            case ZoneId.Rooftop:
                _batch.Surface = Surface.Floor();
                DrawFixture(Act1Fixtures.StairsDown, ox + T, oy + 10 * T);
                break;
            case ZoneId.GangHangout:
                break;
            case ZoneId.SchoolGarden:
                foreach (var wx in new[] { 6, 15, 19 }) DrawWindow(ox + wx * T, oy + 6, night);
                break;
            case ZoneId.MusicRoom:
                DrawMusicWall(state, ox, oy, night);
                break;
            case ZoneId.SchoolFairMaze:
                for (var bx = 1; bx < zone.Width - 1; bx++) DrawFixture(Act1Fixtures.Bunting, ox + bx * T, oy + T);
                break;
            case ZoneId.CivicDay:
                for (var wx = 2; wx < zone.Width - 3; wx += 4) DrawWindow(ox + wx * T, oy + 14, night);
                for (var bx = 0; bx < zone.Width; bx++) DrawFixture(Act1Fixtures.Bunting, ox + bx * T, oy);
                break;
            case ZoneId.SchoolGate:
                break;
            case ZoneId.PoliceStation:
                DrawWindow(ox + 2 * T, oy + 6, night);
                DrawWindow(ox + 15 * T + 8, oy + 6, night);
                DrawPoliceSign(ox + 7 * T + 8, oy + 8);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(zone.Id), zone.Id, null);
        }
    }

    /// <summary>A low platform: boards on top, and an edge wherever it stops short of a wall.</summary>
    private void DrawStage(ZoneDefinition zone, int x, int y, Rectangle dest)
    {
        DrawMusicArt("stage_boards", dest.X, dest.Y);
        if (IsFloor(zone, x - 1, y) && zone.TileAt(x - 1, y) != ZoneTileKind.StageBoards) DrawMusicArt("stage_side", dest.X, dest.Y);
        if (IsFloor(zone, x, y + 1) && zone.TileAt(x, y + 1) != ZoneTileKind.StageBoards) DrawMusicArt("stage_front", dest.X, dest.Bottom - MusicArt.Cells["stage_front"].H);
    }

    /// <summary>The walled-up ivy arches between the windows, where nothing else is on the wall.</summary>
    private static bool HasIvyArch(ZoneDefinition zone, int x, int y) =>
        y == 1 && zone.Id switch
        {
            ZoneId.Courtyard => x is 5 or 17,
            ZoneId.SchoolGarden => x is 1 or 4 or 17 or 22,
            _ => x % 4 == 1
        };

    private void DrawFixture(Rectangle region, int x, int y, Color? tint = null) =>
        _batch.Draw(_art.Fixtures, new Rectangle(x, y, region.Width, region.Height), region, tint ?? Color.White);

    /// <summary>A framed boarding school window, 2x1.5 tiles, golden by day and starry at night.</summary>
    private void DrawWindow(int x, int y, bool night)
    {
        const int w = 2 * T - 4;
        const int h = 44;
        Fill(x + 2, y, w, h, new Color(103, 56, 30));
        var wall = _batch.Surface;
        if (_batch.Recording) DrawPanes(new Rectangle(x + 6, y + 4, w - 8, h - 8), night);
        else if (night)
        {
            Fill(x + 6, y + 4, w - 8, h - 8, new Color(34, 44, 88));
            Fill(x + 6, y + h - 14, w - 8, 10, new Color(58, 66, 116));
            foreach (var (starX, starY) in new[] { (12, 9), (23, 15), (40, 8), (49, 18), (17, 26), (44, 28) }) Fill(x + starX, y + starY, 2, 2, new Color(248, 240, 204));
        }
        else
        {
            Fill(x + 6, y + 4, w - 8, h - 8, new Color(252, 224, 152));
            Fill(x + 6, y + 4, w - 8, 12, new Color(184, 218, 242) * 0.72f);
        }
        _batch.Surface = wall;
        // Wood mullions
        Fill(x + 2 + w / 2 - 2, y + 4, 4, h - 8, new Color(103, 56, 30));
        Fill(x + 6, y + h / 2 - 2, w - 8, 4, new Color(103, 56, 30));
        Stroke(x + 2, y, w, h, new Color(42, 24, 16));
    }

    /// <summary>The brass-edged board over the Chief's desk, with a star at each end.</summary>
    private void DrawPoliceSign(int x, int y)
    {
        const string words = "WILLOW CREEK POLICE";
        var w = words.Length * 7 + 44;
        Fill(x, y, w, 20, new Color(42, 24, 16));
        Fill(x + 1, y + 1, w - 2, 18, new Color(214, 168, 72));
        Fill(x + 3, y + 3, w - 6, 14, new Color(38, 58, 104));
        DrawPixelText(words, x + 22, y + 5, new Color(255, 244, 196));
        if (_art.Act1Ui == null) return;
        _batch.Draw(_art.Act1Ui, new Rectangle(x + 5, y + 3, 14, 14), Act1Atlas.UiMayorsStarBadge, Color.White);
        _batch.Draw(_art.Act1Ui, new Rectangle(x + w - 19, y + 3, 14, 14), Act1Atlas.UiMayorsStarBadge, Color.White);
    }

    private void DrawPortals(GameState state, ZoneDefinition zone, int ox, int oy, float time)
    {
        foreach (var portal in zone.Portals)
        {
            var x = ox + portal.TileX * T;
            var y = oy + portal.TileY * T;
            var locked = CombatSystem.ExitsClosed(state, zone.Id) ||
                         portal.RequiredFlag != null && !state.WorldFlags.Contains(portal.RequiredFlag);
            var tagColor = locked ? new Color(255, 130, 118) : new Color(255, 244, 196);
            var bounce = (int)MathF.Round(MathF.Sin(time * 3.5f) * 1.5f);
            var label = locked ? "LOCK" : "GO";
            var labelW = label.Length * 7;
            var plateW = Math.Max(portal.TileW * T - 8, labelW + 4);
            var plateX = x + (portal.TileW * T - plateW) / 2;
            Fill(plateX, y + 6 + bounce, plateW, 12, new Color(42, 24, 16) * 0.78f);
            DrawPixelText(label, plateX + Math.Min(4, (plateW - labelW) / 2), y + 8 + bounce, tagColor);
        }
    }

    /// <summary>A carried item stays faint where it came from, and tall props thin out over anyone behind them.</summary>
    private static float AlphaFor(ZoneProp prop, string? heldId, List<(float X, float Y)> people)
    {
        if (heldId != null && DormCustomization.PlacementIdOf(prop) == heldId) return 0.3f;
        return people.Any(p => PropLayout.Hides(prop, p.X, p.Y)) ? 0.45f : 1f;
    }

    private static List<(float X, float Y)> PeopleIn(GameState state, ZoneId zone)
    {
        var people = state.Players.Where(p => p.IsConnected && p.Zone == zone).Select(p => (p.WorldX, p.WorldY)).ToList();
        if (state.Scene is { } scene) people.AddRange(scene.Actors.Where(a => a.Look.Sheet is not (CastSheet.SetPiece or CastSheet.Unseen)).Select(a => (a.X, a.Y)));
        people.AddRange(state.Npcs.Where(n => n.Zone == zone && state.Scene?.Hides(n.Id) != true).Select(n => (n.WorldX, n.WorldY)));
        people.AddRange(state.Passersby.Where(p => p.Zone == zone).Select(p => (p.WorldX, p.WorldY)));
        if (state.Sidekick is { Recruited: true, Following: true } sidekick && sidekick.Zone == zone) people.Add((sidekick.WorldX, sidekick.WorldY));
        if (state.Combat is { Active: true } combat && combat.Zone == zone) people.AddRange(combat.Enemies.Select(e => (e.WorldX, e.WorldY)));
        return people;
    }

    /// <summary>Draws one sprite of a prop exactly where its shared definition puts it.</summary>
    public void DrawPropPart(GameState state, ZoneProp prop, PropPart part, int ox, int oy, float time, float alpha)
    {
        var rect = prop.PartRect(part);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);
        var sprite = prop.Kind == PropKind.ClueCorkboard && prop.Facing == Direction.S && state.Dorm.CorkboardDisguised
            ? PropSprites.Facings["corkboard_disguised_s"]
            : prop.Kind == PropKind.GuitarStand && IsGuitarOut(state) ? MusicArt.Cells["guitar_stand_empty"]
            : GardenRenderer.SpriteFor(state, prop, part.Sprite);

        PlaceProp(prop, dest, ox, oy);
        if (_batch.Recording) LightProp(prop, dest, oy, time, alpha);
        else if (prop.Kind == PropKind.DormLamp)
        {
            var glow = 0.10f + 0.02f * MathF.Sin(time * 3f);
            Glow(dest.Center.X, dest.Y + 12, 84, 72, new Color(255, 206, 112, 0) * (glow * 2f * alpha));
        }

        if (SheetFor(sprite.Sheet) is { } sheet)
        {
            var effects = sprite.Mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            _batch.Draw(sheet, dest, new Rectangle(sprite.X, sprite.Y, sprite.W, sprite.H), Color.White * alpha, 0f, Vector2.Zero, effects, 0f);
        }

        if (prop.Kind == PropKind.HonorPlaque) DrawNamesInBrass(state, dest);
        if (prop.Kind == PropKind.PavilionCoop) _garden.DrawWeathervane(dest, time, alpha);

        _batch.Surface = Surface.OnTop;
        if (prop.Kind == PropKind.MicStand && Recitals.IsCalling(state)) DrawQuestMark(dest.Center.X, dest.Y - 8, time);
        if (_art.Act1Vfx == null) return;
        var sparkle = ((int)(time * 4f) & 1) == 0 ? 4 : 5;
        if (prop.Kind == PropKind.TrophyCase && !CaseBoard.HasClue(state.CaseBoard, "chalk_dust_case"))
            _batch.Draw(_art.Act1Vfx, new Rectangle(dest.Center.X - 10, dest.Y - 6, 20, 20), Act1Atlas.VfxRect(sparkle, 2), Color.White);
        else if (prop.Kind == PropKind.ConfettiCannon)
            _batch.Draw(_art.Act1Vfx, new Rectangle(dest.Center.X - 10, dest.Y - 14, 20, 20), Act1Atlas.VfxRect(sparkle, 2), Color.White);
        else if (prop.Kind == PropKind.BadgeLockbox)
            _batch.Draw(_art.Act1Vfx, new Rectangle(dest.Center.X - 10, dest.Y - 16, 20, 20), Act1Atlas.VfxRect((int)(time * 5f) % 4, 3), Color.White);
    }

    private void DrawNamesInBrass(GameState state, Rectangle plaque)
    {
        foreach (var strip in HallwayFittings.StripsOf(state))
        {
            Engrave(strip.Text, (letter, x) => _batch.Draw(_art.Cozy, new Rectangle(plaque.X + strip.X + x, plaque.Y + strip.Y + 3, letter.Width, letter.Height), letter, Brass));
            if (!strip.HasStar) continue;
            var star = CozyArt.Cells["gold_star"];
            _batch.Draw(_art.Cozy, new Rectangle(plaque.X + HallwayFittings.StarX, plaque.Y + strip.Y, star.W, star.H), new Rectangle(star.X, star.Y, star.W, star.H), Color.White);
        }
    }

    internal static readonly Color Brass = new(255, 220, 138);

    /// <summary>Goes through the small capitals of an engraving, each with how far along the strip it is.</summary>
    internal static void Engrave(string text, Action<Rectangle, int> draw)
    {
        var letters = CozyArt.Cells["letters"];
        for (var i = 0; i < text.Length; i++)
            if (CozyArt.Letters.IndexOf(text[i]) is >= 0 and var at) draw(new Rectangle(letters.X + at * 4, letters.Y, 3, letters.H), i * 4);
    }

    private Texture2D? SheetFor(PropSheet sheet) => sheet switch
    {
        PropSheet.Furniture => _art.Furniture,
        PropSheet.Act1Props => _art.Act1Props,
        PropSheet.Act1Facings => _art.Act1Facings,
        PropSheet.Act1Fixtures => _art.Fixtures,
        PropSheet.Garden => _art.Garden,
        PropSheet.Music => _art.Music,
        PropSheet.Cozy => _art.Cozy,
        PropSheet.Keepsakes => _art.Keepsakes,
        _ => throw new ArgumentOutOfRangeException(nameof(sheet), sheet, null)
    };

    private void DrawClassmate(SeatedStudent student, int ox, int oy, float time)
    {
        const int seatedRows = 14;
        var rect = WorldGeometry.ActorRect(student.WorldX, student.WorldY);
        var frame = SeatedColumn(student.Facing) + (int)(time * 1.2f + student.SpriteRow) % 2;
        _batch.Draw(
            _art.Characters,
            new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H),
            new Rectangle(frame * rect.W, (student.SpriteRow + seatedRows) * rect.H, rect.W, rect.H),
            Color.White);
    }

    /// <summary>First column of each facing in a seated row, on both character sheets.</summary>
    private static int SeatedColumn(Direction facing) => facing switch
    {
        Direction.N => 0,
        Direction.S => 10,
        Direction.E => 20,
        Direction.W => 24,
        _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
    };

    /// <param name="key">Who it is, the same from frame to frame, to tell how fast they go.</param>
    private void DrawActor(
        int key,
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
        float time,
        bool seated = false,
        PlayerSheet? sheet = null,
        bool hasHeartEvent = false)
    {
        var rect = WorldGeometry.ActorRect(worldX, worldY);
        var dest = new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H);

        _batch.Follow(key, dest.X, dest.Y);
        Act1Fixtures.DrawActorShadow(_batch, _art, dest);

        var cast = _art.Act1Characters ?? _art.Characters;
        var hasAct1Chars = _art.Act1Characters != null;
        var safeRow = Math.Clamp(row, 0, hasAct1Chars ? 9 : Math.Max(0, cast.Height / WorldGeometry.ActorHeight - 1));
        var (texture, walkRow, combatRow, seatedRow) = sheet ?? new PlayerSheet(cast, safeRow, 20 + safeRow, 10 + safeRow);

        Rectangle src;
        if (hasAct1Chars && combatPoseCol.HasValue)
        {
            src = new Rectangle(
                combatPoseCol.Value * WorldGeometry.ActorWidth,
                combatRow * WorldGeometry.ActorHeight,
                WorldGeometry.ActorWidth,
                WorldGeometry.ActorHeight);
        }
        else if (hasAct1Chars && seated && seatedRow is { } sitting)
        {
            src = new Rectangle(
                (SeatedColumn(facing) + (int)(time * 1.2f + safeRow) % 2) * WorldGeometry.ActorWidth,
                sitting * WorldGeometry.ActorHeight,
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
                walkRow * WorldGeometry.ActorHeight,
                WorldGeometry.ActorWidth,
                WorldGeometry.ActorHeight);
        }

        _batch.Draw(texture, dest, src, Color.White);

        _batch.Surface = Surface.OnTop;
        if (hasQuest) DrawQuestMark(dest.Center.X, dest.Y - 8, time);
        else if (hasHeartEvent) DrawHeartMark(dest.Center.X, dest.Y - 8, time);

        // Drawn after everyone and everything, so furniture never cuts a name in half.
        if (name.Length > 0) _nameplates.Add((name, dest.Center.X, dest.Bottom + 1, isPlayer ? new Color(255, 244, 196) : new Color(246, 232, 210)));
    }

    /// <summary>Somebody would like a word, and it has nothing to do with the case.</summary>
    private void DrawHeartMark(int centerX, int centerY, float time)
    {
        if (_art.Act1Vfx == null) return;
        const int size = 20;
        var y = centerY + (int)MathF.Round(MathF.Sin(time * 3f) * 2f);
        _batch.Draw(_art.Act1Vfx, new Rectangle(centerX - size / 2, y - size / 2, size, size), Act1Atlas.VfxRect(6 + ((int)(time * 2f) & 1), 2), Color.White);
    }

    /// <summary>The bobbing exclamation mark over whoever or whatever comes next.</summary>
    private void DrawQuestMark(int centerX, int centerY, float time)
    {
        var y = centerY + (int)MathF.Round(MathF.Sin(time * 5f) * 2f);
        if (_art.Act1Vfx != null)
        {
            var frame = ((int)(time * 3f) & 1) == 0 ? 1 : 0;
            _batch.Draw(_art.Act1Vfx, new Rectangle(centerX - 10, y - 10, 20, 20), Act1Atlas.VfxRect(frame, 2), Color.White);
            return;
        }
        Fill(centerX - 7, y - 6, 14, 14, new Color(42, 24, 16));
        Fill(centerX - 6, y - 5, 12, 12, new Color(246, 212, 118));
        DrawPixelText("!", centerX - 3, y - 4, new Color(180, 48, 38));
    }

    /// <summary>
    /// A player at a desk, from behind. Painted players have no seated frames, so this is their back view, lowered to
    /// chair height and cut off where the chair hides the rest.
    /// </summary>
    private void DrawSeatedPlayer(PlayerState player, int ox, int oy, float time)
    {
        const int drop = WorldGeometry.StandingBodyHeight - WorldGeometry.SeatedBodyHeight;
        const int shown = WorldGeometry.ActorHeight - WorldGeometry.SeatedBodyBottom - drop;
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        var sheet = _players.Sheet(player.PlayerId);
        var frame = sheet.WalkFrame(Direction.N, (int)(time * 1.2f + player.PlayerId) % 2);
        _batch.Draw(sheet.Texture, new Rectangle(ox + rect.X, oy + rect.Y + drop, rect.W, shown), new Rectangle(frame.X, frame.Y, frame.Width, shown), Color.White);
        _nameplates.Add((player.Name, ox + rect.CenterX, oy + rect.Bottom + 1, new Color(255, 244, 196)));
    }

    /// <summary>
    /// A player on a bench or a cushion, from the front. Painted players have no seated frames, so theirs is the standing
    /// one with the thighs, which point at the camera now, taken out of the middle.
    /// </summary>
    private void DrawPlayerSittingWithUs(GameState state, PlayerState player, int ox, int oy, float time)
    {
        var sheet = _players.Sheet(player.PlayerId);
        if (sheet.SeatedRow != null)
        {
            DrawActor(Players + player.PlayerId, player.SpriteRow, Direction.S, 0f, player.WorldX, player.WorldY, ox, oy, SceneCast.NameOf(state, player), hasQuest: false, isPlayer: true, combatPoseCol: null, time, seated: true, sheet);
            return;
        }
        const int drop = WorldGeometry.StandingBodyHeight - WorldGeometry.SeatedBodyHeight;
        const int waist = 44;
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        var frame = sheet.WalkFrame(Direction.S, (int)(time * 1.2f + player.PlayerId) % 2);
        const int shins = waist + drop;
        Act1Fixtures.DrawActorShadow(_batch, _art, new Rectangle(ox + rect.X, oy + rect.Y, rect.W, rect.H));
        _batch.Draw(sheet.Texture, new Rectangle(ox + rect.X, oy + rect.Y + shins, rect.W, rect.H - shins), new Rectangle(frame.X, frame.Y + shins, frame.Width, frame.Height - shins), Color.White);
        _batch.Draw(sheet.Texture, new Rectangle(ox + rect.X, oy + rect.Y + drop, rect.W, waist), new Rectangle(frame.X, frame.Y, frame.Width, waist), Color.White);
        _nameplates.Add((SceneCast.NameOf(state, player), ox + rect.CenterX, oy + rect.Bottom + 1, new Color(255, 244, 196)));
    }

    /// <summary>A player flat on their back, which is their front view turned on its side.</summary>
    private void DrawFallenPlayer(PlayerState player, int ox, int oy)
    {
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        var sheet = _players.Sheet(player.PlayerId);
        var middle = new Vector2(ox + rect.CenterX, oy + rect.Bottom - WorldGeometry.ActorWidth / 2f);
        var pivot = new Vector2(WorldGeometry.ActorWidth / 2f, WorldGeometry.ActorHeight / 2f);
        _batch.Draw(sheet.Texture, middle, sheet.WalkFrame(Direction.S, 0), Color.White, -MathF.PI / 2f, pivot, 1f, SpriteEffects.None, 0f);
        _nameplates.Add((player.Name, ox + rect.CenterX, oy + rect.Bottom + 1, new Color(255, 244, 196)));
    }

    /// <summary>The fair posters that are up so far, each with the small red mark in its corner.</summary>
    private void DrawFairPosters(GameState state, int ox, int oy)
    {
        const int w = 20, h = 26;
        foreach (var poster in WillowCreekWorld.FairPosters.Where(p => state.WorldFlags.Contains(p.Flag)))
        {
            var (x, y) = (ox + (int)(poster.WallX * T) - w / 2, oy + (int)(poster.WallY * T) - h / 2);
            Fill(x - 1, y - 1, w + 2, h + 2, new Color(42, 24, 16));
            Fill(x, y, w, h, new Color(250, 238, 206));
            for (var i = 0; i < 4; i++) Fill(x + 9 - i * 2, y + 3 + i * 2, 2 + i * 4, 2, i % 2 == 0 ? new Color(206, 84, 62) : new Color(240, 190, 74));
            Fill(x + 4, y + 11, 12, 5, new Color(206, 84, 62));
            Fill(x + 8, y + 12, 4, 4, new Color(92, 40, 34));
            Fill(x + 3, y + 18, 14, 1, new Color(96, 74, 62));
            Fill(x + 3, y + 21, 10, 1, new Color(96, 74, 62));
            Fill(x + w - 4, y + h - 4, 3, 3, new Color(214, 44, 40));
        }
    }

    /// <summary>The last row of the story sheet, which holds the 64x64 pictures.</summary>
    public const int SetPieceRow = 9;

    /// <summary>Draws one of the 64x64 pictures in the last row of the story sheet, standing on its point like a person.</summary>
    private void DrawSetPiece(SetPiece piece, float worldX, float worldY, int ox, int oy)
    {
        const int size = 64;
        var foot = WorldGeometry.ActorRect(worldX, worldY);
        _batch.Draw(_art.Act1Story, new Rectangle(ox + foot.CenterX - size / 2, oy + foot.Bottom - size, size, size), new Rectangle((int)piece * size, SetPieceRow * WorldGeometry.ActorHeight, size, size), Color.White);
    }

    /// <summary>
    /// The lanterns hang above everyone, and their light goes on after the evening has been painted over the ground, so
    /// they push it back: a halo around each one and a pool on the ground below. A lantern in front of someone's face or
    /// name thins out until they have gone by.
    /// </summary>
    private void DrawLanterns(GameState state, ZoneId zone, int ox, int oy, float time, List<(float X, float Y)> people)
    {
        const int cell = 64;
        var strength = state.Clock.Hour >= NightHour ? 1f : state.Clock.Hour >= 17 ? 0.55f : 0.12f;
        if (_batch.Recording) strength *= 0.45f;
        // The strings on the roof hang close together, and all that light at once would bleach whoever is under it.
        if (zone == ZoneId.Rooftop) strength *= 0.5f;
        if (state.Combat is { Active: true } fight && fight.Zone == zone) people = [.. people, .. fight.Enemies.Where(e => e.Hp > 0f).Select(e => (e.WorldX, e.WorldY))];
        var number = 0;
        foreach (var line in LanternStrings.For(zone, state))
        {
            const int links = 28;
            _batch.Surface = Surface.InAir;
            for (var i = 0; i < links; i++)
            {
                var (from, to) = (line.At(i / (float)links), line.At((i + 1f) / links));
                DrawCord(ox + (int)(from.X * T), oy + (int)(from.Y * T), ox + (int)(to.X * T), oy + (int)(to.Y * T));
            }
            foreach (var at in line.Hanging())
            {
                number++;
                var sway = MathF.Sin(time * 1.1f + number * 1.7f) * 1.5f;
                var (x, y) = (ox + (int)MathF.Round(at.X * T + sway), oy + (int)MathF.Round(at.Y * T));
                var rose = number % 3 == 0;
                if (line.Lit)
                {
                    var flicker = 0.92f + 0.08f * MathF.Sin(time * 3.1f + number * 2.3f);
                    var light = rose ? new Color(255, 104, 62, 0) : new Color(255, 146, 52, 0);
                    Glow(x, y + 12, 104, 104, light * (0.36f * strength * flicker));
                    Glow(x, y + 62, 150, 62, light * (0.20f * strength * flicker));
                    _batch.AddLight(x, y + 62, 50f, 118f, (rose ? new Vector3(1.0f, 0.36f, 0.20f) : new Vector3(1.0f, 0.55f, 0.20f)) * (_sceneLight.Lamps * 1.5f * flicker));
                }
                _batch.Surface = Surface.Standing(y + 62, glow: line.Lit ? 0.35f + 0.35f * _sceneLight.Lamps : 0f) with { Casts = false };
                var piece = !line.Lit ? SetPiece.LanternDark : rose ? SetPiece.LanternRose : SetPiece.LanternAmber;
                _batch.Draw(_art.Act1Story, new Rectangle(x - cell / 2, y - 40, cell, cell), new Rectangle((int)piece * cell, SetPieceRow * WorldGeometry.ActorHeight, cell, cell), Color.White * LanternAlpha(at, people));
            }
        }
    }

    private static float LanternAlpha(ScenePoint at, List<(float X, float Y)> people)
    {
        const float faint = 0.22f, edge = 0.35f;
        var clear = 1f;
        foreach (var (x, y) in people)
        {
            // How far the lantern is outside the box from the top of the head to the bottom of the name, in tiles.
            var sideways = MathF.Max(0f, MathF.Abs(at.X - x) - 0.7f);
            var upright = MathF.Max(0f, MathF.Max(y - 1.7f - at.Y, at.Y - (y + 1f)));
            clear = MathF.Min(clear, MathF.Max(sideways, upright) / edge);
        }
        return faint + (1f - faint) * clear;
    }

    private void DrawCord(int x0, int y0, int x1, int y1)
    {
        var steps = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)));
        for (var i = 0; i < steps; i++) Fill(x0 + (x1 - x0) * i / steps, y0 + (y1 - y0) * i / steps, 1, 1, new Color(46, 28, 24));
    }

    /// <summary>The fairy lights in the dorm are always on, and after dark they are what lights the wall.</summary>
    private void DrawFairyLight(GameState state, ZoneDefinition zone, int ox, int oy, float time)
    {
        if (zone.Id != ZoneId.DormRoom) return;
        var strength = state.Clock.Hour >= NightHour ? 1f : state.Clock.Hour >= 17 ? 0.6f : 0.25f;
        foreach (var prop in PropLayout.For(zone, state).Where(p => p.Kind == PropKind.FairyLights))
        {
            var art = prop.PartRect(prop.View.Parts[0]);
            var along = prop.Facing == Direction.S;
            const int bulbs = 4;
            for (var i = 0; i < bulbs; i++)
            {
                var twinkle = 0.85f + 0.15f * MathF.Sin(time * 2.3f + i * 1.9f);
                var (x, y) = along ? (art.X + (2 * i + 1) * art.W / (2 * bulbs), art.Y + 12) : (art.CenterX, art.Y + (2 * i + 1) * art.H / (2 * bulbs));
                Glow(ox + x, oy + y, 44, 44, new Color(255, 170, 74, 0) * (0.42f * strength * twinkle));
                _batch.AddLight(ox + x, oy + 2 * T + 6, 2 * T - y, 74f, new Vector3(1.0f, 0.62f, 0.28f) * (0.75f * strength * twinkle));
            }
            Glow(ox + art.CenterX, oy + art.Y + art.H / 2 + 14, along ? 150 : 96, along ? 96 : 150, new Color(255, 150, 60, 0) * (0.26f * strength));
        }
    }

    /// <summary>A soft halo. Where lamps really light things up it is only the glare around the bulb.</summary>
    private void Glow(int cx, int cy, int w, int h, Color light)
    {
        var surface = _batch.Surface;
        _batch.Surface = Surface.InAir;
        _batch.Draw(_glow ??= PaintGlow(_batch.GraphicsDevice), new Rectangle(cx - w / 2, cy - h / 2, w, h), _batch.Recording ? light * 0.6f : light);
        _batch.Surface = surface;
    }

    /// <summary>A round light in steps, with the edges between them dithered like the rest of the art.</summary>
    private static Texture2D PaintGlow(GraphicsDevice device)
    {
        const int size = 52, steps = 7;
        int[] dither = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var away = CombatSystem.Hypot(x + 0.5f - size / 2f, y + 0.5f - size / 2f) / (size / 2f);
                var level = MathF.Pow(Math.Clamp(1f - away, 0f, 1f), 1.5f) * steps;
                pixels[y * size + x] = Color.White * (MathF.Floor(level + dither[y % 4 * 4 + x % 4] / 16f) / steps);
            }
        var texture = new Texture2D(device, size, size);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>One drop of something wet, up and over.</summary>
    private void DrawSplash(SceneEffect effect, float life, int ox, int oy)
    {
        var x = ox + (int)MathF.Round(effect.X * T + (effect.X % 1f - 0.5f) * 60f * life);
        var y = oy + (int)MathF.Round(effect.Y * T - MathF.Sin(life * MathF.PI) * 44f);
        var fade = Math.Min(1f, (1f - life) * 3f);
        Fill(x - 4, y - 6, 8, 11, new Color(70, 142, 190) * fade);
        Fill(x - 3, y - 5, 6, 8, new Color(126, 200, 232) * fade);
        Fill(x - 2, y - 4, 2, 3, new Color(236, 250, 255) * fade);
    }

    /// <summary>Danny follows the player around, so he only has the mark where his next scene can start.</summary>
    private static bool IsDannyWaiting(GameState state, ZoneId here)
    {
        if (StoryPlan.TrainingWith(state, NpcId.Danny) != null) return true;
        if (StoryPlan.LeadWith(state, NpcId.Danny) != null) return here == ZoneId.Rooftop;
        var next = StoryPlan.Next(state);
        return next.Who == NpcId.Danny && next.Zone == here;
    }

    private void DrawSceneEffects(SceneState scene, int ox, int oy)
    {
        if (_art.Act1Vfx == null) return;
        foreach (var effect in scene.Effects)
        {
            var life = Math.Clamp(effect.Age / effect.Duration, 0f, 1f);
            if (effect.Kind == SceneEffectKind.Note)
            {
                DrawNote(effect.X, effect.Y, effect.Age, life, ox, oy);
                continue;
            }
            if (effect.Kind == SceneEffectKind.Leaf)
            {
                DrawLeaf(effect, life, ox, oy);
                continue;
            }
            if (effect.Kind == SceneEffectKind.Splash)
            {
                DrawSplash(effect, life, ox, oy);
                continue;
            }
            if (effect.Kind == SceneEffectKind.Sponge)
            {
                DrawSponge(effect, life, ox, oy);
                continue;
            }
            if (effect.Kind == SceneEffectKind.ChalkRing)
            {
                _batch.Surface = Surface.Floor();
                DrawChalkRing(effect, ox, oy);
                _batch.Surface = Surface.InAir;
                continue;
            }
            var flicker = (int)(effect.Age * 5f) & 1;
            var (cell, size, color, rise) = effect.Kind switch
            {
                SceneEffectKind.RedChalk => (Act1Atlas.VfxRect(life < 0.15f ? 0 : life < 0.6f ? 2 : 3, 1), 30 + (int)(life * 22f), new Color(228, 62, 58) * (1f - life), 6f),
                SceneEffectKind.Confetti => (Act1Atlas.VfxRect(4 + (int)(effect.Age * 8f) % 4, 3), 40, Color.White * Math.Min(1f, (1f - life) * 3f), -14f),
                SceneEffectKind.Alert => (Act1Atlas.VfxRect(flicker, 2), 24, Color.White, 4f),
                SceneEffectKind.Heart => (Act1Atlas.VfxRect(6 + flicker, 2), 22, Color.White * Math.Min(1f, (1f - life) * 3f), 14f),
                SceneEffectKind.Stars => (Act1Atlas.VfxRect(4 + flicker, 2), 24, Color.White * Math.Min(1f, (1f - life) * 3f), 14f),
                _ => throw new ArgumentOutOfRangeException(nameof(scene), effect.Kind, null)
            };
            var x = ox + (int)MathF.Round(effect.X * T) - size / 2;
            var y = oy + (int)MathF.Round(effect.Y * T - life * rise) - size / 2;
            _batch.Draw(_art.Act1Vfx, new Rectangle(x, y, size, size), cell, color);
        }
    }

    /// <summary>A wet ring that closes on the spot where the sponge will land, and the sponge coming down on it.</summary>
    private void DrawSponge(SceneEffect effect, float life, int ox, int oy)
    {
        const int dots = 28;
        const float squash = 0.62f;
        var (x, y) = (ox + effect.X * T, oy + effect.Y * T);
        foreach (var (radius, color) in new[] { (SceneDirector.SplashRadius, new Color(30, 74, 120)), (SceneDirector.SplashRadius * (2.2f - 1.2f * life), new Color(126, 200, 227)) })
        {
            for (var i = 0; i < dots; i++)
            {
                var angle = MathF.Tau * i / dots;
                Fill((int)(x + MathF.Cos(angle) * radius * T) - 1, (int)(y + MathF.Sin(angle) * radius * T * squash) - 1, 3, 3, color);
            }
        }
        var top = (int)(y - (1f - life) * T * 4.5f) - 12;
        Fill((int)x - 8, top - 1, 16, 13, new Color(42, 24, 16));
        Fill((int)x - 7, top, 14, 11, new Color(246, 206, 92));
        Fill((int)x - 4, top + 2, 3, 3, new Color(206, 158, 52));
        Fill((int)x + 2, top + 6, 3, 3, new Color(206, 158, 52));
        Fill((int)x - 1, top - 6, 2, 4, new Color(126, 200, 227));
    }

    /// <summary>A willow leaf on its way down, in no hurry.</summary>
    private void DrawLeaf(SceneEffect effect, float life, int ox, int oy)
    {
        var sway = MathF.Sin(effect.Age * 2.6f + effect.X * 2f);
        var (x, y) = (ox + (int)MathF.Round(effect.X * T + sway * 9f), oy + (int)MathF.Round(effect.Y * T + life * 46f));
        var fade = Math.Min(1f, (1f - life) * 4f);
        var lean = sway > 0f ? 1 : -1;
        Fill(x - 3, y - 1, 7, 3, new Color(52, 78, 40) * fade);
        Fill(x - 2, y - 1 + lean, 5, 2, new Color(150, 184, 84) * fade);
        Fill(x + 2 * lean, y, 2, 1, new Color(206, 220, 128) * fade);
    }

    /// <summary>One radish, bitten on the left, with a careful chalk line all the way round it.</summary>
    private void DrawChalkRing(SceneEffect effect, int ox, int oy)
    {
        const int dots = 22;
        var (x, y) = (ox + (int)(effect.X * T), oy + (int)(effect.Y * T));
        for (var i = 0; i < dots; i++)
        {
            if (i % 5 == 4) continue;
            var angle = MathF.Tau * i / dots;
            Fill(x + (int)(MathF.Cos(angle) * 17f) - 1, y + (int)(MathF.Sin(angle) * 11f) - 1, 3, 2, new Color(250, 248, 240));
        }
        Color outline = new(74, 26, 40), skin = new(222, 74, 104), light = new(246, 140, 158), leaf = new(104, 164, 74);
        Fill(x - 5, y - 4, 11, 9, outline);
        Fill(x - 4, y - 3, 9, 7, skin);
        Fill(x + 1, y - 2, 3, 2, light);
        Fill(x - 6, y - 2, 4, 4, new Color(255, 246, 240));
        Fill(x - 1, y + 5, 2, 3, new Color(250, 226, 226));
        Fill(x + 5, y - 7, 5, 3, leaf);
        Fill(x + 4, y - 5, 4, 3, new Color(74, 126, 56));
        Fill(x + 7, y - 3, 5, 2, leaf);
    }

    private void DrawNote(float worldX, float worldY, float age, float life, int ox, int oy)
    {
        var x = ox + (int)MathF.Round(worldX * T + MathF.Sin(age * 6f + worldX) * 3f);
        var y = oy + (int)MathF.Round(worldY * T - life * 22f);
        var fade = Math.Min(1f, (1f - life) * 3f);
        foreach (var (grow, color) in new[] { (1, new Color(42, 24, 16)), (0, new Color(255, 226, 120)) })
        {
            Fill(x - 4 - grow, y + 4 - grow, 5 + grow * 2, 4 + grow * 2, color * fade);
            Fill(x - grow, y - 6 - grow, 2 + grow * 2, 12 + grow * 2, color * fade);
            Fill(x - grow, y - 6 - grow, 6 + grow * 2, 3 + grow * 2, color * fade);
        }
    }

    /// <summary>Whoever stands further back keeps their name where it is, and a name that would run into it goes one line lower.</summary>
    private void DrawNameplates()
    {
        const int line = 12, gap = 8;
        var placed = new List<(int X, int Y, int W)>();
        foreach (var (text, centerX, wanted, color) in _nameplates)
        {
            var (y, width) = (wanted, text.Length * 7 + gap);
            for (var tries = 0; tries < 3; tries++)
            {
                var at = y;
                var taken = placed.Where(p => Math.Abs(p.Y - at) < line && Math.Abs(p.X - centerX) * 2 < p.W + width).ToList();
                if (taken.Count == 0) break;
                y = taken.Max(p => p.Y) + line;
            }
            placed.Add((centerX, y, width));
            DrawNameplate(text, centerX, y, color);
        }
    }

    private void DrawNameplate(string label, int centerX, int y, Color color)
    {
        var width = label.Length * 7;
        var x = centerX - width / 2;
        Fill(x - 3, y - 1, width + 6, 11, new Color(42, 24, 16) * 0.68f);
        DrawPixelText(label, x, y, color);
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
            // Solid while it is being read, and only fading as it goes.
            var fade = Math.Clamp((1f - fx.Age / Math.Max(0.2f, fx.Duration)) * 2.5f, 0f, 1f);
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

    private void DrawTimeOfDayTint(GameState state, ZoneDefinition zone, int ox, int oy)
    {
        if (state.Clock.Hour >= NightHour)
        {
            Fill(ox, oy, zone.Width * T, zone.Height * T, new Color(24, 34, 72) * (zone.IsIndoor ? 0.3f : 0.36f));
        }
        else if (state.Clock.Hour >= 17)
        {
            // Nothing is in the way of the sunset up on the roof.
            var glow = zone.Id == ZoneId.Rooftop ? 0.3f : zone.IsIndoor ? 0.06f : 0.13f;
            Fill(ox, oy, zone.Width * T, zone.Height * T, new Color(224, 128, 56) * glow);
        }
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
