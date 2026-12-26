using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>A scripted playtest that cannot go on, with a message for whoever started it.</summary>
public sealed class PlaytestException(string message) : Exception(message);

/// <summary>The playtest tools. All of it stays off unless the game was started with <c>--dev</c>, <c>--jump</c> or <c>--input</c>.</summary>
public sealed partial class SchoolRushGame
{
    private const float NoticeSeconds = 5f;
    /// <summary>How fast auto-play reads, so whoever is watching can keep up.</summary>
    private const float AutoPlayWordsPerSecond = 5.5f;

    private readonly PlaytestAssists _assists = new();
    /// <summary>Null in normal play, which is what keeps every tool out of it.</summary>
    private PlaytestMenu? _playtest;
    private PlaytestView _playtestView = null!;
    private AutoPlayer? _autoPlayer;
    private GameState? _autoPlayerState;
    private bool _autoPlayOn;
    private bool _showPhysics;
    private bool _screenshotDue;
    private string? _notice;
    private float _noticeLeft;
    private string? _problem;
    private ScriptPlayer? _script;
    private FrameRecorder? _recorder;
    private HashSet<Keys> _heldToolKeys = [];

    private static readonly Dictionary<Keys, PlaytestCommand> ToolKeys = PlaytestTools.All.Append(PlaytestTools.Menu)
        // F5 is the game's own save key, and saves to the playtest file here.
        .Where(t => t.Key != null && t.Command != PlaytestCommand.Save)
        .Select(t => (Key: t.Key!, t.Command)).Append((PlaytestTools.SecondMenuKey, PlaytestCommand.Menu))
        .ToDictionary(t => Enum.Parse<Keys>(t.Item1), t => t.Item2);

    private bool AutoPlaying => IsSoloGame && (_autoPlayOn || _script is { AutoPlay: true });

    private bool IsSoloGame => _screen == Screen.Play && _state is { Mode: MultiplayerMode.Solo };

    private void PreparePlaytest()
    {
        _problem = _options.Problem;
        if (_options.Dev) _playtest = new PlaytestMenu(JumpTo, RunTool, ToolStatus) { Choices = new StoryChoices(_options.Answer) };
        if (_options.InputPath is { } script) _script = ScriptPlayer.Load(script);
        if (_options.RecordPath is not { } film) return;
        _recorder = new FrameRecorder(film);
        IsMouseVisible = _script == null;
        InactiveSleepTime = TimeSpan.Zero;
        if (_script == null) return;
        // A script needs no real time, so a slow machine only takes longer and still films a smooth game.
        IsFixedTimeStep = false;
        _graphics.SynchronizeWithVerticalRetrace = false;
    }

    private void StartPlaytest()
    {
        _playtestView = new PlaytestView(_batch, _art, _skin);
        if (_options.Jump is { } code && Act1Sequences.Find(code) is { } place) JumpTo(place.Sequence, place.Stop);
        else if (_options.SavePath is { } path)
        {
            if (SaveSystem.Load(path) is { } saved) Enter(saved, isNew: false);
            else _problem = File.Exists(path) ? $"\"{path}\" is not a School Rush save." : $"There is no save at \"{path}\".";
        }
    }

    private void StepScript(float dt)
    {
        _noticeLeft = Math.Max(0f, _noticeLeft - dt);
        _recorder?.Advance(dt);
        if (_script == null) return;
        _script.Step(dt, FindControl, KeysToward, _overlay.Music.Play.Session);
        if (!_script.Done) return;
        _script = null;
        IsMouseVisible = true;
        if (_recorder != null) Exit();
    }

    private UiRect FindControl(string name) =>
        _playtest is not { Open: true } menu ? throw new PlaytestException($"The script clicks \"{name}\", but the playtest menu is not open.")
        : menu.Build(OpenGame).Named(name)?.Area ?? throw new PlaytestException($"The script clicks \"{name}\", but the {menu.Tab} page has no such control.");

