using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

public sealed partial class SchoolRushGame : Game
{
    private const int WindowW = HudLayout.DesignWidth;
    private const int WindowH = HudLayout.DesignHeight;

    private enum Screen { Title, Lobby, Play }
    private enum TitleField { None, Name, Join }

    private readonly LaunchOptions _options;
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _batch = null!;
    private ContentBank _art = null!;
    private AudioBank _audio = null!;
    private UiSkin _skin = null!;
    private WorldStage _stage = null!;
    private ZoneRenderer _zoneRenderer = null!;
    private CombatRenderer _combatRenderer = null!;
    private RpgHud _hud = null!;
    private MinigameOverlay _overlay = null!;
    private PlayerSprites _players = null!;
    private CustomizerScreen _customizer = null!;
    private RenderTarget2D? _worldTarget;

    private readonly GameSettings _settings;
    private readonly GameMenuState _menu = new();
    private readonly PlannerState _planner = new();
    private PlannerOverlay _plannerScreen = null!;
    private Screen _screen = Screen.Title;
    private TitleField _focus = TitleField.None;
    private string _playerName = PlayerAlias.DefaultFor(0);
    /// <summary>The look picked on the title screen for the next new game, or null for the usual one.</summary>
    private PlayerAppearance? _playerLook;
    private CustomizerState? _titleCustomizer;
    private string _joinCode = "";
    private string? _roomCode;
    private MultiplayerMode _lobbyMode = MultiplayerMode.Solo;
    private LanLink? _lan;
    private GameState? _state;

    private RpgInputState _guestInput = new(HotbarSelect: -1);
    private readonly GuestInputSender _guestSender = new();
    private readonly HashSet<SimSoundEvent> _guestSounds = [];
    private float _netTick;
    private float _time;
    private readonly Conversation _conversation = new();
    private float _camX;
    private float _camY;
    private float _zoneFade;
    private int _lastTransitionCounter;
    /// <summary>The story scene that was on last frame, to notice when it ends.</summary>
    private SceneId? _sceneOn;
    private readonly DisplayWindow _display;
    private readonly FullscreenShortcut _fullscreenShortcut = new();
    private ScreenView _view;
    private RenderTarget2D? _enlargedWorld;

    private KeyboardState _prevKeys;
    private MouseState _prevMouse;
    private GamePadState _prevPad;

    private readonly CaptureDirector? _capture;
    private int _frame;
    private SelfCheck? _selfCheck;

