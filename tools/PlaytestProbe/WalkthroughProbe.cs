using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>
/// Walks a player through every Act 1 map with ordinary key presses and films it: around, behind and into the
/// furniture, through each door, and up to walls with something to use on the far side. A strip under the picture says
/// what is being checked and which key is held, so a body that has stopped can be told from one that isn't trying.
/// The route is written as places and presses, so the same film can be made before and after a change.
/// </summary>
internal sealed class WalkthroughProbe : Game
{
    private const int FramesPerSecond = 30;
    private const int TicksPerFrame = 2;
    private const float TickSeconds = 1f / (FramesPerSecond * TicksPerFrame);
    private const int StripHeight = 40;
    private const int FilmHeight = HudLayout.DesignHeight + StripHeight;

    private readonly string _file;
    private readonly bool _cozyOnly;
    private readonly GameSettings _settings = new();
    private readonly byte[] _pixels = new byte[HudLayout.DesignWidth * FilmHeight * 4];
    private SpriteBatch _batch = null!;
    private ContentBank _art = null!;
    private PlayerSprites _players = null!;
    private UiSkin _skin = null!;
    private ZoneRenderer _zones = null!;
    private CombatRenderer _combat = null!;
    private MinigameOverlay _overlay = null!;
    private RpgHud _hud = null!;
    private RenderTarget2D _world = null!;
    private RenderTarget2D _film = null!;

    private Process _encoder = null!;
    private GameState _state = null!;
    private string _caption = "";
    private float _camX, _camY;
    /// <summary>The clock stands still, so each map keeps its time of day, except where time passing is the point.</summary>
    private float _minutesPerSecond;
    private int _transitions;
    private int _frames;
    private int _ticks;