    /// <summary>The walking keys that bring the player closer to a place on their map, or null when they are on it.</summary>
    private Keys[]? KeysToward(float x, float y)
    {
        const float close = 0.1f;
        if (_state is not { } state) throw new PlaytestException($"The script walks to ({x}, {y}), but no game is open.");
        var player = state.LocalPlayer;
        if (Math.Abs(x - player.WorldX) <= close && Math.Abs(y - player.WorldY) <= close) return null;
        var zone = WillowCreekWorld.GetZone(player.Zone);
        // Someone standing right on the line would hold a straight walk up for good, so the route goes round people too.
        var feet = WorldGeometry.FootBox(player.WorldX, player.WorldY);
        List<WorldRect> colliders =
        [
            .. ZoneCollision.GetColliders(zone, state),
            .. from npc in state.Npcs
               where npc.Zone == player.Zone && !ActorBodies.IsFollowing(state, npc.Id)
               let body = new WorldRect(npc.WorldX - 0.35f, WorldGeometry.FootY(npc.WorldY) - 0.5f, 0.7f, 1f)
               where !body.Intersects(feet)
               select body
        ];
        var (toX, toY) = ZoneSweeps.CanWalkStraight(zone, player.WorldX, player.WorldY, x, y, colliders)
            ? (x, y)
            : ZoneCollision.NextWaypoint(zone, ZoneCollision.NavGrid(zone, colliders), player.WorldX, player.WorldY, x, y);
        return
        [
            .. from way in new[] { (GameAction.MoveLeft, player.WorldX - toX), (GameAction.MoveRight, toX - player.WorldX), (GameAction.MoveUp, player.WorldY - toY), (GameAction.MoveDown, toY - player.WorldY) }
            where way.Item2 > close * 0.7f && InputMap.TryParse(_settings.KeyName(way.Item1), out _)
            select Enum.Parse<Keys>(_settings.KeyName(way.Item1), ignoreCase: true)
        ];
    }

    private GameState? OpenGame => IsSoloGame ? _state : null;

    /// <summary>Acts on the tools' keys and hides them from the game.</summary>
    private IEnumerable<Keys> ReadPlaytestKeys(KeyboardState keys)
    {
        var pressed = keys.GetPressedKeys();
        if (_playtest == null || _capture != null) return pressed;
        var held = pressed.Where(ToolKeys.ContainsKey).ToHashSet();
        foreach (var key in held.Except(_heldToolKeys)) RunTool(ToolKeys[key]);
        _heldToolKeys = held;
        return pressed.Except(held);
    }

    private void UpdatePlaytestMenu(KeyboardState keys, MouseState mouse)
    {
        if (Pressed(keys, Keys.Escape)) _playtest!.Open = false;
        if (Pressed(keys, Keys.F5)) RunTool(PlaytestCommand.Save);
        if (!Clicked(mouse) || _playtest!.Build(OpenGame).At(mouse.X, mouse.Y) is not { Click: { } click }) return;
        _audio.Play(SfxClip.UiClick);
        click();
    }

    private void JumpTo(Act1Sequence sequence, Act1Stop stop)
    {
        if (_screen == Screen.Lobby || _state is { Mode: not MultiplayerMode.Solo } && _screen == Screen.Play)
        {
            Notify("Jumps are for solo games. Go back to the title first.");
            return;
        }
        Enter(StoryRunner.JumpTo(stop, _playtest!.Choices, _playerName, _playerLook), isNew: false);
        _menu.Close();
        _playtest.Open = false;
        _titleCustomizer = null;
        _zoneFade = 1f;
        Notify($"{sequence.CodeOf(stop)}  {sequence.Title}: {stop.Name}");
    }