    public SchoolRushGame(LaunchOptions options)
    {
        _options = options;
        _settings = options.SelfCheckDir == null ? GameSettings.Load() : new GameSettings();
        var capturing = options.CaptureDir != null || options.CaptureSlice2Dir != null || options.CaptureCombatDir != null || options.CaptureFinalDir != null || options.CaptureRenderDir != null;
        _graphics = new GraphicsDeviceManager(this) { SynchronizeWithVerticalRetrace = true };
        _display = new DisplayWindow(Window, _graphics, _settings, capturing || options.RecordPath != null
            ? ((int)MathF.Round(WindowW * options.CaptureViewScale), (int)MathF.Round(WindowH * options.CaptureViewScale))
            : null);
        IsMouseVisible = true;
        Window.Title = "School Rush - Act 1: Willow Creek Boarding High";
        PreparePlaytest();
        if (!string.IsNullOrWhiteSpace(options.CaptureRenderDir))
        {
            Directory.CreateDirectory(options.CaptureRenderDir);
            _capture = new CaptureDirector(options.CaptureRenderDir, CaptureMode.RenderShowcase);
            // Every step has to be drawn, however slow this computer is, or the pictures would differ from run to run.
            IsFixedTimeStep = false;
        }
        else if (!string.IsNullOrWhiteSpace(options.CaptureFinalDir))
        {
            Directory.CreateDirectory(options.CaptureFinalDir);
            _capture = new CaptureDirector(options.CaptureFinalDir, CaptureMode.FinalShowcase);
        }
        else if (!string.IsNullOrWhiteSpace(options.CaptureSlice2Dir))
        {
            Directory.CreateDirectory(options.CaptureSlice2Dir);
            _capture = new CaptureDirector(options.CaptureSlice2Dir, CaptureMode.Slice2);
        }
        else if (!string.IsNullOrWhiteSpace(options.CaptureCombatDir))
        {
            Directory.CreateDirectory(options.CaptureCombatDir);
            _capture = new CaptureDirector(options.CaptureCombatDir, CaptureMode.CombatShowcase);
        }
        else if (!string.IsNullOrWhiteSpace(options.CaptureDir))
        {
            Directory.CreateDirectory(options.CaptureDir);
            _capture = new CaptureDirector(options.CaptureDir, CaptureMode.CoreTour);
        }
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _art = new ContentBank(GraphicsDevice);
        _audio = new AudioBank(_options.Mute || _settings.Muted, _recorder?.Sound);
        _audio.SetVolume(_settings.Volume);
        _players = new PlayerSprites(GraphicsDevice, _art);
        _skin = new UiSkin(_batch, _art, _players);
        // Pictures and films show the game at its best, and nobody has to play while they are made.
        var isForLater = _capture != null || _options.RecordPath != null || _options.SelfCheckDir != null;
        _stage = new WorldStage(GraphicsDevice, _batch, _art, _players, _options.Graphics == GraphicsMode.Auto && isForLater ? GraphicsMode.Full : _options.Graphics);
        if (_stage.Problem is { } simple) Console.WriteLine($"Simple graphics: {simple}.");
        _zoneRenderer = new ZoneRenderer(_stage.Batch, _art, _players);
        _combatRenderer = new CombatRenderer(_stage.Batch, _art, _skin);
        var garden = new GardenScreen(_skin, _art);
        _plannerScreen = new PlannerOverlay(_skin, _art);
        _hud = new RpgHud(_skin, _players, garden, _plannerScreen);
        _customizer = new CustomizerScreen(GraphicsDevice, _art, _skin, _players);
        _overlay = new MinigameOverlay(_stage.Batch, _art, _skin, _customizer, garden);
        _worldTarget = new RenderTarget2D(GraphicsDevice, Constants.LogicalWidth, Constants.LogicalHeight);
        StartPlaytest();
        if (_options.SelfCheckDir is { } folder)
        {
            Directory.CreateDirectory(folder);
            _selfCheck = new SelfCheck(folder, Window, _display, _audio, _settings, CheckLighting);
        }
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = _recorder != null ? FrameRecorder.StepSeconds : Math.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        StepScript(dt);
        _time += dt;
        if (_zoneFade > 0f) _zoneFade = Math.Max(0f, _zoneFade - dt * 3.8f);

        _display.Update(dt);
        var keys = ReadKeys();
        SyncView();
        var mouse = ReadMouse();
        var pad = GamePad.GetState(PlayerIndex.One);

        if (_capture != null)
        {
            switch (_capture.Mode)
            {
                case CaptureMode.Slice2:
                    RunCaptureSlice2(dt);
                    break;
                case CaptureMode.CombatShowcase:
                    RunCapture(dt);
                    break;
                case CaptureMode.FinalShowcase:
                    RunCaptureFinal(dt);
                    break;
                case CaptureMode.CoreTour:
                    RunCapture(dt);
                    break;
                case CaptureMode.RenderShowcase:
                    RunCaptureRender();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_capture.Mode), _capture.Mode, "Unhandled capture mode.");
            }
        }
        else if (_selfCheck != null)
        {
            if (_selfCheck.Update(dt)) Exit();
        }
        else if (_playtest is { Open: true })
        {
            UpdatePlaytestMenu(keys, mouse);
        }
        else if (_screen == Screen.Title)
        {
            UpdateTitle(keys, mouse);
        }
        else if (_screen == Screen.Lobby)
        {
            UpdateLobby(keys, mouse);
        }
        else
        {
            UpdatePlay(dt, keys, mouse, pad);
        }
        _audio.Update(_recorder != null ? dt : (float)gameTime.ElapsedGameTime.TotalSeconds, _screen == Screen.Play ? _state : null);

        _prevKeys = keys;
        _prevMouse = mouse;
        _prevPad = pad;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        SyncView();
        GraphicsDevice.Clear(new Color(44, 28, 18));
        BeginSprites(applyViewScale: true);
        if (_screen == Screen.Title || _screen == Screen.Lobby) DrawTitle();
        else DrawPlay();
        _batch.End();
        DrawPlaytest();

        if (_capture != null)
        {
            _frame++;
            _capture.MaybeSave(GraphicsDevice, _screen, _state, _menu);
        }
        _selfCheck?.AfterDraw(GraphicsDevice);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        if (_capture == null && _selfCheck == null) _settings.Save();
        _recorder?.Dispose();
        _lan?.Dispose();
        _worldTarget?.Dispose();
        _enlargedWorld?.Dispose();
        _audio.Dispose();
        _customizer.Dispose();
        _stage.Dispose();
        _players.Dispose();
        _art.Dispose();
        base.UnloadContent();
    }

    private void UpdateTitle(KeyboardState keys, MouseState mouse)
    {
        if (_titleCustomizer is { } draft)
        {
            UpdateTitleCustomizer(draft, keys, mouse);
            return;
        }
        if (Pressed(keys, Keys.Escape)) Exit();
        if (_focus == TitleField.None && InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Mute)) ToggleMute();

        if (_focus == TitleField.Name) _playerName = EditText(_playerName, keys, PlayerAlias.Append);
        if (_focus == TitleField.Join) _joinCode = EditText(_joinCode, keys, (code, c) => Protocol.NormalizeRoomCode(code + c));

        if (!Clicked(mouse)) return;
        var p = mouse.Position;

        if (TitleLayout.NameBox.Contains(p.X, p.Y)) { _focus = TitleField.Name; return; }
        if (TitleLayout.JoinCode.Contains(p.X, p.Y)) { _focus = TitleField.Join; return; }
        _focus = TitleField.None;

        if (TitleLayout.Customize.Contains(p.X, p.Y))
        {
            _titleCustomizer = new CustomizerState(_playerLook ?? PlayerAppearance.Sam, PlayerAlias.Clean(_playerName));
            _audio.Play(SfxClip.UiClick);
            return;
        }
        if (TitleLayout.NewSolo.Contains(p.X, p.Y)) { StartSolo(opening: true); return; }
        if (TitleLayout.Continue.Contains(p.X, p.Y) && SaveSystem.HasSave(_options.SavePath)) { ContinueSolo(); return; }
        if (TitleLayout.Host.Contains(p.X, p.Y)) { StartHost(); return; }
        if (TitleLayout.FullScreen.Contains(p.X, p.Y)) { ToggleFullscreen(); return; }
        if (TitleLayout.Join.Contains(p.X, p.Y) && Protocol.IsValidRoomCode(_joinCode)) { StartJoin(); return; }
    }

    private void UpdateTitleCustomizer(CustomizerState draft, KeyboardState keys, MouseState mouse)
    {
        var events = new List<SimSoundEvent>();
        var action = _customizer.Update(draft, keys, _prevKeys, Clicked(mouse), mouse.Position, events);
        _audio.PlayEvents(events);
        if (action == null) return;
        if (action == AppearanceAction.Confirm) (_playerLook, _playerName) = (draft.Look, draft.Alias);
        _titleCustomizer = null;
    }

    private void UpdateLobby(KeyboardState keys, MouseState mouse)
    {
        if (Pressed(keys, Keys.Escape) || (Clicked(mouse) && TitleLayout.LobbyCancel.Contains(mouse.X, mouse.Y)))
        {
            _lan?.Dispose();
            _lan = null;
            _screen = Screen.Title;
            return;
        }
        if (_lan == null) return;

        foreach (var msg in _lan.Drain())
        {
            if (_lobbyMode == MultiplayerMode.Host && msg.Type == "hello")
            {
                var campaign = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, _playerName, msg.Name, _playerLook, msg.Look?.Look);
                SceneDirector.StartOpening(campaign);
                _lan.Send(new NetMessage
                {
                    Type = "welcome",
                    HostName = _playerName,
                    Snapshot = RpgSnapshot.Pack(campaign)
                });
                Enter(campaign, isNew: true);
            }
            else if (_lobbyMode == MultiplayerMode.Guest && msg.Type == "welcome" && msg.Snapshot != null)
            {
                var campaign = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest, msg.HostName, GuestName, null, _playerLook);
                msg.Snapshot.ApplyToGuest(campaign);
                Enter(campaign, isNew: true);
            }
        }

        if (_lobbyMode == MultiplayerMode.Guest && _lan.Connected && _state == null)
        {
            _lan.Send(new NetMessage { Type = "hello", Name = GuestName, Look = new AppearanceRequest { Look = _playerLook } });
        }
    }

    /// <summary>A guest who left the alias alone joins as the second character instead of as another Sam.</summary>
    private string? GuestName => _playerName == PlayerAlias.DefaultFor(0) ? null : _playerName;

    private void UpdatePlay(float dt, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var state = _state;
        if (state == null) return;

        if (InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Mute) && (_menu.Open || !_overlay.Claims(state, keys))) ToggleMute();
        if (Pressed(keys, Keys.F5)) QuickSave(state);

        // A partner can start a scene or a fight while this one is still reading.
        if (_planner.Open && !StudentPlanner.CanOpen(state, state.LocalPlayerId)) _planner.Close();
        if (_planner.Open)
        {
            UpdatePlanner(state, dt, keys, mouse, pad);
            return;
        }
        if (AsksForPlanner(state, keys, mouse, pad))
        {
            OpenPlanner();
            return;
        }

        var openMenu = InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Menu) ||
                       InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Pause);
        if (openMenu && (_menu.Open || !_overlay.Claims(state, keys)))
        {
            if (_menu.ListeningFor != null) _menu.CancelRebind();
            else _menu.Toggle();
            _audio.Play(SfxClip.UiClick);
            return;
        }
        if (InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Bell) && (_menu.Open || !_overlay.Claims(state, keys)))
        {
            if (_menu.Open && _menu.Tab == MenuTab.CaseBoard) _menu.Close();
            else _menu.OpenAt(MenuTab.CaseBoard);
            _audio.Play(SfxClip.UiClick);
            return;
        }

        var link = state.Mode == MultiplayerMode.Guest && _lan is { Connected: true } ? _lan : null;
        _overlay.SendDormRequest = link == null
            ? null
            : request => link.Send(new NetMessage { Type = "dorm_request", PlayerId = state.LocalPlayerId, Dorm = request });
        _overlay.SendAppearanceRequest = link == null
            ? null
            : request => link.Send(new NetMessage { Type = "appearance_request", PlayerId = state.LocalPlayerId, Look = request });
        _overlay.SendToHost = link == null ? null : link.Send;

        if (_menu.Open)
        {
            UpdateMenu(state, keys, mouse);
            return;
        }

        var events = new List<SimSoundEvent>();
        if (!AutoPlaying && _overlay.UpdateOverlay(state, keys, _prevKeys, mouse, _prevMouse, events))
        {
            SchoolLifeSystems.StepActiveSessions(state, dt);
            PumpNetworkWhileInOverlay(state, dt);
            SmoothCameraToLocalPlayer(dt);
            _audio.PlayEvents(events);
            return;
        }

        var inScene = state.Scene != null;
        if (!inScene && state.LocalPlayer.Zone == ZoneId.DormRoom && Pressed(keys, Keys.B))
        {
            _overlay.RequestDorm(state, state.LocalPlayerId, new DormRequest { Action = DormAction.OpenEditor }, events);
            _audio.Play(SfxClip.UiClick);
            return;
        }
        if (!inScene && state.LocalPlayer.Zone == ZoneId.DormRoom && Pressed(keys, Keys.G))
        {
            _overlay.RequestDorm(state, state.LocalPlayerId, new DormRequest { Action = DormAction.FlipCorkboard }, events);
            _audio.PlayEvents(events);
            return;
        }

        var performing = state.LocalPlayer.Performance != null;
        if (!inScene && !performing && !CombatSystem.IsInActiveCombat(state, state.LocalPlayerId) && !RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId) &&
            (Pressed(keys, Keys.F) || (state.LocalPlayer.Zone == ZoneId.SchoolGarden && Clicked(mouse) && GardenLayout.BasketPill.Contains(mouse.X, mouse.Y))))
        {
            _overlay.Request(state, state.LocalPlayerId, new NetMessage { Type = NetMessage.GardenType, Garden = new GardenRequest { Action = GardenAction.OpenBasket } }, events);
            _audio.PlayEvents(events);
            return;
        }

        if (!inScene && !performing && InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Rotate))
        {
            RpgSimulation.ToggleSidekickFollow(state);
            _audio.Play(SfxClip.UiClick);
        }

        if (!AutoPlaying && state.Act1Victory is { Showing: true })
        {
            if (Pressed(keys, Keys.Space) || Pressed(keys, Keys.Enter) ||
                (Clicked(mouse) && CombatRenderer.Act1VictoryContinueButton().Contains(mouse.X, mouse.Y)))
            {
                RpgSimulation.DismissAct1Victory(state);
                _audio.Play(SfxClip.MenuConfirm);
            }
            return;
        }

        void Ask(MusicRequest music) => _overlay.Request(state, state.LocalPlayerId, new NetMessage { Type = NetMessage.MusicType, Music = music }, events);
        IReadOnlyCollection<int> lanes = [];
        if (performing) lanes = AutoPlaying ? PlayByItself(_overlay.Music.Play.Session) : _overlay.Music.ReadRhythm(state, keys, _prevKeys, Clicked(mouse), mouse.Position, Ask);
        // Whoever is playing has their hands full, and the keys for walking are the keys of the song.
        var localInput = performing ? new RpgInputState() : _conversation.Gate(state, ReadPlayInput(state, keys, mouse, pad));

        if (state.Mode == MultiplayerMode.Solo)
        {
            StepSolo(state, localInput, dt, events);
        }
        else if (state.Mode == MultiplayerMode.Host)
        {
            DrainHostMessages();
            if (_lan?.Connected != true) SceneDirector.PartnerLeft(state);
            var inputs = new Dictionary<int, RpgInputState>
            {
                [0] = localInput,
                [1] = _guestInput
            };
            RpgSimulation.Step(state, inputs, dt, events);
            _guestInput = GuestInput.WithoutPresses(_guestInput);
            _guestSounds.UnionWith(events);
            SendSnapshotIfDue(state, dt);
        }
        else
        {
            if (_guestSender.Next(localInput, dt, _lan?.Connected == true) is { } toSend)
                _lan?.Send(NetMessage.FromInput(1, toSend));
            DrainGuestMessages(state);
        }

        _overlay.Music.Play.Update(state, dt * _assists.Speed, lanes);
        foreach (var request in _overlay.Music.Play.Requests) Ask(request);
        _audio.PlayNotes(_overlay.Music.Play.Sounds);
        _audio.PlayEvents(events);
        _conversation.Update(state, dt * _assists.Speed);
        _audio.Talk(_conversation);
        NoticeSceneChange(state);

        if (state.ZoneTransitionCounter != _lastTransitionCounter)
        {
            _lastTransitionCounter = state.ZoneTransitionCounter;
            _zoneFade = 1f;
            SnapCameraToLocalPlayer();
        }
        else
        {
            SmoothCameraToLocalPlayer(dt);
        }
    }

    /// <summary>The planner's key or button, or a click on its badge, at a moment when it can be read.</summary>
    private bool AsksForPlanner(GameState state, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        if (_menu.ListeningFor != null || !StudentPlanner.CanOpen(state, state.LocalPlayerId)) return false;
        return InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Planner)
            || pad.IsButtonDown(Buttons.Y) && _prevPad.IsButtonUp(Buttons.Y)
            || !_menu.Open && Clicked(mouse) && HudLayout.PlannerBadge().Contains(mouse.X, mouse.Y);
    }

    private void OpenPlanner()
    {
        _menu.Close();
        _planner.OpenAt(PlannerTab.Today);
        _audio.Play(SfxClip.UiClick);
    }

    private void UpdatePlanner(GameState state, float dt, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var before = (_planner.Tab, _planner.Row);
        var request = _plannerScreen.Update(_planner, keys, _prevKeys, pad, _prevPad, _settings, Clicked(mouse), mouse.Position);
        if (request != PlannerRequest.None) _planner.Close();
        if (request == PlannerRequest.Journal) _menu.Toggle();
        if (request == PlannerRequest.People) _menu.OpenAt(MenuTab.Relationships);
        if (request != PlannerRequest.None || before != (_planner.Tab, _planner.Row)) _audio.Play(SfxClip.UiClick);
        PumpNetworkWhileInOverlay(state, dt);
        SmoothCameraToLocalPlayer(dt);
    }

    /// <summary>Auto-play knows every song by heart.</summary>
    private static int[] PlayByItself(RhythmSession? song) => song != null && RhythmBot.LaneToPress(song, 1f) is >= 0 and var lane ? [lane] : [];

    private void UpdateMenu(GameState state, KeyboardState keys, MouseState mouse)
    {
        if (_menu.ListeningFor != null)
        {
            var pressed = InputMap.FirstPressedKeyName(keys, _prevKeys);
            if (pressed != null)
            {
                _settings.TryBind(_menu.ListeningFor.Value, pressed);
                _settings.Save();
                _menu.CancelRebind();
                _audio.Play(SfxClip.UiClick);
            }
            return;
        }

        if (Pressed(keys, Keys.Q) || Pressed(keys, Keys.Left) && _menu.Tab != MenuTab.Settings) _menu.StepTab(-1);
        if (Pressed(keys, Keys.Right) && _menu.Tab != MenuTab.Settings) _menu.StepTab(1);

        if (_menu.Tab == MenuTab.Settings)
        {
            if (Pressed(keys, Keys.Up)) _menu.MoveFocus(-1, SettingsPage.Rows.Count);
            if (Pressed(keys, Keys.Down)) _menu.MoveFocus(1, SettingsPage.Rows.Count);
            if (Pressed(keys, Keys.Left)) ApplySettingsStep(-1);
            if (Pressed(keys, Keys.Right)) ApplySettingsStep(1);
            if (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space)) ActivateSettingsRow();
        }

        if (!Clicked(mouse)) return;
        var p = mouse.Position;

        for (var i = 0; i < GameMenuState.Tabs.Length; i++)
        {
            if (HudLayout.MenuTab(i).Contains(p.X, p.Y))
            {
                _menu.SelectTab(GameMenuState.Tabs[i]);
                _audio.Play(SfxClip.UiClick);
                return;
            }
        }

        if (HudLayout.MenuSave().Contains(p.X, p.Y)) { QuickSave(state); return; }
        if (HudLayout.MenuCustomize().Contains(p.X, p.Y))
        {
            if (!CharacterCustomization.CanOpen(state, state.LocalPlayerId)) return;
            _menu.Close();
            _overlay.RequestAppearance(state, state.LocalPlayerId, new AppearanceRequest { Action = AppearanceAction.Open }, []);
            _audio.Play(SfxClip.UiClick);
            return;
        }
        if (HudLayout.MenuReport().Contains(p.X, p.Y))
        {
            if (!AcademicRecordSystem.CanPreview(state, state.LocalPlayerId)) return;
            _menu.Close();
            _overlay.Request(state, state.LocalPlayerId, new NetMessage { Type = NetMessage.GradesType, Grades = new GradesRequest { Open = true } }, []);
            _audio.Play(SfxClip.UiClick);
            return;
        }
        if (HudLayout.MenuPlanner().Contains(p.X, p.Y))
        {
            if (StudentPlanner.CanOpen(state, state.LocalPlayerId)) OpenPlanner();
            return;
        }
        if (HudLayout.MenuClose().Contains(p.X, p.Y)) { _menu.Close(); _audio.Play(SfxClip.UiClick); return; }
        if (HudLayout.MenuTitle().Contains(p.X, p.Y))
        {
            _lan?.Dispose();
            _lan = null;
            _menu.Close();
            _screen = Screen.Title;
            return;
        }

        if (_menu.Tab == MenuTab.Settings)
        {
            for (var row = 0; row < SettingsPage.Rows.Count; row++)
            {
                if (HudLayout.SettingRow(row).Contains(p.X, p.Y))
                {
                    _menu.MoveFocus(row - _menu.FocusIndex, SettingsPage.Rows.Count);
                    ActivateSettingsRow();
                    return;
                }
            }
        }
    }

    private void DrawTitle()
    {
        var titleTex = _art.Act1Title ?? _art.Title;
        _batch.Draw(titleTex, new Rectangle(0, 0, WindowW, WindowH), Color.White);
        _skin.Dim(0.10f);

        const string logo = "SCHOOL RUSH";
        var logoX = (WindowW - UiSkin.TextWidth(logo, 5)) / 2;
        _skin.Text(logo, logoX + 5, 42, 5, UiSkin.Ink * 0.65f);
        _skin.Text(logo, logoX, 36, 5, UiSkin.Cream, outline: true);

        const string sub = "Act 1: Willow Creek Boarding High  |  Undercover Boarding-School RPG";
        var subBox = new UiRect(WindowW / 2 - 350, 108, 700, 38);
        _skin.TooltipCard(subBox, false);
        _skin.Act1Icon(Act1Atlas.UiMayorsStarBadge, subBox.X + 14, subBox.Y + 9, 20, 20);
        _skin.Act1Icon(Act1Atlas.UiMayorsStarBadge, subBox.Right - 34, subBox.Y + 9, 20, 20);
        _skin.HudText(sub, subBox.CenterX - UiSkin.TextWidth(sub, 1) / 2, subBox.Y + 11, 1, UiSkin.Ink);
        if (_problem != null)
        {
            var problemBox = new UiRect(WindowW / 2 - 350, 154, 700, 74);
            _skin.TooltipCard(problemBox, false);
            _skin.Wrapped(_problem, problemBox.X + 16, problemBox.Y + 12, 1, UiSkin.AlertRed, 83);
        }

        if (_screen == Screen.Lobby)
        {
            _skin.Window(TitleLayout.Lobby);
            _skin.Icon(_lobbyMode == MultiplayerMode.Host ? MenuIcon.HostRoom : MenuIcon.JoinRoom, TitleLayout.LobbyIcon);
            _skin.HudText(_lobbyMode == MultiplayerMode.Host ? "Hosting 2P Co-op Room" : "Joining 2P Co-op Room", TitleLayout.LobbyIcon.Right + 10, 514, 2, UiSkin.Ink);
            if (_roomCode != null) _skin.HudText("Room code:  " + _roomCode, 560, 558, 2, UiSkin.Confirm);
            _skin.HudText(_lan?.Status ?? "Connecting...", 560, 602, 1, UiSkin.WoodDark);
            _skin.DangerButton(TitleLayout.LobbyCancel, "Cancel", false, MenuIcon.Close);
            return;
        }

        if (_titleCustomizer is { } draft)
        {
            var pointer = ReadMouse();
            _customizer.Draw(draft, pointer.X, pointer.Y, _time);
            return;
        }

        _skin.Window(TitleLayout.Card);
        _skin.Wrapped("Go undercover as a transfer student, balance classes and suspicion, make allies, and recover Chief Vance's stolen badge - solo with Danny or in 2P LAN co-op!", 520, 560, 1, UiSkin.Ink, 68);

        _skin.HudText("Detective Alias", 520, 610, 1, UiSkin.WoodDark);
        _skin.ParchmentPanel(TitleLayout.NameBox);
        if (_focus == TitleField.Name) _skin.Stroke(TitleLayout.NameBox, UiSkin.Confirm);
        _skin.HudText(_playerName + (_focus == TitleField.Name ? "_" : ""), 532, 639, 2, UiSkin.Ink);

        var mouse = ReadMouse();
        bool Hover(UiRect button) => button.Contains(mouse.X, mouse.Y);

        var photo = TitleLayout.Photo;
        _skin.ParchmentPanel(photo);
        _players.Wear(PlayerSprites.DraftSlot, _playerLook ?? PlayerAppearance.Sam);
        _skin.Player(_players.Sheet(PlayerSprites.DraftSlot), Direction.S, 0, photo.X + 6, photo.Y + 2, 32, 64);
        _skin.Button(TitleLayout.Customize, "Customize", false, Hover(TitleLayout.Customize), false, MenuIcon.Customize);

        _skin.Button(TitleLayout.NewSolo, "New Solo", true, Hover(TitleLayout.NewSolo), false, MenuIcon.NewGame);
        var hasSave = SaveSystem.HasSave(_options.SavePath);
        _skin.Button(TitleLayout.Continue, hasSave ? "Continue" : "No Save", hasSave, Hover(TitleLayout.Continue), false, MenuIcon.Load, hasSave);
        _skin.Button(TitleLayout.Host, "Host 2P Co-op", false, Hover(TitleLayout.Host), false, MenuIcon.HostRoom);
        _skin.Button(TitleLayout.FullScreen, _settings.Fullscreen ? "Windowed" : "Full Screen", false, Hover(TitleLayout.FullScreen), false, _settings.Fullscreen ? MenuIcon.WindowSize : MenuIcon.FullScreen);

        _skin.ParchmentPanel(TitleLayout.JoinCode);
        if (_focus == TitleField.Join) _skin.Stroke(TitleLayout.JoinCode, UiSkin.Confirm);
        _skin.HudText(string.IsNullOrEmpty(_joinCode) ? "4-LETTER CODE" : _joinCode, 530, 783, 1, UiSkin.Ink);
        _skin.Button(TitleLayout.Join, "Join 2P", Protocol.IsValidRoomCode(_joinCode), Hover(TitleLayout.Join), false, MenuIcon.JoinRoom);

        _skin.HudText("WASD move | Shift sprint | Space talk/use | E Case Board | F5 save", 520, 836, 1, UiSkin.WoodDark);
    }

    private void DrawPlay()
    {
        var state = _state;
        if (state == null || _worldTarget == null) return;

        foreach (var player in state.Players) _players.Wear(player.PlayerId, player.Appearance);
        var zone = WillowCreekWorld.GetZone(state.LocalPlayer.Zone);
        var hasOverlay = SchoolLifeSystems.HasActiveSession(state, state.LocalPlayerId);
        var prompt = _menu.Open || _planner.Open || hasOverlay || RpgSimulation.HasActiveDialogue(state, state.LocalPlayerId) || CombatSystem.IsInActiveCombat(state, state.LocalPlayerId)
            ? null
            : RpgSimulation.FindNearbyInteractable(state, state.LocalPlayerId);

        _batch.End();
        var (shakeX, shakeY) = CombatSystem.GetCameraShakeOffset(state.Combat, _time);
        _stage.Draw(_zoneRenderer, state, zone, _camX + shakeX, _camY + shakeY, _time, prompt, _overlay, _combatRenderer, _worldTarget);

        DrawWorldToWindow(_worldTarget);
        BeginSprites(applyViewScale: true);
        if (_showPhysics && state.Scene is null or { Backdrop: SceneBackdrop.World }) _playtestView.DrawPhysics(PhysicsView.Marks(state), _camX + shakeX, _camY + shakeY);

        if (_zoneFade > 0.01f)
        {
            _skin.Dim(Math.Clamp(_zoneFade, 0f, 0.85f));
        }

        var mouse = ReadMouse();
        // A song on the stage gets the whole picture, with nothing on it but the notes and what people say.
        if (MusicSystem.IsMusicMade(state) && state.LocalPlayer.Performance != null || state.Music.Recital != null && state.LocalPlayer.Zone == ZoneId.MusicRoom) _hud.DrawAside(state, _conversation);
        else _hud.DrawWorldChrome(state, _settings, _conversation, prompt, mouse.X, mouse.Y, _menu.Open || _planner.Open || hasOverlay, _time, _combatRenderer);
        if (hasOverlay)
        {
            _overlay.DrawOverlay(state, mouse.X, mouse.Y, _time);
        }
        if (_menu.Open)
        {
            _hud.DrawMenu(state, _menu, _settings, mouse.X, mouse.Y, _audio.Muted);
        }
        else if (_planner.Open)
        {
            _plannerScreen.Draw(state, _planner, _settings, mouse.X, mouse.Y);
        }
        else if (_showPhysics && !hasOverlay) _playtestView.DrawLegend(state);
    }

    /// <summary>
    /// Fits the world picture to the window. When an art pixel would not cover a whole number of screen pixels,
    /// the picture is first enlarged by a whole number and then shrunk smoothly. Every art pixel comes out the
    /// same size with a sharp edge, where a direct copy would make some rows and columns wider than others.
    /// </summary>
    private void DrawWorldToWindow(RenderTarget2D world)
    {
        var source = world;
        var sampler = SamplerState.PointClamp;
        var enlarge = _view.WorldPrescale;
        if (enlarge > 1)
        {
            var (w, h) = (world.Width * enlarge, world.Height * enlarge);
            if (_enlargedWorld?.Width != w)
            {
                _enlargedWorld?.Dispose();
                _enlargedWorld = new RenderTarget2D(GraphicsDevice, w, h);
            }
            GraphicsDevice.SetRenderTarget(_enlargedWorld);
            _batch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.Opaque);
            _batch.Draw(world, new Rectangle(0, 0, w, h), Color.White);
            _batch.End();
            source = _enlargedWorld;
            sampler = SamplerState.LinearClamp;
        }

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(new Color(44, 28, 18));
        _batch.Begin(samplerState: sampler, blendState: BlendState.Opaque, transformMatrix: ViewTransform);
        _batch.Draw(source, new Rectangle(0, 0, WindowW, WindowH), Color.White);
        _batch.End();
    }

    /// <summary>Starts a new campaign. The screenshot tours leave the opening scenes out.</summary>
    private void StartSolo(bool opening)
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo, _playerName, p1Look: _playerLook);
        if (opening) SceneDirector.StartOpening(state);
        Enter(state, isNew: true);
        _audio.Play(opening ? SfxClip.MenuConfirm : SfxClip.SchoolBell);
    }

    private void Enter(GameState state, bool isNew)
    {
        _state = state;
        _lastTransitionCounter = state.ZoneTransitionCounter;
        _sceneOn = state.Scene?.Id;
        _screen = Screen.Play;
        _conversation.Reset();
        _overlay.Music.Play.Reset();
        _planner.Close();
        SnapCameraToLocalPlayer();
        _audio.BeginCampaign(state, isNew);
    }

    /// <summary>Remembers scenes that have been played to the end, so a replay can skip them.</summary>
    private void NoticeSceneChange(GameState state)
    {
        if (state.Scene?.Id == _sceneOn) return;
        if (_sceneOn is { } finished)
        {
            // Saying "not today" to a friend is not the same as having seen the scene.
            if (!_options.IsPlaytest && StoryPlan.Played(state, finished) && _settings.SeenScenes.Add(finished)) _settings.Save();
            if (finished == SceneId.TheGate) _audio.Play(SfxClip.SchoolBell);
        }
        _sceneOn = state.Scene?.Id;
    }

    private void ContinueSolo()
    {
        var loaded = SaveSystem.Load(_options.SavePath);
        if (loaded == null) { StartSolo(opening: true); return; }
        Enter(loaded, isNew: false);
        _audio.Play(SfxClip.MenuConfirm);
    }

    private void StartHost()
    {
        _roomCode = Protocol.GenerateRoomCode();
        _lobbyMode = MultiplayerMode.Host;
        _lan?.Dispose();
        _lan = new LanLink(host: true, _roomCode);
        _lan.Start();
        _screen = Screen.Lobby;
        _audio.Play(SfxClip.MenuConfirm);
    }

    private void StartJoin()
    {
        _roomCode = _joinCode;
        _lobbyMode = MultiplayerMode.Guest;
        _lan?.Dispose();
        _lan = new LanLink(host: false, _joinCode);
        _lan.Start();
        _screen = Screen.Lobby;
        _audio.Play(SfxClip.MenuConfirm);
    }

    private void QuickSave(GameState state)
    {
        var ok = SaveSystem.Save(state, _options.IsPlaytest ? SaveSystem.PlaytestSavePath : null);
        state.ToastMessage = ok ? _options.IsPlaytest ? "Saved to the playtest file, not to slot 1." : "Campaign saved to slot 1!" : "Save failed - check write permissions.";
        state.ToastTimer = 3f;
        _audio.Play(ok ? SfxClip.MenuConfirm : SfxClip.QuizWrong);
    }

    /// <summary>Keeps the two rooms in step while a player has a full-screen activity such as the dorm editor open.</summary>
    private void PumpNetworkWhileInOverlay(GameState state, float dt)
    {
        if (state.Mode == MultiplayerMode.Guest)
        {
            DrainGuestMessages(state);
            return;
        }
        if (state.Mode != MultiplayerMode.Host) return;
        DrainHostMessages();
        // The world is paused here, so a guest's press must not fire late when it starts again.
        _guestInput = GuestInput.WithoutPresses(_guestInput);
        SendSnapshotIfDue(state, dt);
    }

    private void SendSnapshotIfDue(GameState state, float dt)
    {
        _netTick += dt;
        if (_lan?.Connected != true || _netTick < 0.05f) return;
        _netTick = 0f;
        var snapshot = RpgSnapshot.Pack(state);
        snapshot.Sounds = [.. _guestSounds];
        _guestSounds.Clear();
        _lan.Send(new NetMessage { Type = "state_snapshot", Snapshot = snapshot });
    }

    private void DrainHostMessages()
    {
        if (_lan == null) return;
        foreach (var msg in _lan.Drain())
        {
            if (msg.Type == "player_input" && msg.PlayerId == 1)
            {
                _guestInput = GuestInput.Merge(_guestInput, msg.ToInput());
            }
            else if (msg.Type == "dorm_request" && msg.Dorm != null && _state != null)
            {
                var sounds = new List<SimSoundEvent>();
                DormCustomization.Apply(_state, 1, msg.Dorm, sounds);
                _guestSounds.UnionWith(sounds);
            }
            else if (msg.Type == "appearance_request" && msg.Look != null && _state != null)
            {
                var sounds = new List<SimSoundEvent>();
                CharacterCustomization.Apply(_state, 1, msg.Look, sounds);
                _guestSounds.UnionWith(sounds);
            }
            else if (_state != null)
            {
                var sounds = new List<SimSoundEvent>();
                CozyLife.Apply(_state, 1, msg, sounds);
                _guestSounds.UnionWith(sounds);
            }
        }
    }

    private void DrainGuestMessages(GameState state)
    {
        if (_lan == null) return;
        foreach (var msg in _lan.Drain())
        {
            if (msg.Type == "state_snapshot" && msg.Snapshot != null)
            {
                msg.Snapshot.ApplyToGuest(state);
                _audio.PlayEvents(msg.Snapshot.Sounds);
            }
        }
    }

    private void SnapCameraToLocalPlayer()
    {
        if (_state == null) return;
        (_camX, _camY) = WorldCamera.Target(_state);
    }

    private void SmoothCameraToLocalPlayer(float dt)
    {
        if (_state == null) return;
        var (tx, ty) = WorldCamera.Target(_state);
        var lerp = Math.Clamp(dt * 10f, 0f, 1f);
        _camX += (tx - _camX) * lerp;
        _camY += (ty - _camY) * lerp;
    }

    private void ToggleMute()
    {
        _settings.Muted = !_settings.Muted;
        _audio.SetMuted(_settings.Muted || _options.Mute);
        _settings.Save();
    }

    private void ApplySettingsStep(int dir)
    {
        switch (SettingsPage.Rows[_menu.FocusIndex].Kind)
        {
            case SettingKind.Volume: _settings.NudgeVolume(dir * 0.1f); break;
            case SettingKind.Mute: _settings.Muted = !_settings.Muted; break;
            case SettingKind.WindowSize: _display.StepSize(dir); break;
            case SettingKind.FullScreen: _display.ToggleFullscreen(); break;
            case SettingKind.Key: return;
            default: throw new ArgumentOutOfRangeException(nameof(_menu.FocusIndex), _menu.FocusIndex, null);
        }
        _settings.Save();
        _audio.SetVolume(_settings.Volume);
        _audio.SetMuted(_settings.Muted || _options.Mute);
        _audio.Play(SfxClip.UiClick);
    }

    private void ActivateSettingsRow()
    {
        if (SettingsPage.Rows[_menu.FocusIndex].Action is { } action) _menu.BeginRebind(action);
        else ApplySettingsStep(1);
    }

    private void ToggleFullscreen()
    {
        _display.ToggleFullscreen();
        _settings.Save();
        _audio.Play(SfxClip.UiClick);
    }

    /// <summary>Reads the keyboard, handles the full screen shortcut, and hides its keys from everything else.</summary>
    private KeyboardState ReadKeys()
    {
        var keys = _script?.Keys ?? Keyboard.GetState();
        var alt = keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt);
        var macChord = InputMap.MacFullScreenDown(keys);
        if (_fullscreenShortcut.Update(keys.IsKeyDown(Keys.F11) || macChord, alt, keys.IsKeyDown(Keys.Enter)) && _capture == null) ToggleFullscreen();
        return new KeyboardState(ReadPlaytestKeys(keys)
            .Where(k => k != Keys.F11 && !(k == Keys.F && macChord) && !(k == Keys.Enter && _fullscreenShortcut.HidesEnter)).ToArray());
    }

    private void SyncView()
    {
        _view = _display.View;
        _skin.View = _view;
    }

    private RpgInputState ReadPlayInput(GameState state, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var inCombat = CombatSystem.IsInActiveCombat(state, state.LocalPlayerId);
        var hotbar = -1;
        if (Pressed(keys, Keys.D1)) hotbar = 0;
        else if (Pressed(keys, Keys.D2)) hotbar = 1;
        else if (Pressed(keys, Keys.D3)) hotbar = 2;
        else if (Pressed(keys, Keys.D4)) hotbar = 3;
        else if (Pressed(keys, Keys.D5)) hotbar = 4;
        else if (Pressed(keys, Keys.D6)) hotbar = 5;

        var leftClick = Clicked(mouse);
        if (leftClick && DialoguePanel.ChoiceAt(state, _conversation, mouse.X, mouse.Y) is >= 0 and var choice) hotbar = choice;
        else if (leftClick && !inCombat && GardenScreen.SeedAt(state, RpgSimulation.FindNearbyInteractable(state, state.LocalPlayerId), mouse.X, mouse.Y) is >= 0 and var seed) hotbar = seed;
        // A click anywhere turns the page too, but a question waits for a click on an answer.
        var clicksOn = leftClick && RpgSimulation.GetDialogue(state, state.LocalPlayerId) is { } line && (line.Choices.Count == 0 || !_conversation.IsDone);
        var rightClick = mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;

        return new RpgInputState(
            Up: InputMap.Down(keys, _settings, GameAction.MoveUp) || pad.ThumbSticks.Left.Y > 0.4f || pad.DPad.Up == ButtonState.Pressed,
            Down: InputMap.Down(keys, _settings, GameAction.MoveDown) || pad.ThumbSticks.Left.Y < -0.4f || pad.DPad.Down == ButtonState.Pressed,
            Left: InputMap.Down(keys, _settings, GameAction.MoveLeft) || pad.ThumbSticks.Left.X < -0.4f || pad.DPad.Left == ButtonState.Pressed,
            Right: InputMap.Down(keys, _settings, GameAction.MoveRight) || pad.ThumbSticks.Left.X > 0.4f || pad.DPad.Right == ButtonState.Pressed,
            Sprint: InputMap.Down(keys, _settings, GameAction.Dash) || pad.Buttons.B == ButtonState.Pressed,
            InteractPressed: clicksOn || (inCombat ? Pressed(keys, Keys.E) : InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Interact))
                || (pad.Buttons.A == ButtonState.Pressed && _prevPad.Buttons.A == ButtonState.Released),
            ActionPressed: InputMap.Pressed(keys, _prevKeys, _settings, GameAction.PopQuiz),
            DodgePressed: (inCombat && (Pressed(keys, Keys.Space) || (pad.Buttons.B == ButtonState.Pressed && _prevPad.Buttons.B == ButtonState.Released)))
                || Pressed(keys, Keys.LeftShift),
            Sneak: !inCombat && (InputMap.SneakDown(keys) || pad.Buttons.LeftShoulder == ButtonState.Pressed),
            LightAttackPressed: inCombat && (Pressed(keys, Keys.J) || leftClick || (pad.Buttons.X == ButtonState.Pressed && _prevPad.Buttons.X == ButtonState.Released)),
            HeavyAttackPressed: inCombat && (Pressed(keys, Keys.K) || rightClick || (pad.Buttons.Y == ButtonState.Pressed && _prevPad.Buttons.Y == ButtonState.Released)),
            BlockHeld: inCombat && (keys.IsKeyDown(Keys.L) || keys.IsKeyDown(Keys.Q) || pad.Buttons.LeftShoulder == ButtonState.Pressed),
            GadgetPressed: inCombat && (Pressed(keys, Keys.F) || (pad.Buttons.RightShoulder == ButtonState.Pressed && _prevPad.Buttons.RightShoulder == ButtonState.Released)),
            HotbarSelect: hotbar,
            SkipPressed: SceneHud.CanSkip(state, _settings) && (Pressed(keys, Keys.Back) || (pad.Buttons.Back == ButtonState.Pressed && _prevPad.Buttons.Back == ButtonState.Released)));
    }

    /// <summary>Scripted traversal across all 5 Willow Creek zones + Case Board, or full Slice 3 Combat Showcase.</summary>
    private void RunCapture(float dt)
    {
        if (_capture == null) return;
        _capture.Time += dt;
        var t = _capture.Time;

        if (_capture.CombatShowcase)
        {
            RunCombatShowcaseCapture(dt, t);
            return;
        }

        if (_screen == Screen.Title && t > 1.2f)
        {
            StartSolo(opening: false);
            if (_state != null)
            {
                _state.WorldFlags.Add("shed_gate_unlocked");
                SkillSystem.AwardXp(_state, SkillId.Combat, 45);
                SkillSystem.AwardXp(_state, SkillId.Investigation, 45);
            }
        }
        var state = _state;
        if (state == null) return;

        var events = new List<SimSoundEvent>();
        var p = state.LocalPlayer;
        RpgInputState input = default;

        if (t is >= 1.8f and < 4.5f)
        {
            // Walk right across DormRoom into ClassroomsHallway!
            input = new RpgInputState(Right: true, Sprint: true);
        }
        else if (t is >= 4.5f and < 6.8f && p.Zone == ZoneId.ClassroomsHallway)
        {
            if (p.WorldX < 15.0f) input = new RpgInputState(Right: true, Sprint: true);
            else if (p.WorldY > 5.0f) input = new RpgInputState(Up: true, Sprint: true);
        }
        else if (t >= 7.2f && t < 7.3f && p.Zone == ZoneId.ClassroomsHallway)
        {
            // Jump to Courtyard after hallway capture
            var portal = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway).Portals.First(x => x.TargetZone == ZoneId.Courtyard);
            RpgSimulation.TryTransferZone(state, p, portal, events);
            CaseBoard.AddClue(state, "badge_stolen", "Stolen Mayor's Star Badge", "Vanished from the hallway trophy case during Civic Day.", ZoneId.ClassroomsHallway, 0);
            CaseBoard.AddClue(state, "chalk_dust_case", "Red Chalk Residue", "Red chalk dust left on the pried-open trophy latch.", ZoneId.ClassroomsHallway, 0);
        }
        else if (t is >= 7.6f and < 9.9f && p.Zone == ZoneId.Courtyard)
        {
            // Walk across courtyard toward Rocco without hitting the east portal prematurely
            if (p.WorldY < 8.0f) input = new RpgInputState(Down: true);
            else if (p.WorldX < 17.0f) input = new RpgInputState(Right: true, Sprint: true);
        }
        else if (t >= 10.2f && t < 10.5f && p.Zone != ZoneId.Rooftop && !_capture.HasSaved("rooftop.png"))
        {
            var portal = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway).Portals.First(x => x.TargetZone == ZoneId.Rooftop);
            RpgSimulation.TryTransferZone(state, p, portal, events);
        }
        else if (t is >= 10.8f and < 13.0f && p.Zone == ZoneId.Rooftop)
        {
            if (p.WorldX < 10.5f) input = new RpgInputState(Right: true, Sprint: true);
            else if (p.WorldY > 6.5f) input = new RpgInputState(Up: true);
        }
        else if (t >= 13.4f && t < 13.7f && p.Zone == ZoneId.Rooftop)
        {
            var portal = WillowCreekWorld.GetZone(ZoneId.Courtyard).Portals.First(x => x.TargetZone == ZoneId.GangHangout);
            RpgSimulation.TryTransferZone(state, p, portal, events);
        }
        else if (t is >= 13.8f and < 16.0f && p.Zone == ZoneId.GangHangout)
        {
            input = new RpgInputState(Right: true);
        }
        else if (t >= 16.6f && !_menu.Open)
        {
            _menu.OpenAt(MenuTab.CaseBoard);
        }

        if (!_menu.Open)
        {
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, dt, events);
        }

        if (state.ZoneTransitionCounter != _lastTransitionCounter)
        {
            _lastTransitionCounter = state.ZoneTransitionCounter;
            _zoneFade = 0f;
            SnapCameraToLocalPlayer();
        }
        else
        {
            SmoothCameraToLocalPlayer(dt);
        }

        if (t > 18.2f) Exit();
    }

    private void RunCombatShowcaseCapture(float dt, float t)
    {
        if (_capture == null) return;
        var events = new List<SimSoundEvent>();

        if (_state == null)
        {
            StartSolo(opening: false);
            var st = _state!;
            st.Sidekick.Recruited = true;
            st.Sidekick.Following = true;
            st.Npcs.First(n => n.Id == NpcId.Danny).FriendshipHearts = 3;
            st.Npcs.First(n => n.Id == NpcId.UncleLou).FriendshipHearts = 2;
            st.Npcs.First(n => n.Id == NpcId.Rocco).FriendshipHearts = 3;
            st.Npcs.First(n => n.Id == NpcId.Nadia).FriendshipHearts = 2;
            CaseBoard.CompleteMilestone(st, MilestoneId.TransferArrival, 0);
            CaseBoard.AddClue(st, "badge_stolen", "Stolen Mayor's Star Badge", "Vanished from the trophy case.", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(st, MilestoneId.HandlerBriefing, 0);
            CaseBoard.AddClue(st, "mercer_probation", "Front-Row Probation", "Watched by Ms. Mercer.", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(st, MilestoneId.CaughtCheating, 0);
            CaseBoard.AddClue(st, "locker_whisper", "Locker Tip", "Rocco in Courtyard.", ZoneId.ClassroomsHallway, 0);
            CaseBoard.CompleteMilestone(st, MilestoneId.CoverForSidekick, 0);
            CombatSystem.StartEncounter(st, CombatEncounterId.EarlyBullyAmbush, 0, events);
            SnapCameraToLocalPlayer();
        }

        var state = _state!;
        RpgInputState input = default;

        // Scene 1 (0..3.6s): Early Bully Clash vs Lv 4 Rocco in Courtyard
        if (t < 3.6f)
        {
            input = new RpgInputState(Right: true, LightAttackPressed: ((int)(t * 5) % 2 == 0), BlockHeld: t > 1.8f && t < 2.4f);
        }
        // Scene 2 (3.6..7.6s): Lv 3+ Rooftop Showdown with Chalk-Cloud Stun + Heavy Smash
        else if (t >= 3.6f && !_capture.StageTriggered(2))
        {
            SkillSystem.AwardXp(state, SkillId.Combat, 200);
            SkillSystem.AwardXp(state, SkillId.Investigation, 120);
            SkillSystem.AwardXp(state, SkillId.Charm, 80);
            CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
            CaseBoard.CompleteMilestone(state, MilestoneId.TrainAndLevelUp, 0);
            CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
            state.LocalPlayer.HotbarIndex = 0; // Chalk Cloud
            SnapCameraToLocalPlayer();
        }
        else if (t is >= 3.6f and < 7.6f)
        {
            var throwChalk = t > 4.4f && !_capture.StageTriggered(21);
            var heavy = t > 5.4f && !_capture.StageTriggered(22);
            var dodge = t > 6.3f && !_capture.StageTriggered(23);
            input = new RpgInputState(
                Right: t < 5.0f,
                Up: dodge,
                GadgetPressed: throwChalk,
                HeavyAttackPressed: heavy,
                LightAttackPressed: t > 4.8f && ((int)(t * 6) % 2 == 0),
                DodgePressed: dodge);
        }
        // Scene 3 (7.6..11.2s): Gang Hangout Raid vs Goons & Lieutenant + Walkie Decoy
        else if (t >= 7.6f && !_capture.StageTriggered(3))
        {
            CaseBoard.AddClue(state, "viper_shed", "Rocco's Shed Key", "Unlocked shed gate.", ZoneId.Rooftop, 0);
            CaseBoard.CompleteMilestone(state, MilestoneId.RooftopShowdown, 0);
            state.WorldFlags.Add("shed_gate_unlocked");
            CombatSystem.StartEncounter(state, CombatEncounterId.GangHangoutRaid, 0, events);
            state.LocalPlayer.HotbarIndex = 1; // Walkie Decoy
            SnapCameraToLocalPlayer();
        }
        else if (t is >= 7.6f and < 11.2f)
        {
            var throwDecoy = t > 8.4f && !_capture.StageTriggered(31);
            var throwStink = t > 9.4f && !_capture.StageTriggered(32);
            if (throwStink) state.LocalPlayer.HotbarIndex = 2;
            input = new RpgInputState(
                Right: t < 9.8f,
                GadgetPressed: throwDecoy || throwStink,
                LightAttackPressed: t > 8.8f && ((int)(t * 6) % 2 == 0));
        }
        // Scene 4 (11.2..15.2s): School Fair Maze Finale vs Viper Crane + Confetti Cannon!
        else if (t >= 11.2f && !_capture.StageTriggered(4))
        {
            CaseBoard.AddClue(state, "fair_maze_map", "Viper's Ledger", "Fairground handoff.", ZoneId.GangHangout, 0);
            CaseBoard.CompleteMilestone(state, MilestoneId.GangLeaderLead, 0);
            CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0, events);
            state.LocalPlayer.WorldX = 12.6f;
            state.LocalPlayer.WorldY = 9.2f;
            SnapCameraToLocalPlayer();
        }
        else if (t is >= 11.2f and < 15.2f)
        {
            if (t > 12.3f && !_capture.StageTriggered(41) && state.Combat != null)
            {
                SchoolFairMaze.FireConfettiCannon(state, state.Combat, events, manual: true);
            }
            input = new RpgInputState(
                Up: t < 13.0f,
                HeavyAttackPressed: t > 13.0f && !_capture.StageTriggered(42),
                LightAttackPressed: t > 12.6f && ((int)(t * 6) % 2 == 0));
        }
        // Scene 5 (15.2..17.2s): Act 1 Complete Victory Dossier!
        else if (t >= 15.2f && !_capture.StageTriggered(5))
        {
            WinAndSkipTheGoodbyes(state, events);
        }

        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = input }, dt, events);
        _audio.PlayEvents(events);
        if (state.ZoneTransitionCounter != _lastTransitionCounter)
        {
            _lastTransitionCounter = state.ZoneTransitionCounter;
            _zoneFade = 0f;
            SnapCameraToLocalPlayer();
        }
        else
        {
            SmoothCameraToLocalPlayer(dt);
        }

        if (t > 17.2f) Exit();
    }

    private MouseState ReadMouse() => _script?.Mouse ?? MapMouse(Mouse.GetState());

    private MouseState MapMouse(MouseState mouse)
    {
        var (x, y) = _view.ToCanvas(mouse.X, mouse.Y);
        // The mouse is read from the whole desktop, so a click in another program must not count here.
        if (!IsActive) return new MouseState(x, y, mouse.ScrollWheelValue, default, default, default, default, default);
        return new MouseState(
            x,
            y,
            mouse.ScrollWheelValue,
            mouse.LeftButton,
            mouse.MiddleButton,
            mouse.RightButton,
            mouse.XButton1,
            mouse.XButton2);
    }

    private void BeginSprites(bool applyViewScale) =>
        _batch.Begin(
            samplerState: SamplerState.PointClamp,
            blendState: BlendState.AlphaBlend,
            transformMatrix: applyViewScale ? ViewTransform : Matrix.Identity);

    private Matrix ViewTransform => Matrix.CreateScale(_view.Scale) * Matrix.CreateTranslation(_view.OffsetX, _view.OffsetY, 0f);

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);
    private bool Clicked(MouseState mouse) => mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

    private string EditText(string current, KeyboardState keys, Func<string, char, string> append)
    {
        if (Pressed(keys, Keys.Back) && current.Length > 0) return current[..^1];
        return InputMap.TypedChars(keys, _prevKeys).Aggregate(current, append);
    }

    /// <summary>Scripted Slice 2 showcase capture: dorm editor + disguised corkboard, curfew flashlight stealth, Study-vs-Cheat exam, clubs UI, and Tessa's black market.</summary>
    private void RunCaptureSlice2(float dt)
    {
        if (_capture == null) return;
        _capture.Time += dt;
        var t = _capture.Time;
        var events = new List<SimSoundEvent>();

        if (_screen == Screen.Title)
        {
            StartSolo(opening: false);
            if (_state != null)
            {
                _state.Money = 260;
                _state.Sidekick.Recruited = true;
                SkillSystem.AwardXp(_state, SkillId.Charm, 60);
                SkillSystem.AwardXp(_state, SkillId.Stealth, 55);
                SchoolLifeSystems.AddFriendship(_state, NpcId.Tessa, 45);
                SchoolLifeSystems.AddFriendship(_state, NpcId.Danny, 45);
                DormCustomization.UpgradeStudyDesk(_state);
                DormCustomization.TryPlaceItem(_state, PropKind.DormLamp, 4, 3, out _);
                DormCustomization.TryPlaceItem(_state, PropKind.DormRug, 9, 6, out _);
                DormCustomization.TryPlaceItem(_state, PropKind.DormPoster, 4, 1, out _);
                DormCustomization.ToggleCorkboardDisguise(_state, 0);
                SchoolLifeSystems.OpenDormEditor(_state, 0);
                var s = SchoolLifeSystems.GetSession(_state, 0);
                if (s != null) { s.DormCursorX = 6; s.DormCursorY = 4; s.SelectedIndex = 2; }
            }
        }
        var state = _state;
        if (state == null) return;

        // Stage 2: Curfew Flashlight Stealth in ClassroomsHallway!
        if (t >= 1.5f && !_capture.HasSaved("curfew-flashlight-stealth.png"))
        {
            if (SchoolLifeSystems.HasActiveSession(state, 0)) SchoolLifeSystems.CloseSession(state, 0);
            state.Clock.MinuteOfDay = Constants.CurfewMinute + 20;
            var p = state.LocalPlayer;
            p.Zone = ZoneId.ClassroomsHallway;
            p.WorldX = 14.2f;
            p.WorldY = 9.4f;
            p.Facing = Direction.S;
            p.IsSneaking = true;
            state.CurfewPatrol.Active = true;
            state.CurfewPatrol.Zone = ZoneId.ClassroomsHallway;
            state.CurfewPatrol.WorldX = 11.2f;
            state.CurfewPatrol.WorldY = 12.6f;
            state.CurfewPatrol.FacingAngleRad = -0.10f;
            state.CurfewPatrol.PauseTimer = 0f;
            var pem = state.Npcs.FirstOrDefault(n => n.Id == NpcId.MrPembrook);
            if (pem != null) { pem.Zone = ZoneId.ClassroomsHallway; pem.WorldX = 11.2f; pem.WorldY = 12.6f; pem.Facing = Direction.E; }
            state.ToastMessage = "22:20 Curfew! Sneak past Mr. Pembrook's yellow flashlight beam!";
            state.ToastTimer = 5f;
            SnapCameraToLocalPlayer();
        }
        // Stage 3: Study-vs-Cheat Exam Overlay!
        else if (t >= 3.0f && !_capture.HasSaved("study-vs-cheat-exam.png"))
        {
            state.Clock.MinuteOfDay = 9 * 60 + 15;
            state.CurfewPatrol.Active = false;
            state.LocalPlayer.IsSneaking = false;
            state.ToastMessage = null;
            state.SchoolLife.Knowledge = 40;
            if (SchoolLifeSystems.GetSession(state, 0)?.Kind != ActivityKind.Exam)
            {
                var exam = SchoolLifeSystems.StartExam(state, 0, ExamKind.WeeklyQuiz);
                exam.PeekMeterPos = 0.52f;
            }
            SchoolLifeSystems.StepActiveSessions(state, dt);
        }
        // Stage 4: After-School Clubs & Odd Jobs UI!
        else if (t >= 4.5f && !_capture.HasSaved("clubs-and-jobs.png"))
        {
            if (SchoolLifeSystems.GetSession(state, 0)?.Kind != ActivityKind.ClubHub)
            {
                SchoolLifeSystems.OpenClubHub(state, 0);
            }
        }
        // Stage 5: Tessa's School Black Market!
        else if (t >= 6.0f && !_capture.HasSaved("tessa-black-market.png"))
        {
            if (SchoolLifeSystems.GetSession(state, 0)?.Kind != ActivityKind.BlackMarket)
            {
                state.LocalPlayer.Zone = ZoneId.Courtyard;
                state.LocalPlayer.WorldX = 7.0f;
                state.LocalPlayer.WorldY = 5.5f;
                SnapCameraToLocalPlayer();
                SchoolLifeSystems.OpenBlackMarket(state, 0);
                var shop = SchoolLifeSystems.GetSession(state, 0);
                if (shop != null) shop.ShopCategory = BlackMarketCategory.SpyGadgets;
            }
        }

        if (t > 7.4f) Exit();
    }

    private enum CaptureMode { CoreTour, Slice2, CombatShowcase, FinalShowcase, RenderShowcase }

    /// <summary>Full Act 1 unified showcase tour capturing all 9 key moments + video reel.</summary>
    private void RunCaptureFinal(float dt)
    {
        if (_capture == null) return;
        _capture.Time += dt;
        var t = _capture.Time;
        var events = new List<SimSoundEvent>();

        if (_screen == Screen.Title)
        {
            if (t > 1.8f)
            {
                StartSolo(opening: false);
                if (_state != null)
                {
                    _state.WorldFlags.Add("shed_gate_unlocked");
                    _state.Money = 95;
                }
            }
            return;
        }

        var state = _state;
        if (state == null) return;
        var p = state.LocalPlayer;

        // 1.8s - 3.8s: Dorm Room (with disguised corkboard & cozy decor)
        if (t is >= 1.8f and < 3.8f)
        {
            if (!_capture.StageTriggered(1))
            {
                p.Zone = ZoneId.DormRoom;
                p.WorldX = 5.5f;
                p.WorldY = 6.2f;
                p.Facing = Direction.S;
                DormCustomization.UpgradeStudyDesk(state);
                DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 4, 3, out _);
                DormCustomization.TryPlaceItem(state, PropKind.DormRug, 9, 6, out _);
                DormCustomization.ToggleCorkboardDisguise(state, 0, events);
                state.Clock.MinuteOfDay = 8 * 60 + 15;
                SnapCameraToLocalPlayer();
            }
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Right: t < 2.5f) }, dt, events);
        }
        // 3.8s - 6.0s: Autumn Courtyard (weeping willows, Rocco, Tessa, Fairground Arch)
        else if (t is >= 3.8f and < 6.0f)
        {
            if (!_capture.StageTriggered(2))
            {
                p.Zone = ZoneId.Courtyard;
                p.WorldX = 11.5f;
                p.WorldY = 10.0f;
                p.Facing = Direction.S;
                state.Clock.MinuteOfDay = 13 * 60 + 20;
                RpgSimulation.RefreshNpcSchedules(state);
                SnapCameraToLocalPlayer();
            }
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Right: t < 4.5f) }, dt, events);
        }
        // 6.0s - 8.4s: Curfew Stealth after 22:00 with Warden Mr. Pembrook's yellow flashlight cone
        else if (t is >= 6.0f and < 8.4f)
        {
            if (!_capture.StageTriggered(3))
            {
                SchoolLifeSystems.CloseSession(state, 0);
                state.Clock.MinuteOfDay = Constants.CurfewMinute + 20;
                p.Zone = ZoneId.ClassroomsHallway;
                p.WorldX = 14.2f;
                p.WorldY = 9.4f;
                p.Facing = Direction.S;
                p.IsSneaking = true;
                state.CurfewPatrol.Active = true;
                state.CurfewPatrol.Zone = ZoneId.ClassroomsHallway;
                state.CurfewPatrol.WorldX = 11.2f;
                state.CurfewPatrol.WorldY = 12.6f;
                state.CurfewPatrol.FacingAngleRad = -0.10f;
                state.CurfewPatrol.PauseTimer = 0f;
                var pem = state.Npcs.FirstOrDefault(n => n.Id == NpcId.MrPembrook);
                if (pem != null) { pem.Zone = ZoneId.ClassroomsHallway; pem.WorldX = 11.2f; pem.WorldY = 12.6f; pem.Facing = Direction.E; }
                state.ToastMessage = "22:20 Curfew! Sneak past Mr. Pembrook's yellow flashlight beam!";
                state.ToastTimer = 5f;
                SnapCameraToLocalPlayer();
            }
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Left: t < 6.6f, Sneak: true) }, dt, events);
        }
        // 8.4s - 10.6s: Study-vs-Cheat Exam minigame in Homeroom
        else if (t is >= 8.4f and < 10.6f)
        {
            if (!_capture.StageTriggered(4))
            {
                state.CurfewPatrol.Active = false;
                p.IsSneaking = false;
                state.ToastMessage = null;
                state.Clock.MinuteOfDay = 9 * 60 + 15;
                state.SchoolLife.Knowledge = 45;
                p.Zone = ZoneId.ClassroomsHallway;
                p.WorldX = 5.5f;
                p.WorldY = 5.5f;
                SnapCameraToLocalPlayer();
                var exam = SchoolLifeSystems.StartExam(state, 0, ExamKind.WeeklyQuiz);
                exam.PeekMeterPos = 0.52f;
            }
            SchoolLifeSystems.StepActiveSessions(state, dt);
        }
        // 10.6s - 12.8s: Tessa's School Black Market
        else if (t is >= 10.6f and < 12.8f)
        {
            if (!_capture.StageTriggered(5))
            {
                SchoolLifeSystems.CloseSession(state, 0);
                state.Clock.MinuteOfDay = 16 * 60 + 10;
                p.Zone = ZoneId.Courtyard;
                p.WorldX = 7.0f;
                p.WorldY = 5.5f;
                SnapCameraToLocalPlayer();
                SchoolLifeSystems.OpenBlackMarket(state, 0);
                var shop = SchoolLifeSystems.GetSession(state, 0);
                if (shop != null) shop.ShopCategory = BlackMarketCategory.SpyGadgets;
            }
            SchoolLifeSystems.StepActiveSessions(state, dt);
        }
        // 12.8s - 16.2s: Rooftop Showdown with Rocco + Tessa's Chalk Smoke Bomb
        else if (t is >= 12.8f and < 16.2f)
        {
            if (!_capture.StageTriggered(6))
            {
                SchoolLifeSystems.CloseSession(state, 0);
                state.Money = 160;
                SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "chalk_smoke_bomb", out _, events);
                SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "stink_pellet", out _, events);
                state.Clock.MinuteOfDay = 17 * 60 + 30;
                while (SkillSystem.GetLevel(state, SkillId.Combat) < 4)
                    SkillSystem.AwardXp(state, SkillId.Combat, 60);
                CaseBoard.CompleteMilestone(state, MilestoneId.TransferArrival, 0);
                CaseBoard.AddClue(state, "badge_stolen", "Uncle Lou's Badge Dossier", "Red Chalk clue.", ZoneId.ClassroomsHallway, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.HandlerBriefing, 0);
                CaseBoard.AddClue(state, "mercer_probation", "Ms. Mercer's Warning", "Keep grades up.", ZoneId.ClassroomsHallway, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.CaughtCheating, 0);
                CaseBoard.AddClue(state, "locker_whisper", "Danny's Locker Tip", "Rocco's turf.", ZoneId.ClassroomsHallway, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.CoverForSidekick, 0);
                CaseBoard.AddClue(state, "rocco_turf", "Rocco's Varsity Jacket Patch", "Red Chalk mark.", ZoneId.Courtyard, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.EarlyBullyBeatdown, 0);
                SkillSystem.AwardXp(state, SkillId.Investigation, 120);
                CaseBoard.CompleteMilestone(state, MilestoneId.TrainAndLevelUp, 0);
                CombatSystem.StartEncounter(state, CombatEncounterId.RooftopShowdown, 0, events);
                p.HotbarIndex = 0;
                SnapCameraToLocalPlayer();
            }
            var useGadget = !_capture.StageTriggered(61) && t > 14.3f;
            var heavy = !_capture.StageTriggered(62) && t > 14.6f;
            var light = ((int)(t * 5f)) % 2 == 0;
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState>
            {
                [0] = new(Right: t < 13.7f, LightAttackPressed: light && t > 13.6f, HeavyAttackPressed: heavy, GadgetPressed: useGadget)
            }, dt, events);
        }
        // 16.2s - 19.6s: School Fair Maze Finale vs Viper Crane
        else if (t is >= 16.2f and < 19.6f)
        {
            if (!_capture.StageTriggered(7))
            {
                if (state.Combat != null) state.Combat.TotalEnemiesDefeated += 4;
                SchoolLifeSystems.AddFriendship(state, NpcId.Danny, 70);
                SchoolLifeSystems.AddFriendship(state, NpcId.UncleLou, 65);
                SchoolLifeSystems.AddFriendship(state, NpcId.Tessa, 50);
                state.Clock.MinuteOfDay = 19 * 60 + 45;
                CaseBoard.AddClue(state, "viper_shed", "Rocco's Shed Key", "Unlocked shed gate.", ZoneId.Rooftop, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.RooftopShowdown, 0);
                CaseBoard.AddClue(state, "fair_maze_map", "Viper's Ledger", "Fairground handoff.", ZoneId.GangHangout, 0);
                CaseBoard.CompleteMilestone(state, MilestoneId.GangLeaderLead, 0);
                CombatSystem.StartEncounter(state, CombatEncounterId.SchoolFairFinale, 0, events);
                p.WorldX = 12.6f;
                p.WorldY = 9.2f;
                SnapCameraToLocalPlayer();
            }
            if (t > 17.2f && !_capture.StageTriggered(71) && state.Combat != null)
            {
                SchoolFairMaze.FireConfettiCannon(state, state.Combat, events, manual: true);
            }
            var light = ((int)(t * 5f)) % 2 == 0;
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState>
            {
                [0] = new(Up: t < 17.0f, LightAttackPressed: light && t > 17.1f, HeavyAttackPressed: t > 17.6f && !_capture.StageTriggered(72))
            }, dt, events);
        }
        // 19.6s - 22.0s: Act 1 Victory Screen (Mayor's Star Badge Recovered!)
        else if (t >= 19.6f)
        {
            if (!_capture.StageTriggered(8))
            {
                WinAndSkipTheGoodbyes(state, events);
            }
        }

        SmoothCameraToLocalPlayer(dt);
        if (t > 21.8f) Exit();
    }

    private static void WinAndSkipTheGoodbyes(GameState state, List<SimSoundEvent> events)
    {
        if (state.Combat is not { } combat) return;
        combat.HitStopTimer = 0f;
        foreach (var enemy in combat.Enemies) enemy.Hp = 0f;
        do
        {
            // Skipping stops at a choice, which has to be answered.
            var isChoosing = RpgSimulation.GetDialogue(state, 0) is { Choices.Count: > 0 };
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(SkipPressed: !isChoosing, HotbarSelect: isChoosing ? 0 : -1) }, 0.05f, events);
        }
        while (state.Scene != null);
    }

    private sealed class CaptureDirector(string dir, CaptureMode mode)
    {
        private readonly string _dir = dir;
        private readonly HashSet<string> _saved = [];
        private readonly HashSet<int> _stages = [];
        public CaptureMode Mode { get; } = mode;
        public bool CombatShowcase => Mode == CaptureMode.CombatShowcase;
        public float Time { get; set; }
        /// <summary>The name of the render showcase picture this frame is for.</summary>
        public string? ShotDue { get; set; }
        public bool HasSaved(string file) => _saved.Contains(file);
        public bool StageTriggered(int stage) => !_stages.Add(stage);

        public void MaybeSave(GraphicsDevice device, Screen screen, GameState? state, GameMenuState menu)
        {
            if (Mode == CaptureMode.RenderShowcase)
            {
                if (ShotDue is { } shot) SaveOnce(device, $"{shot}.png");
                return;
            }
            if (Mode == CaptureMode.FinalShowcase)
            {
                if (screen == Screen.Title && Time > 0.8f)
                    SaveOnce(device, "title-screen.png");
                if (state == null) return;
                if (Time > 2.6f && state.LocalPlayer.Zone == ZoneId.DormRoom)
                    SaveOnce(device, "dorm-room.png");
                if (Time > 4.8f && state.LocalPlayer.Zone == ZoneId.Courtyard && !SchoolLifeSystems.HasActiveSession(state, 0))
                    SaveOnce(device, "courtyard.png");
                if (Time > 7.2f && state.CurfewPatrol.Active)
                    SaveOnce(device, "curfew-stealth.png");
                if (Time > 9.4f && SchoolLifeSystems.GetSession(state, 0)?.Kind == ActivityKind.Exam)
                    SaveOnce(device, "study-vs-cheat-exam.png");
                if (Time > 11.6f && SchoolLifeSystems.GetSession(state, 0)?.Kind == ActivityKind.BlackMarket)
                    SaveOnce(device, "tessa-black-market.png");
                if (Time > 14.8f && state.Combat?.EncounterId == CombatEncounterId.RooftopShowdown)
                    SaveOnce(device, "rooftop-showdown.png");
                if (Time > 18.0f && state.Combat?.EncounterId == CombatEncounterId.SchoolFairFinale)
                    SaveOnce(device, "fair-maze-finale.png");
                if (Time > 20.5f && state.Act1Victory is { Showing: true })
                    SaveOnce(device, "act1-victory.png");
                return;
            }
            if (Mode == CaptureMode.Slice2)
            {
                if (state == null) return;
                if (Time > 0.7f && SchoolLifeSystems.GetSession(state, 0)?.Kind == ActivityKind.DormEditor)
                    SaveOnce(device, "dorm-editor-disguised.png");
                if (Time > 2.1f && state.CurfewPatrol.Active && !SchoolLifeSystems.HasActiveSession(state, 0))
                    SaveOnce(device, "curfew-flashlight-stealth.png");
                if (Time > 3.6f && SchoolLifeSystems.GetSession(state, 0)?.Kind == ActivityKind.Exam)
                    SaveOnce(device, "study-vs-cheat-exam.png");
                if (Time > 5.1f && SchoolLifeSystems.GetSession(state, 0)?.Kind == ActivityKind.ClubHub)
                    SaveOnce(device, "clubs-and-jobs.png");
                if (Time > 6.6f && SchoolLifeSystems.GetSession(state, 0)?.Kind == ActivityKind.BlackMarket)
                    SaveOnce(device, "tessa-black-market.png");
                return;
            }
            if (Mode == CaptureMode.CombatShowcase)
            {
                if (state == null) return;
                if (Time > 1.8f && state.Combat?.EncounterId == CombatEncounterId.EarlyBullyAmbush)
                    SaveOnce(device, "early-bully-clash.png");
                if (Time > 5.0f && state.Combat?.EncounterId == CombatEncounterId.RooftopShowdown)
                    SaveOnce(device, "rooftop-showdown-chalk.png");
                if (Time > 9.6f && state.Combat?.EncounterId == CombatEncounterId.GangHangoutRaid)
                    SaveOnce(device, "gang-hangout-raid.png");
                if (Time > 13.0f && state.Combat?.EncounterId == CombatEncounterId.SchoolFairFinale)
                    SaveOnce(device, "fair-maze-finale.png");
                if (Time > 15.8f && state.Act1Victory is { Showing: true })
                    SaveOnce(device, "act1-victory.png");
                return;
            }

            if (screen == Screen.Title && Time > 0.6f) SaveOnce(device, "title-screen.png");
            if (state == null) return;
            if (menu.Open && menu.Tab == MenuTab.CaseBoard && Time > 17.0f) SaveOnce(device, "case-board-menu.png");
            if (menu.Open) return;

            var zone = state.LocalPlayer.Zone;
            if (zone == ZoneId.DormRoom && Time > 1.5f) SaveOnce(device, "dorm-room.png");
            if (zone == ZoneId.ClassroomsHallway && Time > 6.5f) SaveOnce(device, "classrooms-hallway.png");
            if (zone == ZoneId.Courtyard && Time > 9.6f) SaveOnce(device, "courtyard.png");
            if (zone == ZoneId.Rooftop && Time > 12.6f) SaveOnce(device, "rooftop.png");
            if (zone == ZoneId.GangHangout && Time > 15.6f) SaveOnce(device, "gang-hangout.png");
        }

        private void SaveOnce(GraphicsDevice device, string file)
        {
            if (!_saved.Add(file)) return;
            Screenshot.Save(device, Path.Combine(_dir, file));
        }
    }
}