    /// <param name="cozyOnly">Films only the walk from the dorm to the Music Room and the School Garden and back.</param>
    public WalkthroughProbe(string file, bool cozyOnly = false)
    {
        (_file, _cozyOnly) = (file, cozyOnly);
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 320, PreferredBackBufferHeight = 240, GraphicsProfile = GraphicsProfile.HiDef };
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _art = new ContentBank(GraphicsDevice);
        _players = new PlayerSprites(GraphicsDevice, _art);
        _skin = new UiSkin(_batch, _art, _players) { View = ScreenView.Fit(HudLayout.DesignWidth, HudLayout.DesignHeight) };
        var world = new WorldBatch(_batch);
        _zones = new ZoneRenderer(world, _art, _players);
        _combat = new CombatRenderer(world, _art, _skin);
        var garden = new GardenScreen(_skin, _art);
        _overlay = new MinigameOverlay(world, _art, _skin, new CustomizerScreen(GraphicsDevice, _art, _skin, _players), garden);
        _hud = new RpgHud(_skin, _players, garden, new PlannerOverlay(_skin, _art));
        _world = new RenderTarget2D(GraphicsDevice, Constants.LogicalWidth, Constants.LogicalHeight);
        _film = new RenderTarget2D(GraphicsDevice, HudLayout.DesignWidth, FilmHeight);
    }

    protected override void Update(GameTime gameTime)
    {
        foreach (var scene in Enum.GetValues<SceneId>()) _settings.SeenScenes.Add(scene);
        StartEncoder();
        if (_cozyOnly) CozyPlaces();
        else EveryMap();
        _encoder.StandardInput.Close();
        _encoder.WaitForExit();
        Console.WriteLine($"{_file}: {_frames / (float)FramesPerSecond:0.0} seconds");
        Exit();
    }

    private void EveryMap()
    {
        Dorm();
        SchoolMorning();
        ClassIsOver();
        SchoolAfternoon();
        Courtyard();
        Rooftop();
        Shed();
        Fair();
        CivicDay();
        AfterCurfew();
        CozyPlaces();
    }

    private void Dorm()
    {
        Begin(ZoneId.DormRoom, 7.5f, 9.0f, hour: 8);
        Say("Dorm: rug, wall clock, and the room's walls");
        Go(5.4f, 7.4f);
        Go(10.6f, 7.2f);
        Say("Dorm: push into the bed, desk, wardrobe and trunk");
        Go(4.6f, 3.6f);
        Hold(0.7f, left: true);
        Go(6.0f, 3.4f);
        Hold(0.6f, up: true);
        Go(12.0f, 3.4f);
        Hold(0.6f, up: true);
        Go(4.8f, 4.8f);
        Hold(0.6f, left: true);
        Say("Dorm: go round the punching bag, then push into it");
        Go(2.5f, 9.4f);
        Go(1.6f, 8.6f);
        Go(2.5f, 7.0f);
        Hold(0.6f, down: true);
        Say("Dorm: out through the door");
        Leave(ZoneId.ClassroomsHallway);
    }

    private void SchoolMorning()
    {
        At(hour: 9);
        Say("Hallway, 9:00: stand below the classroom wall and read the notice board");
        Go(10.0f, 11.4f);
        Hold(0.5f, up: true);
        Say("Homeroom: the front of the class, and between the desks");
        Go(7.4f, 8.6f);
        Go(5.5f, 7.0f);
        Go(2.2f, 4.2f);
        Go(8.6f, 4.0f);
        Hold(0.5f, up: true);
        Say("Homeroom: is anything on the far side of this wall in reach?");
        Go(10.4f, 8.0f);
        Hold(0.8f, down: true);
        Say("Hallway: mop bucket, trophy case, club board, stairs and lockers");
        Go(15.6f, 4.2f);
        Hold(0.5f, up: true);
        Go(18.0f, 4.0f);
        Hold(0.6f, up: true);
        Go(20.5f, 6.5f);
        Go(23.2f, 7.4f);
        Hold(0.6f, right: true);
        Go(23.4f, 9.6f);
        Hold(0.6f, up: true);
        Say("Hallway: into the Music Room, and straight back out");
        Leave(ZoneId.MusicRoom);
        Leave(ZoneId.ClassroomsHallway);
    }

    private void MusicRoom()
    {
        Say("Music Room: the instrument cases, the ribbon shelf and the board");
        Go(2.4f, 3.5f);
        Hold(0.6f, up: true);
        Go(6.0f, 2.6f);
        Hold(0.4f, up: true);
        Say("Music Room: up onto the stage, and round the microphone");
        Go(9.0f, 3.4f);
        Go(12.2f, 3.6f);
        Hold(0.7f, right: true);
        Go(13.5f, 3.2f);
        Hold(0.6f, down: true);
        Go(16.4f, 3.3f);
        Hold(0.5f, up: true);
        Say("Music Room: down the aisle, along a row, and into a chair from both sides");
        Go(13.0f, 6.0f);
        Go(13.0f, 8.0f);
        Hold(0.5f, right: true);
        Go(10.5f, 8.0f);
        Hold(0.5f, down: true);
        Hold(0.5f, up: true);
        Go(13.0f, 9.7f);
        Go(13.0f, 11.3f);
        Say("Music Room: the practice rug, the stool and the guitar");
        Go(7.4f, 10.2f);
        Hold(0.6f, left: true);
        Go(5.5f, 9.2f);
        Hold(0.5f, left: true);
        Go(3.2f, 9.8f);
        Hold(0.5f, right: true);
        Say("Music Room: back out to the hallway");
        Leave(ZoneId.ClassroomsHallway);
    }

    private void SchoolGarden()
    {
        Say("School Garden: up the path to the tools under the wall");
        Go(12.0f, 7.8f);
        Go(11.0f, 5.4f);
        Go(10.0f, 3.0f);
        Hold(0.5f, up: true);
        Go(11.5f, 2.6f);
        Hold(0.5f, right: true);
        Go(13.4f, 2.0f);
        Hold(0.4f, up: true);
        Say("School Garden: over the ground staked out for a third bed");
        Go(6.6f, 5.0f);
        Go(2.4f, 4.6f);
        Say("School Garden: round the beds, and into them from each side");
        Go(7.0f, 9.6f);
        Hold(0.5f, left: true);
        Hold(0.7f, right: true);
        Go(4.5f, 12.2f);
        Hold(0.5f, up: true);
        Go(9.5f, 12.0f);
        Hold(0.5f, down: true);
        Go(8.4f, 13.5f);
        Hold(0.5f, right: true);
        Go(12.2f, 11.2f);
        Hold(0.6f, right: true);
        Say("School Garden: up against the pen's fence, then in through its gate");
        Go(12.2f, 8.4f);
        Go(18.6f, 8.6f);
        Hold(0.6f, down: true);
        Go(16.0f, 8.6f);
        Go(16.0f, 10.8f);
        Hold(0.5f, left: true);
        Go(18.0f, 11.2f);
        Hold(0.5f, up: true);
        Go(19.5f, 11.0f);
        Hold(0.5f, up: true);
        Go(20.7f, 11.9f);
        Hold(0.5f, up: true);
        Say("School Garden: behind the hutch, then in front of it");
        Go(21.6f, 12.3f);
        Hold(0.5f, down: true);
        Go(21.6f, 13.9f);
        Hold(0.5f, up: true);
        Go(15.0f, 13.6f);
        Hold(0.5f, left: true);
        Say("School Garden: out again, behind the willow, and to the bench");
        Go(16.0f, 10.4f);
        Go(16.0f, 7.8f);
        Go(16.4f, 5.2f);
        Hold(0.5f, up: true);
        Go(19.0f, 3.4f);
        Go(21.0f, 3.2f);
        Hold(0.5f, down: true);
        Go(21.0f, 6.0f);
        Say("School Garden: back through the gate");
        Leave(ZoneId.Courtyard);
    }

    /// <summary>From the dorm to the Music Room and the garden and home again, all in one walk.</summary>
    private void CozyPlaces()
    {
        Begin(ZoneId.DormRoom, 7.5f, 9.0f, hour: 18);
        Say("Dorm 204, 18:00: out to the hallway");
        Leave(ZoneId.ClassroomsHallway);
        Say("Hallway: along to the Music Room, where Nadia is after class");
        Go(8.0f, 11.6f);
        Go(18.0f, 11.4f);
        Leave(ZoneId.MusicRoom);
        MusicRoom();
        Say("Hallway: out through the courtyard doors");
        Leave(ZoneId.Courtyard);
        CaseBoard.GetMilestone(_state.CaseBoard, MilestoneId.CaughtCheating)!.Completed = true;
        _state.Clock.DayOfWeek = DayOfWeekId.Sat;
        At(hour: 10);
        Say("Courtyard, Saturday 10:00: past everybody to the garden gate in the west hedge");
        Go(11.0f, 5.8f);
        Go(5.0f, 7.8f);
        Go(2.6f, 7.4f);
        Hold(0.4f, up: true);
        Leave(ZoneId.SchoolGarden);
        SchoolGarden();
        Say("Courtyard, hallway, and home");
        Leave(ZoneId.ClassroomsHallway);
        Leave(ZoneId.DormRoom);
        Pause(0.8f);
    }

    private void ClassIsOver()
    {
        Begin(ZoneId.ClassroomsHallway, 13.6f, 10.6f, hour: 12);
        At(hour: 12, minute: 57);
        Say("Hallway, 13:00: class is over. Everybody gets up and walks out");
        _minutesPerSecond = Constants.DefaultMinutesPerSecond;
        Pause(6.5f);
        Say("Following them outside: the class, then Uncle Lou");
        Leave(ZoneId.Courtyard);
        Go(9.0f, 7.6f);
        Pause(4f);
        _minutesPerSecond = 0f;
    }

    private void SchoolAfternoon()
    {
        Begin(ZoneId.ClassroomsHallway, 7.0f, 11.6f, hour: 14);
        Say("Homeroom, 14:00: everybody has left. Push into an empty chair from each side");
        Go(5.5f, 6.4f);
        Hold(0.9f, left: true);
        Go(2.4f, 6.6f);
        Hold(0.9f, right: true);
        Go(6.5f, 9.4f);
        Hold(0.8f, up: true);
        Say("Hallway: out through the courtyard doors");
        Go(16.5f, 11.0f);
        Pause(0.5f);
        Leave(ZoneId.Courtyard);
    }

    private void Courtyard()
    {
        Say("Courtyard: the school doors, and the paving in front of them");
        Go(12.0f, 5.4f);
        Go(12.0f, 3.2f, close: false);
        Pause(0.4f);
        Say("Courtyard: vending machine, then behind the willow and round its trunk");
        Go(4.6f, 3.4f);
        Go(3.0f, 3.9f);
        Go(1.6f, 4.9f);
        Go(1.5f, 6.4f);
        Hold(0.6f, right: true);
        Go(3.0f, 6.6f);
        Hold(0.5f, up: true);
        Say("Courtyard: behind and in front of the bleachers");
        Go(7.4f, 10.3f);
        Hold(0.6f, down: true);
        Go(7.4f, 12.4f);
        Hold(0.6f, up: true);
        Say("Courtyard: through the fair arch, and into one of its posts");
        Go(12.0f, 13.8f);
        Go(10.3f, 13.6f);
        Hold(0.6f, up: true);
        Go(12.0f, 10.6f);
        Say("Courtyard: leaves under the far willow, then the locked shed gate");
        Go(17.4f, 6.2f);
        Go(20.2f, 7.8f);
        Hold(0.8f, right: true);
    }

    private void Rooftop()
    {
        Begin(ZoneId.ClassroomsHallway, 21.0f, 5.4f, hour: 15);
        Say("Hallway: up the stairs to the roof");
        Pause(0.4f);
        Leave(ZoneId.Rooftop);
        Say("Rooftop: the way down, the ledge, and behind the water tower");
        Go(3.4f, 11.6f);
        Go(5.6f, 3.4f);
        Go(4.4f, 5.0f);
        Hold(0.6f, up: true);
        Say("Rooftop: across the chalk ring to the bag and the bench");
        Go(11.0f, 7.8f);
        Go(15.4f, 4.4f);
        Hold(0.5f, right: true);
        Go(16.4f, 9.4f);
        Hold(0.6f, right: true);
        Go(14.4f, 2.4f);
        Pause(0.5f);
    }

    private void Shed()
    {
        Begin(ZoneId.Courtyard, 19.4f, 7.8f, hour: 16);
        _state.WorldFlags.Add("shed_gate_unlocked");
        CaseBoard.CompleteMilestone(_state, MilestoneId.GangLeaderLead, 0);
        Say("Courtyard: the gate is open, so go through the hedge");
        Pause(0.5f);
        Leave(ZoneId.GangHangout);
        Say("Shed: behind and in front of the crates and the boiler");
        Go(7.0f, 5.0f);
        Hold(0.5f, down: true);
        Go(7.0f, 7.4f);
        Hold(0.5f, up: true);
        Go(4.4f, 4.4f);
        Hold(0.5f, up: true);
        Go(16.0f, 3.6f);
        Hold(0.5f, up: true);
        Go(14.8f, 9.0f);
    }

    private void Fair()
    {
        Begin(ZoneId.SchoolFairMaze, 12.6f, 15.0f, hour: 15);
        Say("School fair: behind and in front of the mirror walls");
        Go(9.4f, 12.0f);
        Hold(0.6f, left: true);
        Go(6.8f, 9.6f);
        Go(5.4f, 13.4f);
        Go(6.6f, 7.0f);
        Hold(0.5f, up: true);
        Go(9.6f, 6.0f);
        Go(6.6f, 5.0f);
        Hold(0.5f, down: true);
        Say("School fair: stalls, bunting and the back wall");
        Go(4.6f, 2.2f);
        Go(13.6f, 2.4f);
        Go(19.0f, 5.0f);
        Go(21.6f, 5.6f);
    }

    private void CivicDay()
    {
        Begin(ZoneId.CivicDay, 3.4f, 7.6f, hour: 11);
        Say("Civic Day: along the path past the stalls, trees and crates");
        Go(9.4f, 6.8f);
        Go(17.4f, 6.6f);
        Hold(0.5f, up: true);
        Go(24.6f, 8.6f);
        Go(29.6f, 8.6f);
        Hold(0.6f, up: true);
        Go(40.0f, 8.0f);
    }

    private void AfterCurfew()
    {
        Begin(ZoneId.Courtyard, 12.0f, 6.4f, hour: 21);
        Say("Courtyard at night: back in through the school doors");
        Pause(0.6f);
        Leave(ZoneId.ClassroomsHallway);
        At(hour: 22, minute: 30);
        Say("Hallway after curfew: Mr. Pembrook's torch and the walls");
        Go(14.2f, 8.0f);
        Go(10.6f, 6.0f);
        Pause(2.5f);
    }

    /// <summary>A new day at school with the usual people about and no story scene waiting to start.</summary>
    private void Begin(ZoneId zone, float x, float y, int hour)
    {
        _state = RpgSimulation.CreateNewCampaign(p1Name: "Sam");
        foreach (var done in new[] { MilestoneId.TransferArrival, MilestoneId.HandlerBriefing }) CaseBoard.CompleteMilestone(_state, done, 0);
        foreach (var player in _state.Players) _players.Wear(player.PlayerId, player.Appearance);
        var me = _state.LocalPlayer;
        (me.Zone, me.WorldX, me.WorldY) = (zone, x, y);
        At(hour);
        (_camX, _camY) = CameraTarget();
        _transitions = _state.ZoneTransitionCounter;
    }

    private void At(int hour, int minute = 0)
    {
        _state.Clock.MinuteOfDay = hour * 60 + minute;
        RpgSimulation.RefreshNpcSchedules(_state);
        (_state.ToastMessage, _state.ToastTimer) = (null, 0f);
    }

    private void Say(string caption)
    {
        _caption = caption;
        Console.WriteLine($"{_frames / (float)FramesPerSecond,6:0.0}s  {caption}");
    }

    /// <summary>Walks to a place the way a person would, round whatever is in the way.</summary>
    private void Go(float x, float y, bool close = true)
    {
        var player = _state.LocalPlayer;
        var zone = WillowCreekWorld.GetZone(player.Zone);
        for (var i = 0; i < 60 * 9 && player.Zone == zone.Id; i++)
        {
            var bystanders = _state.Npcs.Where(n => n.Zone == zone.Id).Select(n => WorldGeometry.FootBox(n.WorldX, n.WorldY));
            var nav = ZoneCollision.NavGrid(zone, [.. ZoneCollision.GetColliders(zone, _state), .. bystanders]);
            var (toX, toY) = ZoneCollision.NextWaypoint(zone, nav, player.WorldX, player.WorldY, x, y);
            var (dx, dy) = (toX - player.WorldX, toY - player.WorldY);
            if (CombatSystem.Hypot(x - player.WorldX, y - player.WorldY) < (close ? 0.12f : 0.5f)) return;
            Tick(new RpgInputState(Up: dy < -0.05f, Down: dy > 0.05f, Left: dx < -0.05f, Right: dx > 0.05f, HotbarSelect: -1));
        }
        if (player.Zone == zone.Id) Console.WriteLine($"        could not get to ({x:0.0}, {y:0.0}); stopped at ({player.WorldX:0.00}, {player.WorldY:0.00})");
    }

    private void Hold(float seconds, bool up = false, bool down = false, bool left = false, bool right = false)
    {
        var player = _state.LocalPlayer;
        var from = (player.WorldX, player.WorldY);
        for (var i = 0; i < seconds / TickSeconds; i++) Tick(new RpgInputState(Up: up, Down: down, Left: left, Right: right, HotbarSelect: -1));
        Console.WriteLine($"        held {(up ? "up" : down ? "down" : left ? "left" : "right")}: ({from.WorldX:0.00}, {from.WorldY:0.00}) to ({player.WorldX:0.00}, {player.WorldY:0.00}), in reach: {RpgSimulation.FindNearbyInteractable(_state, 0)?.Label ?? "nothing"}");
        Pause(0.35f);
    }

    private void Pause(float seconds)
    {
        for (var i = 0; i < seconds / TickSeconds; i++) Tick(new RpgInputState(HotbarSelect: -1));
    }

    private void Leave(ZoneId to)
    {
        var portal = WillowCreekWorld.GetZone(_state.LocalPlayer.Zone).Portals.First(p => p.TargetZone == to);
        Go(portal.TileX + portal.TileW / 2f, portal.TileY + portal.TileH / 2f - 0.2f);
        if (_state.LocalPlayer.Zone != to) Console.WriteLine($"        never got through to {to}");
        Pause(0.5f);
    }

    private void Tick(RpgInputState input)
    {
        RpgSimulation.Step(_state, new Dictionary<int, RpgInputState> { [0] = input }, TickSeconds, [], _minutesPerSecond);
        _state.ActiveDialogueByPlayer.Clear();
        var (toX, toY) = CameraTarget();
        var follow = _state.ZoneTransitionCounter != _transitions ? 1f : TickSeconds * 10f;
        _transitions = _state.ZoneTransitionCounter;
        (_camX, _camY) = (_camX + (toX - _camX) * follow, _camY + (toY - _camY) * follow);
        if (++_ticks % TicksPerFrame == 0) Film(input);
    }

    private (float X, float Y) CameraTarget()
    {
        var zone = WillowCreekWorld.GetZone(_state.LocalPlayer.Zone);
        return (Along(zone.Width, _state.LocalPlayer.WorldX, Constants.LogicalWidth), Along(zone.Height, _state.LocalPlayer.WorldY, Constants.LogicalHeight));

        static float Along(int tiles, float at, int view)
        {
            var map = tiles * WorldGeometry.Tile;
            return map <= view ? -(view - map) * 0.5f : Math.Clamp(at * WorldGeometry.Tile - view * 0.5f, 0f, map - view);
        }
    }

    private void Film(RpgInputState input)
    {
        var time = _frames / (float)FramesPerSecond;
        var zone = WillowCreekWorld.GetZone(_state.LocalPlayer.Zone);
        var prompt = RpgSimulation.FindNearbyInteractable(_state, 0);

        GraphicsDevice.SetRenderTarget(_world);
        GraphicsDevice.Clear(new Color(44, 28, 18));
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _zones.DrawZone(_state, zone, _camX, _camY, time, prompt, _overlay, _combat);
        _batch.End();

        GraphicsDevice.SetRenderTarget(_film);
        GraphicsDevice.Clear(new Color(24, 16, 12));
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_world, new Rectangle(0, 0, HudLayout.DesignWidth, HudLayout.DesignHeight), Color.White);
        _hud.DrawWorldChrome(_state, _settings, new Conversation(), prompt, 0, 0, false, time, _combat);
        Print(_caption, 16, new Color(255, 244, 196));
        var held = string.Join("+", new[] { (input.Up, "UP"), (input.Down, "DOWN"), (input.Left, "LEFT"), (input.Right, "RIGHT") }.Where(k => k.Item1).Select(k => k.Item2));
        Print(held.Length > 0 ? $"[{held}]" : "", HudLayout.DesignWidth - 200, new Color(246, 212, 118));
        _batch.End();
        GraphicsDevice.SetRenderTarget(null);

        _film.GetData(_pixels);
        _encoder.StandardInput.BaseStream.Write(_pixels);
        _frames++;
    }

    private void Print(string text, int x, Color color)
    {
        foreach (var ch in text)
        {
            var i = (ch is < ' ' or > '~' ? '?' : ch) - ' ';
            _batch.Draw(_art.Font, new Rectangle(x, HudLayout.DesignHeight + 10, 16, 20), new Rectangle(i % 16 * 8, i / 16 * 10, 8, 10), color);
            x += 14;
        }
    }

    private void StartEncoder()
    {
        var start = new ProcessStartInfo("ffmpeg") { RedirectStandardInput = true, UseShellExecute = false };
        foreach (var argument in new[]
                 {
                     "-y", "-loglevel", "error", "-f", "rawvideo", "-pixel_format", "rgba", "-video_size", $"{HudLayout.DesignWidth}x{FilmHeight}",
                     "-framerate", $"{FramesPerSecond}", "-i", "-", "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart", _file
                 }) start.ArgumentList.Add(argument);
        _encoder = Process.Start(start) ?? throw new InvalidOperationException("ffmpeg did not start");
    }
}