    private void RunTool(PlaytestCommand command)
    {
        if (command is not (PlaytestCommand.Physics or PlaytestCommand.Screenshot) && _screen != Screen.Title && !IsSoloGame)
        {
            Notify("In co-op only the physics view and screenshots work.");
            return;
        }
        switch (command)
        {
            case PlaytestCommand.Menu:
                if (_playtest!.Open) _playtest.Open = false;
                else _playtest.OpenAt(OpenGame);
                break;
            case PlaytestCommand.GodMode:
                _assists.GodMode = !_assists.GodMode;
                Notify(_assists.GodMode ? "God mode on" : "God mode off");
                break;
            case PlaytestCommand.Heal:
                if (OpenGame is not { } hurt) break;
                PlaytestAssists.Heal(hurt);
                Notify("Healed");
                break;
            case PlaytestCommand.SkipBeat:
                if (OpenGame is { } state) SkipBeat(state);
                break;
            case PlaytestCommand.Slower or PlaytestCommand.Faster:
                _assists.ChangeSpeed(command == PlaytestCommand.Faster ? 1 : -1);
                Notify($"Speed {SpeedText}");
                break;
            case PlaytestCommand.AutoPlay:
                _autoPlayOn = !_autoPlayOn;
                Notify(_autoPlayOn ? "Auto-play on" : "Auto-play off");
                break;
            case PlaytestCommand.FreezeClock:
                _assists.FreezeClock = !_assists.FreezeClock;
                Notify(_assists.FreezeClock ? "The clock is stopped" : "The clock runs again");
                break;
            case PlaytestCommand.Physics:
                _showPhysics = !_showPhysics;
                break;
            case PlaytestCommand.Screenshot:
                _screenshotDue = true;
                break;
            case PlaytestCommand.Save:
                if (OpenGame is not { } saving) break;
                QuickSave(saving);
                Notify($"Playtest saved to {SaveSystem.PlaytestSavePath}");
                break;
            case PlaytestCommand.Load:
                if (SaveSystem.Load(SaveSystem.PlaytestSavePath) is { } saved)
                {
                    Enter(saved, isNew: false);
                    _playtest!.Open = false;
                    Notify("Playtest save loaded");
                }
                else Notify("There is no playtest save yet. F5 makes one.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, null);
        }
    }

    private string SpeedText => $"x{_assists.Speed.ToString(CultureInfo.InvariantCulture)}";

    private string? ToolStatus(PlaytestCommand command) => command switch
    {
        PlaytestCommand.GodMode when _assists.GodMode => "On",
        PlaytestCommand.FreezeClock when _assists.FreezeClock => "On",
        PlaytestCommand.Physics when _showPhysics => "On",
        PlaytestCommand.AutoPlay when _autoPlayOn => "On",
        PlaytestCommand.Slower when _assists.Speed < 1f => $"Speed {SpeedText}",
        PlaytestCommand.Faster when _assists.Speed > 1f => $"Speed {SpeedText}",
        _ => null
    };

    private void SkipBeat(GameState state)
    {
        try
        {
            if (!StoryRunner.AdvanceOneBeat(state, _playtest!.Choices)) Notify("The story is over.");
        }
        catch (InvalidOperationException stuck)
        {
            // Flags changed by hand can leave the story with nowhere to go.
            Notify(stuck.Message);
        }
    }

    private void StepSolo(GameState state, RpgInputState local, float dt, List<SimSoundEvent> events)
    {
        if (AutoPlaying)
        {
            if (_autoPlayerState != state) (_autoPlayer, _autoPlayerState) = (new AutoPlayer(state) { WordsPerSecond = AutoPlayWordsPerSecond, Pick = _ => _playtest!.Choices.Answer, LeftOut = _playtest!.Choices.LeftOut }, state);
            _assists.Step(state, _autoPlayer!.NextInputs, dt, events);
            return;
        }
        _assists.Step(state, _ =>
        {
            var now = local;
            local = GuestInput.WithoutPresses(local);
            return new() { [0] = now };
        }, dt, events);
    }

    private void Notify(string text) => (_notice, _noticeLeft) = (text, NoticeSeconds);

    private void DrawPlaytest()
    {
        if (_screenshotDue)
        {
            _screenshotDue = false;
            Notify($"Saved {SaveScreenshot()}");
        }
        if (_playtest != null || _script != null)
        {
            BeginSprites(applyViewScale: true);
            if (_playtest != null && _capture == null)
            {
                if (_playtest.Open)
                {
                    var mouse = ReadMouse();
                    _playtestView.DrawMenu(_playtest.Build(OpenGame), mouse.X, mouse.Y);
                }
                _playtestView.DrawStatus(StatusWords(), _noticeLeft > 0f ? _notice : null);
            }
            if (_script != null) _playtestView.DrawScript(_script);
            else if (_playtest != null) _playtestView.DrawKeyHints();
            _batch.End();
        }
        _recorder?.Film(GraphicsDevice);
    }

    private IEnumerable<string> StatusWords()
    {
        yield return OpenGame is { } state ? Act1Sequences.Current(state) is { } here ? $"{here.Code} {here.Title}" : "Between parts"
            : _screen == Screen.Play ? "Co-op" : "Title";
        if (_assists.GodMode) yield return "God mode";
        if (AutoPlaying) yield return "Auto-play";
        if (_assists.Speed != 1f) yield return $"Speed {SpeedText}";
        if (_assists.FreezeClock) yield return "Clock stopped";
        if (_showPhysics) yield return "Physics";
    }

    private string SaveScreenshot()
    {
        var folder = _options.ScreenshotDir ?? DefaultScreenshotFolder;
        Directory.CreateDirectory(folder);
        var path = Path.GetFullPath(Path.Combine(folder, $"school-rush-{DateTime.Now.ToString("yyyy-MM-dd-HHmmss-fff", CultureInfo.InvariantCulture)}.png"));
        Screenshot.Save(GraphicsDevice, path);
        return path;
    }

    private static string DefaultScreenshotFolder
    {
        get
        {
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            return pictures.Length > 0 ? Path.Combine(pictures, "School Rush") : Path.Combine(Path.GetDirectoryName(SaveSystem.DefaultSavePath)!, "..", "screenshots");
        }
    }
}
