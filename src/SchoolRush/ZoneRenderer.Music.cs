using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>What the Music Room has on its walls, in its lights and in the players' hands.</summary>
public sealed partial class ZoneRenderer
{
    private const int HeadsAbove = 54;
    private const int OnEachRail = 5;
    private static readonly int StageLeft = (int)(MusicRoom.Stage.X * T), StageRight = (int)(MusicRoom.Stage.Right * T), StageFoot = (int)(MusicRoom.Stage.Bottom * T);
    private static readonly Color LampLight = new(255, 196, 104, 0);

    private Texture2D? _houseDark;
    private float _houseDown;
    private float _houseSeenAt;

    private void DrawMusicWall(GameState state, int ox, int oy, bool night)
    {
        var tier = CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom);
        // Cedar goes up first, and everything that hung on the plaster hangs on it again.
        if (tier >= 2) for (var x = 7; x <= 16; x++) DrawMusicArt("cedar_panel", ox + x * T, oy + 6);
        DrawMusicArt("music_board", ox + 7 * T + 6, oy + 8);
        if (tier < 3) DrawFixture(Act1Fixtures.Clock, ox + 10 * T + 30, oy + 8);
        foreach (var wx in new[] { 12, 14 }) DrawWindow(ox + wx * T, oy + 6, night);
        if (tier >= 3)
        {
            DrawMusicArt("curtain", ox + StageLeft, oy);
            DrawMusicArt("curtain", ox + StageRight - MusicArt.Cells["curtain"].W, oy, mirrored: true);
            for (var x = StageLeft; x < StageRight; x += T) DrawMusicArt("pelmet", ox + x, oy);
        }
        if (tier >= 2) DrawMusicArt("music_banner", ox + 14 * T - 12, oy + (tier >= 3 ? 12 : 9));
        DrawRibbons(state, ox, oy);
    }

    /// <summary>
    /// A rosette for every recital, for good. The first five go on the shelf's own hooks, and rails go up beside it for
    /// the rest. When those are full the newest take the place of the oldest.
    /// </summary>
    private void DrawRibbons(GameState state, int ox, int oy)
    {
        var ribbons = state.Music.Ribbons.Where(r => r.Medal != RecitalMedal.None).TakeLast(OnEachRail * 3).ToList();
        for (var rail = 1; rail <= 2; rail++) if (ribbons.Count > OnEachRail * rail) DrawMusicArt("ribbon_rail", ox + 3 * T + 1, oy + 34 - rail * 26 + 22);
        for (var i = 0; i < ribbons.Count; i++)
        {
            var rail = i / OnEachRail;
            var (x, y) = rail == 0 ? (5 * T + 5, 39) : (3 * T + 4, 34 - rail * 26 + 26);
            _ribbonDraws.Add((MusicArt.RibbonCell(ribbons[i].Medal, ribbons[i].Medley), ox + x + i % OnEachRail * 11, oy + y));
        }
    }

    private readonly List<(string Cell, int X, int Y)> _ribbonDraws = [];

    /// <summary>After the shelf they hang from.</summary>
    private void DrawHungRibbons()
    {
        foreach (var (cell, x, y) in _ribbonDraws) DrawMusicArt(cell, x, y);
        _ribbonDraws.Clear();
    }

    private void DrawMusicArt(string cell, int x, int y, bool mirrored = false)
    {
        var art = MusicArt.Cells[cell];
        _batch.Draw(_art.Music, new Vector2(x, y), new Rectangle(art.X, art.Y, art.W, art.H), Color.White, 0f, Vector2.Zero, 1f, mirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
    }

    /// <summary>Whether the guitar is off its stand because somebody has it.</summary>
    private static bool IsGuitarOut(GameState state) => state.Players.Any(p => p.IsConnected && HoldsGuitar(p));

    private static bool HoldsGuitar(PlayerState player) => player is { Zone: ZoneId.MusicRoom, Performance: { InPlace: true, Instrument: InstrumentKind.Guitar or InstrumentKind.Ensemble } };

    /// <summary>The guitar across whoever is playing it. It dips with the beat.</summary>
    private void DrawHeldGuitar(PlayerState player, int ox, int oy)
    {
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        var strum = player.Performance is { Playing: true } playing && playing.Seconds / SongCharts.For(playing.Song).SecondsPerBeat % 1f < 0.3f ? 1 : 0;
        DrawMusicArt("guitar_held", ox + rect.CenterX - 13, oy + rect.Bottom - 34 + strum);
    }

    private static bool PlaysWithBothHands(PlayerState player) => player is { Zone: ZoneId.MusicRoom, Performance: { InPlace: true, Instrument: InstrumentKind.Piano or InstrumentKind.Glockenspiel } };

    /// <summary>The bars of the glockenspiel are in front of the player, and the keys of the piano behind.</summary>
    private static float HandsSortY(PlayerState player) => player.Performance!.Instrument == InstrumentKind.Piano ? 0f : MusicRoom.GlockenspielFront + 0.01f;

    // Where the hands are in a standing frame, from the front and from behind.
    private const int HandsTop = 41, HandsH = 7, HandW = 5, LeftHand = 6, RightHand = 21;

    /// <summary>A standing player without their hands, which are on the instrument.</summary>
    private void DrawPlayerAtInstrument(PlayerState player, int ox, int oy)
    {
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        var (x, y) = (ox + rect.X, oy + rect.Y);
        _batch.Follow(Players + player.PlayerId, x, y);
        Act1Fixtures.DrawActorShadow(_batch, _art, new Rectangle(x, y, rect.W, rect.H));
        Part(0, 0, rect.W, HandsTop);
        Part(LeftHand + HandW, HandsTop, RightHand - LeftHand - HandW, HandsH);
        Part(0, HandsTop + HandsH, rect.W, rect.H - HandsTop - HandsH);

        void Part(int left, int top, int w, int h) => DrawPlayerPart(player, left, top, w, h, x + left, y + top);
    }

    /// <summary>One hand down on each beat, and the other on the next.</summary>
    private void DrawPlayingHands(PlayerState player, int ox, int oy)
    {
        var performance = player.Performance!;
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        var (x, y) = (ox + rect.X, oy + rect.Y);
        var beat = performance.Playing ? performance.Seconds / SongCharts.For(performance.Song).SecondsPerBeat + 100f : 0f;
        for (var side = 0; side < 2; side++)
        {
            var turn = (beat + side) % 2f;
            var down = performance.Playing && turn < 0.4f;
            // Along the keys a little from one bar to the next.
            var along = (int)MathF.Round(MathF.Sin((int)(beat / 2f) * 1.9f + side) * 2f);
            var from = side == 0 ? LeftHand : RightHand;
            if (performance.Instrument == InstrumentKind.Piano)
            {
                DrawPlayerPart(player, from, HandsTop, HandW, HandsH, x + (side == 0 ? 2 : 25) + along, y + (down ? 27 : 25), SpriteEffects.FlipVertically);
                continue;
            }
            var (handX, handY) = (x + (side == 0 ? 7 : 20), y + (down ? 40 : 38));
            var (tipX, tipY) = (x + (side == 0 ? 9 : 22) + along * 2, y + (down ? 54 : 47));
            DrawCord(handX + 2, handY + 5, tipX, tipY);
            Fill(tipX - 2, tipY - 2, 5, 5, new Color(46, 28, 24));
            Fill(tipX - 1, tipY - 1, 3, 3, new Color(206, 84, 62));
            DrawPlayerPart(player, from, HandsTop, HandW, HandsH, handX, handY);
        }
    }

    private void DrawPlayerPart(PlayerState player, int left, int top, int w, int h, int x, int y, SpriteEffects flip = SpriteEffects.None)
    {
        var sheet = _players.Sheet(player.PlayerId);
        var frame = sheet.WalkFrame(player.Facing, 0);
        _batch.Draw(sheet.Texture, new Rectangle(x, y, w, h), new Rectangle(frame.X + left, frame.Y + top, w, h), Color.White, 0f, Vector2.Zero, flip, 0f);
    }

    /// <summary>Lamps, fairy lights and spotlights, the dark over the seats, and the music itself, over everyone.</summary>
    private void DrawMusicAir(GameState state, ZoneDefinition zone, int ox, int oy, float time)
    {
        var tier = CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom);
        var recital = state.Music.Recital;
        var passed = Math.Clamp(time - _houseSeenAt, 0f, 0.1f);
        _houseSeenAt = time;
        _houseDown = Math.Clamp(_houseDown + (Recitals.LightsAreDown(state) ? passed : -passed) / 1.2f, 0f, 1f);
        _batch.HouseDown = _houseDown;
        if (_houseDown > 0f && !_batch.Recording) _batch.Draw(_houseDark ??= PaintHouseDark(_batch.GraphicsDevice), new Vector2(ox, oy), null, Color.White * _houseDown);

        HangOnWall(zone, 12, oy);
        var glow = GlowNow(state);
        if (tier <= 2)
        {
            foreach (var x in new[] { 10.5f, 16.5f })
            {
                Glow(ox + (int)(x * T), oy + 2 * T - 22, 70, 60, LampLight * (0.34f * glow));
                if (!_batch.Recording) Glow(ox + (int)((x + (13.5f - x) * 0.45f) * T), oy + 4 * T, 150, 90, LampLight * (0.20f * glow));
                _batch.AddLight(ox + x * T, oy + 2 * T + 20, 48f, 150f, WarmLamp * (1.3f * glow));
            }
        }
        if (tier >= 2) DrawFairyLights(ox, oy, time, glow, tier >= 3);
        if (tier >= 3) DrawSpotlights(state, ox, oy, glow);
        _batch.Surface = Surface.InAir;

        foreach (var player in state.Players.Where(p => p is { IsConnected: true, Zone: ZoneId.MusicRoom, Performance: { InPlace: true, Playing: true } })) DrawTune(player, ox, oy, time);
        if (recital is { Phase: RecitalPhase.Applause or RecitalPhase.Medal, Medal: RecitalMedal.Gold or RecitalMedal.StandingOvation }) DrawPaperRain(ox, oy, time);
    }

    /// <summary>Two strings along the top of the wall and down over the stage, warm and never quite still.</summary>
    private void DrawFairyLights(int ox, int oy, float time, float glow, bool overStage)
    {
        var number = 0;
        foreach (var (from, to) in overStage ? new[] { (7f, 10f) } : [(7f, 12f), (12f, 17f)])
        {
            const int links = 22;
            (int X, int Y) At(float t) => (ox + (int)((from + (to - from) * t) * T), oy + 3 + (int)(MathF.Sin(t * MathF.PI) * 11f));
            for (var i = 0; i < links; i++)
            {
                var (a, b) = (At(i / (float)links), At((i + 1f) / links));
                DrawCord(a.X, a.Y, b.X, b.Y);
            }
            var bulbs = (int)((to - from) * 2.2f);
            for (var i = 0; i < bulbs; i++)
            {
                var (x, y) = At((i + 0.5f) / bulbs);
                var twinkle = 0.75f + 0.25f * MathF.Sin(time * 2.2f + number++ * 2.1f);
                Fill(x - 2, y, 4, 5, new Color(42, 24, 16));
                var wall = _batch.Surface;
                _batch.Surface.Glow = 0.8f;
                Fill(x - 1, y + 1, 2, 3, Color.Lerp(new Color(255, 214, 120), Color.White, twinkle - 0.5f));
                _batch.Surface = wall;
                if (i % 2 == 0) _batch.AddLight(x, oy + 2 * T + 4, 50f, 70f, WarmLamp * (0.7f * glow * twinkle));
                Glow(x, y + 2, 30, 30, LampLight * (0.55f * glow * twinkle));
            }
        }
    }

    private void DrawSpotlights(GameState state, int ox, int oy, float glow)
    {
        var (target, foot, strength) = AimSpotlights(state, glow);
        foreach (var x in new[] { 11.5f, 15.5f })
        {
            var lampX = ox + (int)(x * T);
            const int lampY = 16;
            // The beam is soft discs along its line, wider the further it has come.
            for (var i = 1; i <= 9; i++)
            {
                var t = i / 9f;
                var wide = (int)(16 + 58 * t);
                Glow(lampX + (int)((ox + target * T - lampX) * t), oy + lampY + 8 + (int)((foot - lampY - 8) * t), wide, wide, LampLight * (0.085f * strength));
            }
            _batch.AddLight(ox + target * T + (x - 13.5f) * 9f, oy + foot + 10f, 46f, 128f, WarmLamp * (1.5f * strength));
            DrawMusicArt("spotlight", lampX - 10, oy + lampY - 4);
            Glow(lampX, oy + lampY + 10, 44, 44, LampLight * (0.7f * glow));
        }
    }

    /// <summary>The pool of light the spotlights leave on the boards. It goes under everyone, so it doesn't bleach their shoes.</summary>
    private void DrawStagePool(GameState state, int ox, int oy)
    {
        if (_batch.Recording || CampusUpgrades.TierOf(state, CampusUpgradeKind.MusicRoom) < 3) return;
        var (target, foot, strength) = AimSpotlights(state, GlowNow(state));
        Glow(ox + (int)(target * T), oy + (int)foot, 120, 46, LampLight * (0.5f * strength));
    }

    /// <summary>On whoever is playing up there, or on the empty microphone.</summary>
    private static (float X, float Foot, float Strength) AimSpotlights(GameState state, float glow)
    {
        var star = state.Players.FirstOrDefault(p => p is { IsConnected: true, Zone: ZoneId.MusicRoom, Performance.InPlace: true } && MusicRoom.Stage.Contains(p.WorldX, p.WorldY));
        return star == null ? (13.5f, 4.4f * T, glow * 0.6f) : (star.WorldX, WorldGeometry.FootY(star.WorldY) * T, glow);
    }

    private float GlowNow(GameState state) => state.Clock.Hour >= Recitals.EveningHour || _houseDown > 0.5f ? 1f : 0.45f;

    /// <summary>How far off the floor someone in the audience bounces while they clap, and more when they are on their feet.</summary>
    private static float Clapping(GameState state, NpcState npc, float time) =>
        state.Music.Recital is { Phase: RecitalPhase.Applause } && Recitals.IsInAudience(state, npc.Id)
            ? MathF.Round(MathF.Abs(MathF.Sin(time * 8f + npc.SpriteRow * 1.3f)) * (npc.Seated ? 1f : 3f)) / T
            : 0f;

    private void DrawTune(PlayerState player, int ox, int oy, float time)
    {
        var rect = WorldGeometry.ActorRect(player.WorldX, player.WorldY);
        // Away from the wall when they play right beside it.
        float[] sides = player.WorldX > MusicRoom.Stage.Right - 1.5f ? [-0.75f, 0.75f, -1.2f] : [0.75f, -0.75f, 1.2f];
        for (var i = 0; i < sides.Length; i++)
        {
            var life = (time * 0.55f + i / 3f + player.PlayerId * 0.2f) % 1f;
            DrawNote(rect.CenterX / (float)T + sides[i] * (1f + life * 0.3f), (rect.Bottom - HeadsAbove + 10) / (float)T, time + i * 1.3f, life, ox, oy);
        }
    }

    private void DrawPaperRain(int ox, int oy, float time)
    {
        Color[] paper = [new(206, 84, 62), new(74, 126, 168), new(250, 238, 206), new(240, 190, 74)];
        for (var i = 0; i < 54; i++)
        {
            var at = Scatter(i * 7, i * 13);
            var fall = (time * (0.16f + at % 7 * 0.012f) + at / 100f + i * 0.037f) % 1f;
            var x = StageLeft + (i * 37 + at) % (StageRight - StageLeft) + MathF.Sin(time * 2f + i) * 6f;
            Fill(ox + (int)x, oy + (int)(fall * (StageFoot + 6)), 3, 2 + (int)(MathF.Abs(MathF.Sin(time * 5f + i)) * 2f), paper[i % paper.Length] * Math.Min(1f, (1f - fall) * 5f));
        }
    }

    /// <summary>The dark over the seats, which stops around the stage. The edge is dithered like the rest of the art.</summary>
    private static Texture2D PaintHouseDark(GraphicsDevice device)
    {
        const float darkest = 0.5f;
        const int steps = 9;
        int[] dither = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
        var zone = WillowCreekWorld.GetZone(ZoneId.MusicRoom);
        var (w, h) = (zone.Width * T, zone.Height * T);
        var pixels = new Color[w * h];
        var (cx, cy) = ((StageLeft + StageRight) / 2f, 3.4f * T);
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var away = CombatSystem.Hypot((x - cx) / (4.6f * T), (y - cy) / (3.4f * T));
                var level = Math.Clamp((away - 0.75f) / 0.75f, 0f, 1f) * steps;
                pixels[y * w + x] = new Color(18, 14, 40) * (darkest * Math.Min(1f, MathF.Floor(level + dither[y % 4 * 4 + x % 4] / 16f) / steps));
            }
        var texture = new Texture2D(device, w, h);
        texture.SetData(pixels);
        return texture;
    }
}
