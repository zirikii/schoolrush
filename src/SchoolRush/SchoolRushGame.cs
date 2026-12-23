using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

public sealed class SchoolRushGame : Game
{
    private const int WindowW = HudLayout.DesignWidth;
    private const int WindowH = HudLayout.DesignHeight;
    // Keep the art pass scale so a 16x32 character stays about one tile wide.
    private int Zoom => HudLayout.PlayZoom(_state?.Phase ?? GamePhase.Layout);
    private int ViewX => 0;
    private int ViewY => 0;
    private int ViewW => WindowW;
    private int ViewH => WindowH;

    private readonly LaunchOptions _options;
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _batch = null!;
    private ContentBank _art = null!;
    private AudioBank _audio = null!;
    private UiSkin _skin = null!;
    private PlayHud _hud = null!;
    private RenderTarget2D? _worldTarget;
    private readonly GameSettings _settings;
    private readonly GameMenuState _menu = new();
    private readonly RivalDialogueCue _dialogue = new();
    private GamePadState _prevPad;
    private bool _pausedByMenu;

    private Screen _screen = Screen.Title;
    private GameState? _state;
    private LanLink? _lan;
    private string _playerName = "Ms. Harper";
    private SubjectId _subject = SubjectId.Math;
    private string _joinCode = "";
    private string? _roomCode;
    private MultiplayerRole _role = MultiplayerRole.Solo;
    private TitleField _focus = TitleField.Name;
    private string? _selectedFurniture;
    private string? _selectedStudent;
    private int? _inventoryIndex;
    private string? _dragId;
    private float _rotationTimer;
    private float _snapTimer;
    private float _time;
    private float _bellTimer;
    private InputState _remoteInput = InputState.Empty();
    private KeyboardState _prevKeys;
    private MouseState _prevMouse;
    private readonly CaptureDirector? _capture;
    private int _frame;
    private bool _upgradePickedForCapture;
    private float _finaleHold;
    private float _camX;
    private float _camY;
    private bool _camReady;
    private GamePhase? _camPhase;
    private int _tutorialDismissedStep = -1;
    private float _viewScale;
    private Matrix _viewTransform;
    private readonly Dictionary<int, float> _lastWalk = new();

    public SchoolRushGame(LaunchOptions options)
    {
        _options = options;
        _settings = GameSettings.Load();
        if (options.Mute) _settings.Muted = true;
        // Capture records the designed 1600x960 frame. Play still fits smaller displays.
        _viewScale = options.CaptureDir != null ? 1f : Math.Min(_settings.WindowScale, FitScaleToDisplay());
        _viewTransform = Matrix.CreateScale(_viewScale);
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Math.Max(1, (int)Math.Round(WindowW * _viewScale)),
            PreferredBackBufferHeight = Math.Max(1, (int)Math.Round(WindowH * _viewScale)),
            SynchronizeWithVerticalRetrace = true,
            IsFullScreen = options.CaptureDir == null && _settings.Fullscreen
        };
        IsMouseVisible = true;
        Window.Title = "School Rush";
        Content.RootDirectory = "Content";
        if (options.CaptureDir != null)
        {
            Directory.CreateDirectory(options.CaptureDir);
            _capture = new CaptureDirector(options.CaptureDir);
        }
    }

    protected override void Initialize()
    {
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _art = new ContentBank(GraphicsDevice);
        _audio = new AudioBank(_options.Mute || _options.CaptureDir != null || _settings.Muted);
        _audio.SetVolume(_settings.Volume);
        _skin = new UiSkin(_batch, _art);
        _hud = new PlayHud(_skin);
        _worldTarget = new RenderTarget2D(GraphicsDevice, Constants.LogicalWidth, Constants.LogicalHeight);
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = Math.Min(0.05f, (float)gameTime.ElapsedGameTime.TotalSeconds);
        _time += dt;
        if (_bellTimer > 0) _bellTimer -= dt;
        var keys = Keyboard.GetState();
        var mouse = MapMouse(Mouse.GetState());
        var pad = GamePad.GetState(PlayerIndex.One);
        var typed = TypedChars(keys, _prevKeys);

        if (_capture != null)
        {
            RunCapture(dt);
        }
        else
        {
            HandleGlobalKeys(keys, pad);
            if (_screen == Screen.Title) UpdateTitle(keys, mouse, typed);
            else if (_screen == Screen.Lobby) UpdateLobby(keys, mouse);
            else UpdateGame(dt, keys, mouse, pad);
        }

        PumpNetwork();
        if (_state != null && _screen == Screen.Game)
        {
            TickDialogue(_state, dt);
            UpdateCamera(_state, dt, mouse);
        }
        _prevKeys = keys;
        _prevMouse = mouse;
        _prevPad = pad;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(90, 50, 24));
        BeginSprites(applyViewScale: true);
        if (_screen == Screen.Title || _screen == Screen.Lobby) DrawTitle();
        else DrawPlay();
        _batch.End();

        if (_capture != null)
        {
            _frame++;
            _capture.MaybeSave(GraphicsDevice, _frame, _screen, _state, _menu);
        }
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _art.Dispose();
        _audio.Dispose();
        _worldTarget?.Dispose();
        _lan?.Dispose();
        base.UnloadContent();
    }

    private void HandleGlobalKeys(KeyboardState keys, GamePadState pad)
    {
        if (InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Mute)) ToggleMute();
        if (_screen == Screen.Title) return;
        var menuPressed = InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Menu)
                          || InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Pause)
                          || PadPressed(pad, Buttons.Start)
                          || PadPressed(pad, Buttons.Back);
        if (!menuPressed) return;
        if (_menu.Open) CloseMenu();
        else OpenMenu();
    }

    private void OpenMenu()
    {
        _menu.Show();
        _pausedByMenu = _state?.Role == MultiplayerRole.Solo;
        _audio.Play("click");
    }

    private void CloseMenu()
    {
        _menu.Close();
        _pausedByMenu = false;
        _settings.Save();
        ApplySettings();
        _audio.Play("click");
    }

    private void ReturnToTitle()
    {
        _menu.Close();
        _pausedByMenu = false;
        _lan?.Dispose();
        _lan = null;
        _state = null;
        _screen = Screen.Title;
    }

    private void ToggleMute()
    {
        _audio.ToggleMute();
        _settings.Muted = _audio.Muted;
    }

    private void TickDialogue(GameState state, float dt)
    {
        if (state.Role != MultiplayerRole.Solo) return;
        var rival = state.LocalSide == RoomSide.Left ? state.Teachers[RoomSide.Right] : state.Teachers[RoomSide.Left];
        _dialogue.Tick(dt, rival.Name, AiRival.RivalSpeech(state));
    }

    private bool PadPressed(GamePadState pad, Buttons button) =>
        pad.IsButtonDown(button) && _prevPad.IsButtonUp(button);

    private void UpdateTitle(KeyboardState keys, MouseState mouse, string typed)
    {
        if (Pressed(keys, Keys.Tab))
        {
            _focus = _focus == TitleField.Name ? TitleField.Join : TitleField.Name;
        }
        if (_focus == TitleField.Name)
        {
            if (Pressed(keys, Keys.Back) && _playerName.Length > 0) _playerName = _playerName[..^1];
            if (_playerName.Length < 16) _playerName += typed;
        }
        else
        {
            if (Pressed(keys, Keys.Back) && _joinCode.Length > 0) _joinCode = _joinCode[..^1];
            _joinCode = Protocol.NormalizeRoomCode(_joinCode + typed);
        }
        if (Pressed(keys, Keys.Left) || Pressed(keys, Keys.Right))
        {
            var ids = Constants.Subjects.Select(s => s.Id).ToArray();
            var idx = Array.IndexOf(ids, _subject);
            idx = (idx + (Pressed(keys, Keys.Right) ? 1 : ids.Length - 1)) % ids.Length;
            _subject = ids[idx];
        }

        if (Clicked(mouse))
        {
            var p = mouse.Position;
            if (Hit(p, 516, 712, 240, 44)) StartSolo();
            else if (Hit(p, 772, 712, 200, 44)) CreateRoom();
            else if (Hit(p, 772, 788, 200, 44)) JoinRoom();
            else if (Hit(p, 516, 664, 280, 36)) _focus = TitleField.Name;
            else if (Hit(p, 516, 792, 220, 36)) _focus = TitleField.Join;
            else if (Hit(p, 816, 664, 240, 36)) CycleSubject();
        }
        if (Pressed(keys, Keys.Enter)) StartSolo();
    }

    private void UpdateLobby(KeyboardState keys, MouseState mouse)
    {
        if (_role == MultiplayerRole.Host && _lan?.Connected == true && Clicked(mouse) && Hit(mouse.Position, 700, 620, 200, 44))
        {
            _screen = Screen.Game;
        }
        if (_role == MultiplayerRole.Guest && _state != null) _screen = Screen.Game;
        if (Pressed(keys, Keys.Enter) && _role == MultiplayerRole.Host && _lan?.Connected == true) _screen = Screen.Game;
    }

    private void UpdateGame(float dt, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var state = _state;
        if (state == null) return;
        if (_menu.Open)
        {
            HandleMenuInput(state, keys, mouse, pad);
            if (_pausedByMenu) return;
        }
        var input = ReadPlayInput(keys, pad);
        var isHostSim = state.Role is MultiplayerRole.Solo or MultiplayerRole.Host;
        if (_menu.Open) return;

        if (state.Phase == GamePhase.Layout)
        {
            HandleLayoutInput(state, keys, mouse);
            if (InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Bell) || PadPressed(pad, Buttons.A)) RingBellOrReady();
        }
        else if (state.Phase == GamePhase.Period)
        {
            if (isHostSim)
            {
                var events = new List<SimSoundEvent>();
                Simulation.StepTeacherMovement(state, state.LocalSide, input, dt, events);
                if (state.Role == MultiplayerRole.Solo) _audio.PlayEvents(AiRival.StepAIRivalTeacher(state, dt, RoomSide.Right));
                else
                {
                    Simulation.StepTeacherMovement(state, RoomSide.Right, _remoteInput, dt, events);
                    _remoteInput.DashPressed = false;
                    _remoteInput.InteractPressed = false;
                    _remoteInput.PopQuizPressed = false;
                }
                _audio.PlayEvents(Simulation.StepPeriodSimulation(state, dt));
                _audio.PlayEvents(events);
                AfterPhaseChange(state);
            }
            else
            {
                _lan?.Send(new NetMessage
                {
                    Type = "input",
                    Side = state.LocalSide,
                    Up = input.Up,
                    Down = input.Down,
                    Left = input.Left,
                    Right = input.Right,
                    Dash = input.DashPressed,
                    Interact = input.InteractPressed,
                    PopQuiz = input.PopQuizPressed
                });
            }

            if (Clicked(mouse) && Hit(mouse.X, mouse.Y, ViewX, ViewY, ViewW, ViewH))
            {
                if (HudBlocksWorldClick(state, mouse.X, mouse.Y))
                {
                    HandleHudClick(state, mouse);
                }
                else
                {
                    var world = ScreenToWorld(mouse.X, mouse.Y);
                    var events = new List<SimSoundEvent>();
                    if (state.Role == MultiplayerRole.Guest)
                    {
                        _lan?.Send(new NetMessage { Type = "input", Side = state.LocalSide, Interact = true });
                    }
                    else
                    {
                        Simulation.PerformTeacherInteract(state, state.LocalSide, events, world);
                        _audio.PlayEvents(events);
                    }
                }
            }
        }
        else if (state.Phase == GamePhase.Rotation)
        {
            Simulation.StepRotationAnimation(state, dt);
            _rotationTimer -= dt;
            if (_rotationTimer <= 0 && isHostSim)
            {
                Simulation.AdvanceToNextPeriodLayout(state);
                if (state.Role == MultiplayerRole.Solo) AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);
                _lan?.Send(new NetMessage { Type = "advance_layout", Period = state.Period, Term = state.Term, Forecast = state.Forecast });
            }
        }
        else if (state.Phase == GamePhase.Exam)
        {
            Simulation.StepExamReveal(state, dt);
            HandleExamInput(state, keys, mouse, pad);
        }
        else if (state.Phase == GamePhase.Finale)
        {
            HandleFinaleInput(state, keys, mouse, pad);
        }

        if (isHostSim && state.Role == MultiplayerRole.Host)
        {
            _snapTimer += dt;
            if (_snapTimer >= 0.08f)
            {
                _snapTimer = 0;
                _lan?.Send(new NetMessage { Type = "snapshot", Payload = CompactSnapshot.Pack(state) });
            }
        }
    }

    private void AfterPhaseChange(GameState state)
    {
        if (state.Phase == GamePhase.Rotation)
        {
            _rotationTimer = 3.2f;
            _bellTimer = 1.1f;
            _lan?.Send(new NetMessage { Type = "rotation", Ripples = state.RotationRipples, Students = state.Students });
        }
        if (state.Phase == GamePhase.Exam && state.ExamSummary != null)
        {
            _lan?.Send(new NetMessage { Type = "exam", Summary = state.ExamSummary });
            if (state.Role == MultiplayerRole.Solo)
            {
                var card = AiRival.ChooseAIRivalUpgrade(state.ExamSummary.UpgradeOptions, state);
                Simulation.ApplyUpgradeToSide(state, RoomSide.Right, card);
            }
        }
    }

    private void HandleLayoutInput(GameState state, KeyboardState keys, MouseState mouse)
    {
        if (InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Rotate) && _selectedFurniture != null)
        {
            var side = state.LocalSide;
            state.Classrooms[side].Furniture = LayoutEngine.RotateFurnitureItem(state.Classrooms[side].Furniture, _selectedFurniture);
            _audio.Play("click");
            SendLayout(state);
        }

        HandleInventoryHotkeys(state, keys);
        if (HudBlocksWorldClick(state, mouse.X, mouse.Y))
        {
            HandleHudClick(state, mouse);
            return;
        }

        var local = ScreenToLocal(state, mouse.X, mouse.Y);
        if (local == null) return;
        var furniture = state.Classrooms[state.LocalSide].Furniture;
        var hit = furniture.FirstOrDefault(f => f.X == local.Value.X && f.Y == local.Value.Y);

        if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
        {
            if (_inventoryIndex != null)
            {
                var placed = LayoutEngine.PlaceFurnitureFromInventory(state.LocalSide, furniture, state.Classrooms[state.LocalSide].Inventory, _inventoryIndex.Value, local.Value.X, local.Value.Y);
                if (placed.PlacedId != null)
                {
                    state.Classrooms[state.LocalSide].Furniture = placed.Furniture;
                    state.Classrooms[state.LocalSide].Inventory = placed.Inventory;
                    _inventoryIndex = null;
                    _selectedFurniture = placed.PlacedId;
                    _audio.Play("place");
                    SendLayout(state);
                }
                return;
            }
            if (hit != null)
            {
                _selectedFurniture = hit.Id;
                _dragId = hit.Id;
                if (hit.Type == FurnitureType.Desk && _selectedStudent != null)
                {
                    state.Classrooms[state.LocalSide].Furniture = LayoutEngine.AssignOrSwapStudentSeat(furniture, hit.Id, _selectedStudent);
                    _selectedStudent = null;
                    SendLayout(state);
                }
                else if (hit.Type == FurnitureType.Desk && hit.AssignedStudentId != null)
                {
                    _selectedStudent = hit.AssignedStudentId;
                }
            }
            else _selectedFurniture = null;
        }

        if (_dragId != null && mouse.LeftButton == ButtonState.Pressed)
        {
            state.Classrooms[state.LocalSide].Furniture = LayoutEngine.MoveFurnitureItem(state.LocalSide, state.Classrooms[state.LocalSide].Furniture, _dragId, local.Value.X, local.Value.Y);
        }
        if (_dragId != null && mouse.LeftButton == ButtonState.Released && _prevMouse.LeftButton == ButtonState.Pressed)
        {
            _audio.Play("place", 0.4f);
            SendLayout(state);
            _dragId = null;
        }
    }

    private void HandleInventoryHotkeys(GameState state, KeyboardState keys)
    {
        var inv = state.Classrooms[state.LocalSide].Inventory;
        for (var i = 0; i < Math.Min(6, inv.Count); i++)
        {
            if (Pressed(keys, Keys.D1 + i) || Pressed(keys, Keys.NumPad1 + i)) _inventoryIndex = i;
        }
    }

    private bool HudBlocksWorldClick(GameState state, int x, int y)
    {
        if (_menu.Open) return true;
        if (HudLayout.RaceBanner().Contains(x, y) || HudLayout.ClockBox().Contains(x, y)) return true;
        if (HudLayout.GoldChip().Contains(x, y) || HudLayout.PrestigeChip().Contains(x, y)) return true;
        if (HudLayout.EnergyBar().Contains(x, y) || HudLayout.StressBar().Contains(x, y)) return true;
        if (HudLayout.EnergyIcon().Contains(x, y) || HudLayout.StressIcon().Contains(x, y)) return true;
        if (state.Phase == GamePhase.Layout)
        {
            var inv = state.Classrooms[state.LocalSide].Inventory.Count;
            if (HudLayout.LayoutToolbar(inv).Contains(x, y)) return true;
            if (inv > 0 && HudLayout.Hotbar(inv).Contains(x, y)) return true;
        }
        if (state.Phase == GamePhase.Period && HudLayout.Hotbar(4).Contains(x, y)) return true;
        if (state.Phase == GamePhase.Exam && HudLayout.ExamModal().Contains(x, y)) return true;
        if (state.Phase == GamePhase.Finale && HudLayout.FinaleModal().Contains(x, y)) return true;
        if (_dialogue.Visible && HudLayout.DialogueBox().Contains(x, y)) return true;
        if (TutorialVisible(state) && CurrentTutorialTip(state).Contains(x, y)) return true;
        return false;
    }

    private void HandleHudClick(GameState state, MouseState mouse)
    {
        if (!Clicked(mouse)) return;
        var x = mouse.X;
        var y = mouse.Y;
        if (_dialogue.Visible && HudLayout.DialogueBox().Contains(x, y))
        {
            _dialogue.Dismiss();
            return;
        }
        if (TutorialVisible(state) && CurrentTutorialTip(state).Contains(x, y))
        {
            _tutorialDismissedStep = state.TutorialStep;
            _audio.Play("click");
            return;
        }
        if (state.Phase != GamePhase.Layout) return;
        var invCount = state.Classrooms[state.LocalSide].Inventory.Count;
        if (HudLayout.RotateButton(invCount).Contains(x, y) && _selectedFurniture != null)
        {
            state.Classrooms[state.LocalSide].Furniture = LayoutEngine.RotateFurnitureItem(state.Classrooms[state.LocalSide].Furniture, _selectedFurniture);
            SendLayout(state);
            _audio.Play("click");
        }
        if (HudLayout.BellButton(invCount).Contains(x, y)) RingBellOrReady();
        var inv = state.Classrooms[state.LocalSide].Inventory;
        if (inv.Count == 0) return;
        var bar = HudLayout.Hotbar(inv.Count);
        for (var i = 0; i < inv.Count; i++)
        {
            if (HudLayout.HotbarSlotAt(bar, i).Contains(x, y)) _inventoryIndex = i;
        }
    }

    private void HandleMenuInput(GameState state, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        if (_menu.WaitingForBind)
        {
            var pressed = InputMap.FirstPressedKeyName(keys, _prevKeys);
            if (pressed != null && _menu.BindTarget != null && _settings.TryBind(_menu.BindTarget.Value, pressed))
            {
                _menu.WaitingForBind = false;
                _menu.BindTarget = null;
                _audio.Play("click");
            }
            return;
        }

        var left = Pressed(keys, Keys.Left) || PadPressed(pad, Buttons.DPadLeft);
        var right = Pressed(keys, Keys.Right) || PadPressed(pad, Buttons.DPadRight);
        if (PadPressed(pad, Buttons.LeftShoulder) || (left && _menu.Tab != MenuTab.Settings)) _menu.PrevTab();
        if (PadPressed(pad, Buttons.RightShoulder) || (right && _menu.Tab != MenuTab.Settings)) _menu.NextTab();
        if (_menu.Tab == MenuTab.Settings && left) AdjustSetting(-1);
        if (_menu.Tab == MenuTab.Settings && right) AdjustSetting(1);
        if (Pressed(keys, Keys.Up) || PadPressed(pad, Buttons.DPadUp) || PadPressed(pad, Buttons.LeftThumbstickUp))
            _menu.MoveFocus(-1, MenuItemCount(state));
        if (Pressed(keys, Keys.Down) || PadPressed(pad, Buttons.DPadDown) || PadPressed(pad, Buttons.LeftThumbstickDown))
            _menu.MoveFocus(1, MenuItemCount(state));
        if (Pressed(keys, Keys.Enter) || PadPressed(pad, Buttons.A)) ActivateMenuFocus(state);

        if (!Clicked(mouse)) return;
        for (var i = 0; i < GameMenuState.Tabs.Length; i++)
        {
            if (HudLayout.MenuTab(i).Contains(mouse.X, mouse.Y))
            {
                _menu.SelectTab(GameMenuState.Tabs[i]);
                _audio.Play("click");
                return;
            }
        }
        if (HudLayout.MenuClose().Contains(mouse.X, mouse.Y))
        {
            CloseMenu();
            return;
        }
        if (HudLayout.MenuQuit().Contains(mouse.X, mouse.Y))
        {
            ReturnToTitle();
            return;
        }
        if (_menu.Tab == MenuTab.Students)
        {
            var kids = state.Students.Where(s => s.RoomSide == state.LocalSide).ToList();
            var body = HudLayout.MenuBody();
            for (var i = 0; i < kids.Count; i++)
            {
                if (Hit(mouse.X, mouse.Y, body.X, body.Y + 36 + i * HudLayout.StudentRow, body.W, HudLayout.StudentRow - 2))
                {
                    _selectedStudent = kids[i].Id;
                    _menu.SetFocus(i, kids.Count);
                }
            }
        }
        if (_menu.Tab == MenuTab.Settings)
        {
            var body = HudLayout.MenuBody();
            var count = GameMenuState.SettingsItemCount;
            for (var i = 0; i < count; i++)
            {
                var column = i < 6 ? 0 : 1;
                var row = i < 6 ? i : i - 6;
                var x = body.X + column * (body.W / 2);
                if (Hit(mouse.X, mouse.Y, x, body.Y + 36 + row * 28, body.W / 2 - 8, 24))
                {
                    _menu.SetFocus(i, count);
                    ActivateMenuFocus(state);
                }
            }
        }
    }

    private int MenuItemCount(GameState state) => _menu.Tab switch
    {
        MenuTab.Students => state.Students.Count(s => s.RoomSide == state.LocalSide),
        MenuTab.Settings => GameMenuState.SettingsItemCount,
        MenuTab.Forecast => 1,
        MenuTab.Layout => 1,
        MenuTab.Upgrades => 1,
        MenuTab.Map => 1,
        MenuTab.Rival => 1,
        MenuTab.Help => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(_menu.Tab), _menu.Tab, null)
    };

    private void ActivateMenuFocus(GameState state)
    {
        if (_menu.Tab == MenuTab.Students)
        {
            var kids = state.Students.Where(s => s.RoomSide == state.LocalSide).ToList();
            if (_menu.FocusIndex >= 0 && _menu.FocusIndex < kids.Count) _selectedStudent = kids[_menu.FocusIndex].Id;
            return;
        }
        if (_menu.Tab != MenuTab.Settings) return;
        switch (_menu.FocusIndex)
        {
            case 0:
                _settings.NudgeVolume(0.1f);
                ApplySettings();
                break;
            case 1:
                ToggleMute();
                break;
            case 2:
                _settings.CycleScale(1);
                ApplySettings();
                break;
            case 3:
                _settings.Fullscreen = !_settings.Fullscreen;
                ApplySettings();
                break;
            case 4:
                _settings.Bindings = GameSettings.DefaultBindings();
                break;
            case 5:
                _settings.Save();
                break;
            default:
                var bindIndex = _menu.FocusIndex - 6;
                if (bindIndex >= 0 && bindIndex < GameSettings.BindableActions.Length)
                {
                    _menu.WaitingForBind = true;
                    _menu.BindTarget = GameSettings.BindableActions[bindIndex];
                }
                break;
        }
        _audio.Play("click");
    }

    private void AdjustSetting(int direction)
    {
        if (_menu.FocusIndex == 0) _settings.NudgeVolume(0.1f * direction);
        else if (_menu.FocusIndex == 2) _settings.CycleScale(direction);
        ApplySettings();
    }

    private void ApplySettings()
    {
        _settings.Clamp();
        _audio.SetVolume(_settings.Volume);
        _audio.SetMuted(_settings.Muted || _options.Mute);
        if (_options.CaptureDir != null) return;
        _viewScale = Math.Min(_settings.WindowScale, FitScaleToDisplay());
        _viewTransform = Matrix.CreateScale(_viewScale);
        _graphics.PreferredBackBufferWidth = Math.Max(1, (int)Math.Round(WindowW * _viewScale));
        _graphics.PreferredBackBufferHeight = Math.Max(1, (int)Math.Round(WindowH * _viewScale));
        _graphics.IsFullScreen = _settings.Fullscreen;
        try
        {
            _graphics.ApplyChanges();
        }
        catch (Exception)
        {
            _settings.Fullscreen = false;
            _graphics.IsFullScreen = false;
        }
    }

    private void HandleExamInput(GameState state, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        if (state.ExamSummary == null) return;
        var revealDone = state.ExamRevealCount >= state.ExamSummary.StudentResults.Count || state.ExamRevealTimer > 2.4f;
        if (!revealDone) return;

        if (Pressed(keys, Keys.R) && Simulation.TryRerollUpgrades(state, state.LocalSide))
        {
            _lan?.Send(new NetMessage { Type = "reroll", Side = state.LocalSide });
            _audio.Play("click");
        }
        if (Pressed(keys, Keys.G) && Simulation.TryBuyGadget(state, state.LocalSide))
        {
            _lan?.Send(new NetMessage { Type = "gadget", Side = state.LocalSide });
            _audio.Play("click");
        }

        if (PadPressed(pad, Buttons.A) && state.ExamSummary.UpgradeOptions.Count > 0 && state.SelectedUpgradeBySide[state.LocalSide] == null)
        {
            var card = state.ExamSummary.UpgradeOptions[0];
            Simulation.ApplyUpgradeToSide(state, state.LocalSide, card);
            _lan?.Send(new NetMessage { Type = "upgrade", Side = state.LocalSide, CardId = card.Id });
        }

        if (!Clicked(mouse)) return;
        for (var i = 0; i < state.ExamSummary.UpgradeOptions.Count; i++)
        {
            if (HudLayout.ExamCard(i).Contains(mouse.X, mouse.Y))
            {
                var card = state.ExamSummary.UpgradeOptions[i];
                Simulation.ApplyUpgradeToSide(state, state.LocalSide, card);
                _lan?.Send(new NetMessage { Type = "upgrade", Side = state.LocalSide, CardId = card.Id });
                _audio.Play("click");
            }
        }
        if (HudLayout.ExamReroll().Contains(mouse.X, mouse.Y) && Simulation.TryRerollUpgrades(state, state.LocalSide))
        {
            _lan?.Send(new NetMessage { Type = "reroll", Side = state.LocalSide });
            _audio.Play("click");
        }
        if (HudLayout.ExamGadget().Contains(mouse.X, mouse.Y) && Simulation.TryBuyGadget(state, state.LocalSide))
        {
            _lan?.Send(new NetMessage { Type = "gadget", Side = state.LocalSide });
            _audio.Play("click");
        }
        if (HudLayout.ExamNext().Contains(mouse.X, mouse.Y) && state.SelectedUpgradeBySide[state.LocalSide] != null)
        {
            Simulation.StartNextTerm(state);
            if (state.Role == MultiplayerRole.Solo && state.Phase == GamePhase.Layout) AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);
            _lan?.Send(new NetMessage { Type = "next_term", Term = state.Term });
        }
    }

    private void HandleFinaleInput(GameState state, KeyboardState keys, MouseState mouse, GamePadState pad)
    {
        var start = Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space) || PadPressed(pad, Buttons.A) ||
                    (Clicked(mouse) && HudLayout.FinaleNext().Contains(mouse.X, mouse.Y));
        if (!start) return;
        Simulation.StartNextYear(state);
        if (state.Role == MultiplayerRole.Solo) AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);
        _lan?.Send(new NetMessage { Type = "next_year", Term = state.Year });
        _audio.Play("fanfare");
    }

    private void StartSolo()
    {
        _role = MultiplayerRole.Solo;
        _roomCode = null;
        _state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = string.IsNullOrWhiteSpace(_playerName) ? "Ms. Harper" : _playerName,
            PlayerSubject = _subject,
            ConnectionMode = ConnectionMode.Solo,
            Role = MultiplayerRole.Solo,
            PeriodDuration = _options.PeriodSeconds
        });
        AiRival.OptimizeAIRivalLayout(_state, RoomSide.Right);
        _screen = Screen.Game;
        _camReady = false;
        _camPhase = null;
        _menu.Close();
        _pausedByMenu = false;
        _audio.Play("bell");
        _bellTimer = 1.1f;
    }

    private void CreateRoom()
    {
        _roomCode = Protocol.GenerateRoomCode();
        _role = MultiplayerRole.Host;
        _state = Engine.CreateInitialGameState(new CreateGameOptions
        {
            PlayerName = _playerName,
            PlayerSubject = _subject,
            ConnectionMode = ConnectionMode.Lan,
            Role = MultiplayerRole.Host,
            RoomCode = _roomCode,
            PeriodDuration = _options.PeriodSeconds
        });
        _state.Teachers[RoomSide.Right].IsAI = false;
        _state.Teachers[RoomSide.Right].Name = "Waiting...";
        _state.PartnerConnected = false;
        _lan?.Dispose();
        _lan = new LanLink(true, _roomCode);
        _lan.Start();
        _screen = Screen.Lobby;
        _lan.Send(new NetMessage { Type = "hello", Role = "host", Name = _playerName, Subject = _subject });
    }

    private void JoinRoom()
    {
        var code = Protocol.NormalizeRoomCode(_joinCode);
        if (!Protocol.IsValidRoomCode(code)) return;
        _roomCode = code;
        _role = MultiplayerRole.Guest;
        _lan?.Dispose();
        _lan = new LanLink(false, code);
        _lan.Start();
        _screen = Screen.Lobby;
        _lan.Send(new NetMessage { Type = "hello", Role = "guest", Name = _playerName, Subject = _subject });
    }

    private void RingBellOrReady()
    {
        var state = _state;
        if (state == null || state.Phase != GamePhase.Layout) return;
        if (state.Role == MultiplayerRole.Solo)
        {
            AiRival.OptimizeAIRivalLayout(state, RoomSide.Right);
            Simulation.ResetPositionsForPeriodStart(state);
            _audio.Play("bell");
            _bellTimer = 1.1f;
            return;
        }
        state.Teachers[state.LocalSide].Ready = true;
        SendLayout(state);
        _lan?.Send(new NetMessage { Type = "ready", Side = state.LocalSide, Ready = true });
        if (state.Role == MultiplayerRole.Host && state.Teachers[RoomSide.Left].Ready && state.Teachers[RoomSide.Right].Ready)
        {
            Simulation.ResetPositionsForPeriodStart(state);
            _audio.Play("bell");
            _lan?.Send(new NetMessage { Type = "start_period", Period = state.Period, Term = state.Term, Forecast = state.Forecast });
        }
    }

    private void SendLayout(GameState state)
    {
        if (state.Role == MultiplayerRole.Solo) return;
        _lan?.Send(new NetMessage
        {
            Type = "layout",
            Side = state.LocalSide,
            Furniture = state.Classrooms[state.LocalSide].Furniture,
            Inventory = state.Classrooms[state.LocalSide].Inventory
        });
    }

    private void PumpNetwork()
    {
        if (_lan == null) return;
        foreach (var msg in _lan.Drain()) HandleNet(msg);
        if (_state != null) _state.PartnerConnected = _lan.Connected;
        if (_role == MultiplayerRole.Guest && _lan.Connected && _screen == Screen.Lobby && _state == null)
        {
            _lan.Send(new NetMessage { Type = "hello", Role = "guest", Name = _playerName, Subject = _subject });
        }
    }

    private void HandleNet(NetMessage msg)
    {
        switch (msg.Type)
        {
            case "hello":
                if (_role == MultiplayerRole.Host && _state != null)
                {
                    _state.Teachers[RoomSide.Right].Name = msg.Name ?? "Partner";
                    _state.Teachers[RoomSide.Right].Subject = msg.Subject ?? SubjectId.Science;
                    _state.Teachers[RoomSide.Right].IsAI = false;
                    _state.PartnerConnected = true;
                    _lan?.Send(new NetMessage { Type = "welcome", HostName = _state.Teachers[RoomSide.Left].Name, HostSubject = _state.Teachers[RoomSide.Left].Subject, PeriodDuration = _state.PeriodDuration });
                    _lan?.Send(new NetMessage { Type = "snapshot", Payload = CompactSnapshot.Pack(_state) });
                    _screen = Screen.Game;
                }
                break;
            case "welcome":
                if (_role == MultiplayerRole.Guest)
                {
                    _state = Engine.CreateInitialGameState(new CreateGameOptions
                    {
                        PlayerName = _playerName,
                        PlayerSubject = _subject,
                        RivalName = msg.HostName,
                        RivalSubject = msg.HostSubject,
                        ConnectionMode = ConnectionMode.Lan,
                        Role = MultiplayerRole.Guest,
                        RoomCode = _roomCode,
                        PeriodDuration = msg.PeriodDuration ?? _options.PeriodSeconds
                    });
                    _state.PartnerConnected = true;
                    _screen = Screen.Game;
                }
                break;
            case "ready":
                if (_state != null && msg.Side != null)
                {
                    _state.Teachers[msg.Side.Value].Ready = msg.Ready ?? false;
                    if (_role == MultiplayerRole.Host && _state.Phase == GamePhase.Layout && _state.Teachers[RoomSide.Left].Ready && _state.Teachers[RoomSide.Right].Ready)
                    {
                        Simulation.ResetPositionsForPeriodStart(_state);
                        _lan?.Send(new NetMessage { Type = "start_period", Period = _state.Period, Term = _state.Term, Forecast = _state.Forecast });
                    }
                }
                break;
            case "layout":
                if (_state != null && msg.Side != null && msg.Furniture != null && msg.Inventory != null)
                {
                    _state.Classrooms[msg.Side.Value].Furniture = msg.Furniture;
                    _state.Classrooms[msg.Side.Value].Inventory = msg.Inventory;
                }
                break;
            case "start_period":
                if (_state != null && _role == MultiplayerRole.Guest)
                {
                    Simulation.ResetPositionsForPeriodStart(_state);
                    _audio.Play("bell");
                }
                break;
            case "input":
                if (_role == MultiplayerRole.Host)
                {
                    _remoteInput = new InputState
                    {
                        Up = msg.Up ?? false,
                        Down = msg.Down ?? false,
                        Left = msg.Left ?? false,
                        Right = msg.Right ?? false,
                        DashPressed = msg.Dash ?? false,
                        InteractPressed = msg.Interact ?? false,
                        PopQuizPressed = msg.PopQuiz ?? false
                    };
                }
                break;
            case "snapshot":
                if (_state != null && _role == MultiplayerRole.Guest && msg.Payload != null) msg.Payload.Apply(_state);
                break;
            case "rotation":
                if (_state != null && _role == MultiplayerRole.Guest)
                {
                    _state.RotationRipples = msg.Ripples ?? [];
                    if (msg.Students != null) _state.Students = msg.Students;
                    _state.Phase = GamePhase.Rotation;
                    _rotationTimer = 3.2f;
                }
                break;
            case "advance_layout":
                if (_state != null && _role == MultiplayerRole.Guest)
                {
                    _state.Period = msg.Period ?? _state.Period;
                    _state.Term = msg.Term ?? _state.Term;
                    if (msg.Forecast != null) _state.Forecast = msg.Forecast;
                    _state.Phase = GamePhase.Layout;
                }
                break;
            case "exam":
                if (_state != null && _role == MultiplayerRole.Guest && msg.Summary != null)
                {
                    _state.ExamSummary = msg.Summary;
                    _state.Phase = GamePhase.Exam;
                    _audio.Play("fanfare");
                }
                break;
            case "upgrade":
                if (_state?.ExamSummary != null && msg.Side != null && msg.CardId != null)
                {
                    var card = _state.ExamSummary.UpgradeOptions.FirstOrDefault(c => c.Id == msg.CardId)
                               ?? Constants.UpgradePool.FirstOrDefault(c => c.Id == msg.CardId);
                    if (card != null) Simulation.ApplyUpgradeToSide(_state, msg.Side.Value, card);
                }
                break;
            case "reroll":
                if (_state != null && msg.Side != null) Simulation.TryRerollUpgrades(_state, msg.Side.Value);
                break;
            case "gadget":
                if (_state != null && msg.Side != null) Simulation.TryBuyGadget(_state, msg.Side.Value);
                break;
            case "next_term":
                if (_state != null && _role == MultiplayerRole.Guest) Simulation.StartNextTerm(_state);
                break;
            case "next_year":
                if (_state != null && _role == MultiplayerRole.Guest) Simulation.StartNextYear(_state);
                break;
            default:
                break;
        }
    }

    private void DrawTitle()
    {
        DrawScaled(_art.Title, new Rectangle(0, 0, WindowW, WindowH), Color.White);
        DrawTitleStudents();

        const string logo = "School Rush";
        var logoScale = 6;
        var logoW = logo.Length * 7 * logoScale;
        var logoX = (WindowW - logoW) / 2;
        DrawText(logo, logoX + 6, 22, logoScale, new Color(42, 24, 16) * 0.55f);
        DrawText(logo, logoX, 16, logoScale, new Color(255, 246, 228), outline: true);

        // wooden menu sits below the school so the door and path stay visible
        Fill(468, 548, 664, 384, new Color(90, 50, 24));
        Fill(476, 556, 648, 368, new Color(181, 106, 52));
        Fill(488, 568, 624, 344, new Color(246, 230, 196));
        Stroke(468, 548, 664, 384, new Color(42, 24, 16));
        Stroke(488, 568, 624, 344, new Color(120, 72, 40));

        DrawText("Run your classroom and race your rival", 516, 584, 2, Ink);
        DrawText("for Teacher of the Term.", 516, 608, 2, Ink);
        DrawText("Teacher name", 516, 640, 2, Ink);
        Fill(516, 664, 280, 36, Color.White);
        Stroke(516, 664, 280, 36, _focus == TitleField.Name ? new Color(47, 138, 82) : Ink);
        DrawText(_playerName + (_focus == TitleField.Name ? "_" : ""), 528, 672, 2, Ink);
        DrawText("Subject  " + Constants.Subjects.First(s => s.Id == _subject).Label, 816, 672, 2, Ink);
        Button(516, 712, 240, 44, "Solo vs AI Rival", true);
        Button(772, 712, 200, 44, "Create Room", false);
        DrawText("Join with 4-letter code", 516, 768, 2, Ink);
        Fill(516, 792, 220, 36, Color.White);
        Stroke(516, 792, 220, 36, _focus == TitleField.Join ? new Color(47, 138, 82) : Ink);
        DrawText(_joinCode + (_focus == TitleField.Join ? "_" : ""), 528, 800, 2, Ink);
        Button(772, 788, 200, 44, "Join Room", false);
        DrawText("LAN rooms: host shares a 4-letter code.", 516, 840, 2, Ink);
        const string help = "Esc menu   WASD   Shift   Space   Q quiz";
        DrawText(help, (WindowW - help.Length * 7 * 2) / 2, 864, 2, Ink);
        DrawText("Same Wi-Fi or this PC.", 516, 888, 1, Ink);

        if (_screen == Screen.Lobby)
        {
            Fill(500, 500, 600, 220, new Color(246, 230, 196));
            Stroke(500, 500, 600, 220, Ink);
            DrawText(_role == MultiplayerRole.Host ? "Room ready" : "Joining room", 560, 520, 3, Ink);
            if (_roomCode != null) DrawText("Share this code: " + _roomCode, 560, 560, 2, Ink);
            DrawText(_lan?.Status ?? "", 560, 590, 2, Ink);
            if (_role == MultiplayerRole.Host) Button(700, 630, 200, 44, "Enter School", _lan?.Connected == true);
        }
    }

    private void DrawTitleStudents()
    {
        // Stand the kids on the lawn in front of the school, clear of the trunks and the menu.
        DrawTitleStudent(0, 72, 628, 0);
        DrawTitleStudent(2, 168, 656, 1);
        DrawTitleStudent(5, 1368, 628, 2);
        DrawTitleStudent(8, 1464, 656, 3);
    }

    private void DrawTitleStudent(int row, int x, int y, int bobSeed)
    {
        var bob = ((int)(_time * 2f) + bobSeed) % 2;
        var blink = ((int)(_time * 1.4f) + bobSeed) % 7 == 0;
        var breath = ((int)(_time * 2f) + bobSeed) % 2;
        var frame = blink ? 6 : breath;
        var src = new Rectangle((2 * 7 + frame) * 16, row * 32, 16, 32);
        var dest = new Rectangle(x, y + bob * 2, 64, 128);
        Fill(x + 4, y + 114, 56, 16, new Color(18, 28, 12) * 0.62f);
        Fill(x + 12, y + 118, 40, 10, new Color(12, 20, 8) * 0.45f);
        _batch.Draw(_art.Characters, dest, src, Color.White);
    }

    private void DrawPlay()
    {
        var state = _state;
        if (state == null || _worldTarget == null) return;
        GraphicsDevice.SetRenderTarget(_worldTarget);
        GraphicsDevice.Clear(new Color(74, 44, 24));
        _batch.End();
        BeginSprites(applyViewScale: false);
        DrawWorld(state);
        _batch.End();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(new Color(62, 36, 20));
        BeginSprites(applyViewScale: true);

        Fill(0, 0, WindowW, WindowH, new Color(42, 28, 18));

        var rainy = state.Forecast.Id == ForecastId.RainyMorning;
        // Keep the indoor floor warm. Rain is drawn only in the window glass.
        var tint = rainy ? new Color(236, 226, 210) : new Color(255, 236, 206);
        var srcW = Math.Min(Constants.LogicalWidth, Math.Max(1, ViewW / Zoom));
        var srcH = Math.Min(Constants.LogicalHeight, Math.Max(1, ViewH / Zoom));
        var srcX = Math.Clamp((int)MathF.Round(_camX), 0, Math.Max(0, Constants.LogicalWidth - srcW));
        var srcY = Math.Clamp((int)MathF.Round(_camY), 0, Math.Max(0, Constants.LogicalHeight - srcH));
        var src = new Rectangle(srcX, srcY, srcW, srcH);
        _batch.Draw(_worldTarget, new Rectangle(ViewX, ViewY, ViewW, ViewH), src, tint);
        DrawAdditiveGlow(state, rainy);
        DrawViewportLighting(state, rainy);
        var mouse = MapMouse(Mouse.GetState());
        var tips = TooltipTargets(state, mouse.X, mouse.Y);
        var tutorialOn = TutorialVisible(state) && !_menu.Open;
        var anchor = tutorialOn ? TutorialAnchorScreen(state) : (X: 0, Y: 0);
        _hud.DrawWorldChrome(state, _settings, _dialogue, _worldTarget, mouse.X, mouse.Y, tips.Student, tips.Furniture, _inventoryIndex, _audio.Muted, _menu.Open, tutorialOn, anchor.X, anchor.Y);
        if (_menu.Open) _hud.DrawMenu(state, _menu, _settings, _worldTarget, mouse.X, mouse.Y, _selectedStudent);
    }

    private void DrawWorld(GameState state)
    {
        for (var y = 0; y < Constants.WorldRows; y++)
        {
            for (var x = 0; x < Constants.WorldCols; x++)
            {
                var dest = new Rectangle(x * 16, y * 16, 16, 16);
                var inHall = x >= Constants.Hallway.MinX && x <= Constants.Hallway.MaxX && y >= Constants.Hallway.MinY && y <= Constants.Hallway.MaxY;
                var sideMargin = x == 0 || x == Constants.WorldCols - 1;
                if (y <= 1) BlitTile(6, dest);
                else if (y == 2 || sideMargin) BlitTile(7, dest);
                else if (inHall) BlitTile(4 + ((x + y) & 1), dest);
                else BlitTile(y % 5 == 0 ? 1 + (x % 3) : (x + y) % 4, dest);
            }
        }

        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var origin = Constants.RoomOrigins[side];
            foreach (var lx in new[] { 1, 5 })
                DrawClassroomWindow(origin.X + lx, state.Forecast.Id == ForecastId.RainyMorning);
            BlitTile(9, new Rectangle((origin.X + 3) * 16, 10, 16, 16));
            BlitTile(side == RoomSide.Left ? 10 : 11, new Rectangle(origin.X * 16, 18, 16, 16));
            BlitTile(12, new Rectangle((origin.X + 7) * 16, 18, 16, 16));
            BlitTile(13, new Rectangle((origin.X + 4) * 16, 0, 16, 16));
            // baseboard and wall shadow where the back wall meets the floor
            var wallX = side == RoomSide.Left ? 0 : origin.X * 16;
            var wallW = Constants.RoomCols * 16 + 16;
            Fill(wallX, 44, wallW, 4, new Color(120, 72, 36));
            Fill(wallX, 48, wallW, 3, new Color(72, 40, 20));
            Fill(origin.X * 16, 51, Constants.RoomCols * 16, 12, new Color(42, 24, 16) * 0.28f);
            Fill(origin.X * 16, 63, Constants.RoomCols * 16, 6, new Color(42, 24, 16) * 0.12f);
            DrawSideWall(side);
            Blit(_art.Tiles, new Rectangle(14 * 16, 0, 32, 16), new Rectangle((origin.X + 2) * 16, (origin.Y + 4) * 16, 32, 16), Color.White);
            Blit(_art.Tiles, new Rectangle(14 * 16, 0, 32, 16), new Rectangle((origin.X + 4) * 16, (origin.Y + 5) * 16, 32, 16), Color.White);
            Blit(_art.Props, new Rectangle(64, 32, 32, 24), new Rectangle((origin.X + 3) * 16 + 6, 36, 20, 16), Color.White);
            Blit(_art.Props, new Rectangle(32, 32, 16, 24), new Rectangle((origin.X + 1) * 16 + 3, 40, 11, 16), Color.White);
            Blit(_art.Props, new Rectangle(48, 32, 16, 24), new Rectangle((origin.X + 6) * 16 + 3, 40, 11, 16), Color.White);
            Blit(_art.Props, new Rectangle(0, 64, 32, 24), new Rectangle((origin.X + 5) * 16 + 5, 44, 22, 16), Color.White);
            DrawCornerDressing(state, side);
        }

        for (var i = 0; i < 8; i++)
        {
            var col = i % 2 == 0 ? Constants.Hallway.MinX : Constants.Hallway.MaxX;
            var ly = (Constants.Hallway.MinY + i / 2 * 3) * 16 - 8;
            Blit(_art.Props, new Rectangle((i % 4) * 16, 0, 16, 24), new Rectangle(col * 16, ly, 16, 24), Color.White);
        }
        Blit(_art.Props, new Rectangle(64, 0, 16, 32), new Rectangle(9 * 16, 6 * 16, 16, 32), Color.White);
        Blit(_art.Props, new Rectangle(64, 0, 16, 32), new Rectangle(14 * 16, 6 * 16, 16, 32), Color.White);
        Fill(Constants.Hallway.MinX * 16, 44, 4 * 16, 4, new Color(120, 72, 36));
        Fill(Constants.Hallway.MinX * 16, 48, 4 * 16, 3, new Color(72, 40, 20));
        Fill(Constants.Hallway.MinX * 16, 51, 4 * 16, 10, new Color(42, 24, 16) * 0.22f);
        Blit(_art.Props, new Rectangle(96, 32, 16, 32), new Rectangle(10 * 16, 0, 16, 32), Color.White);
        Blit(_art.Props, new Rectangle(96, 32, 16, 32), new Rectangle(13 * 16, 0, 16, 32), Color.White);
        Blit(_art.Props, new Rectangle(0, 32, 32, 24), new Rectangle(11 * 16 + 4, 32, 24, 18), Color.White);
        Blit(_art.Props, new Rectangle(96, 0, 16, 24), new Rectangle(12 * 16, 52, 16, 24), Color.White);
        Blit(_art.Props, new Rectangle(64, 64, 16, 16), new Rectangle(11 * 16, 8, 16, 16), Color.White);
        Blit(_art.Props, new Rectangle(64, 64, 16, 16), new Rectangle(12 * 16, 8, 16, 16), Color.White);
        // Hallway floor plants are added to the y-sorted draw list below.
        var swing = _bellTimer > 0 ? (int)MathF.Round(MathF.Sin(_time * 16)) : 0;
        Blit(_art.Props, new Rectangle(80, 0, 16, 16), new Rectangle((int)(Constants.Hallway.CenterX * 16) - 8 + swing, 32, 16, 16), Color.White);

        if (state.Phase == GamePhase.Layout)
        {
            foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
            {
                var analysis = LayoutEngine.AnalyzeClassroomLayout(side, state.Classrooms[side].Furniture, state.Students.Where(s => s.RoomSide == side).ToList(), state.Forecast);
                foreach (var t in analysis.WhiteboardConeTiles)
                {
                    var w = Constants.LocalToWorld(side, t.X, t.Y);
                    Fill(w.X * 16, w.Y * 16, 16, 16, new Color(90, 180, 120) * 0.18f);
                }
                foreach (var link in analysis.SynergyLinks) DrawLink(side, link.From, link.To, new Color(62, 207, 122));
                var pulse = (MathF.Sin(_time * 4) + 1) / 2;
                foreach (var link in analysis.DistractionLinks) DrawLink(side, link.From, link.To, new Color(239, 90, 74) * (0.55f + pulse * 0.45f));
            }
        }

        if (state.Phase == GamePhase.Exam && state.ExamSummary != null)
        {
            foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
            {
                foreach (var tile in state.ExamSummary.Heatmaps[side])
                {
                    var w = Constants.LocalToWorld(side, tile.X, tile.Y);
                    Fill(w.X * 16, w.Y * 16, 16, 16, new Color(220, 36, 28) * 0.7f);
                }
            }
        }

        var draws = new List<(float Y, Action Draw)>();
        foreach (var plant in new[] { (11, 14), (12, 14), (11, 10), (12, 10) })
        {
            var px = plant.Item1;
            var py = plant.Item2;
            draws.Add((py + 0.85f, () => Blit(_art.Furniture, new Rectangle(0, 3 * 24, 16, 24), new Rectangle(px * 16, py * 16 - 8, 16, 24), Color.White)));
        }
        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            foreach (var item in state.Classrooms[side].Furniture)
            {
                var captured = item;
                var capturedSide = side;
                draws.Add((Constants.LocalToWorld(side, item.X, item.Y).Y + 0.9f, () => DrawFurniture(capturedSide, captured, captured.Id == _selectedFurniture)));
            }
        }
        foreach (var stu in state.Students)
        {
            var captured = stu;
            var pose = StudentDrawPose(state, stu);
            var sortY = pose.Seated ? pose.Y + 0.55f : pose.Y;
            draws.Add((sortY, () => DrawPerson(captured, pose.X, pose.Y, pose.Seated)));
        }
        foreach (var teacher in state.Teachers.Values)
        {
            var captured = teacher;
            draws.Add((teacher.WorldY + 0.05f, () => DrawTeacher(captured)));
        }
        draws.Sort((a, b) => a.Y.CompareTo(b.Y));
        foreach (var d in draws) d.Draw();

        DrawStudentNames(state);

        foreach (var plane in state.Airplanes)
        {
            Fill((int)(plane.X * 16) - 2, (int)(plane.Y * 16) - 1, 5, 3, Color.White);
        }
        foreach (var puff in state.DustPuffs)
        {
            var a = 1f - puff.Age / puff.Duration;
            Fill((int)(puff.WorldX * 16) - 2, (int)(puff.WorldY * 16), 4, 3, new Color(210, 190, 150) * a);
        }
        if (state.Phase != GamePhase.Exam) DrawFloaters(state);

        for (var i = 0; i < 36; i++)
        {
            var x = (i * 47 + (int)(_time * 8 + i * 3)) % Constants.LogicalWidth;
            var y = ((i * 29 + (int)(_time * 5 + i)) % (Constants.LogicalHeight - 20)) + 16;
            Fill(x, y, 1, 1, new Color(255, 236, 180) * 0.55f);
        }
        Fill(0, 0, Constants.LogicalWidth, Constants.LogicalHeight, new Color(255, 196, 96) * 0.05f);
        if (state.Phase == GamePhase.Exam)
        {
            for (var i = 0; i < 30; i++)
            {
                var x = (i * 29 + (int)(_time * 40)) % Constants.LogicalWidth;
                var y = ((int)(_time * 28) + i * 17) % Constants.LogicalHeight;
                Fill(x, y, 2, 2, i % 2 == 0 ? new Color(240, 200, 90) : new Color(196, 80, 64));
            }
        }
    }

    private void DrawFurniture(RoomSide side, FurnitureItem item, bool selected)
    {
        var w = Constants.LocalToWorld(side, item.X, item.Y);
        var row = item.Type switch
        {
            FurnitureType.Desk => 0,
            FurnitureType.Whiteboard => 1,
            FurnitureType.Bookshelf => 2,
            FurnitureType.Plant => 3,
            FurnitureType.Espresso => 4,
            FurnitureType.Fan => 5,
            FurnitureType.Divider => 6,
            FurnitureType.Bench => 7,
            _ => throw new ArgumentOutOfRangeException(nameof(item.Type), item.Type, null)
        };
        var col = item.Facing switch
        {
            Direction.N => 0,
            Direction.E => 1,
            Direction.S => 2,
            Direction.W => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(item.Facing), item.Facing, null)
        };
        var dest = new Rectangle(w.X * 16, w.Y * 16 - 8, 16, 24);
        if (selected) Fill(dest.X, dest.Y, dest.Width, dest.Height, new Color(255, 230, 120) * 0.25f);
        Blit(_art.Furniture, new Rectangle(col * 16, row * 24, 16, 24), dest, Color.White);
    }

    private static (float X, float Y, bool Seated) StudentDrawPose(GameState state, StudentState stu)
    {
        // During a live period a seated student stays on the desk. Walking is only drawn while Seated is false.
        if (state.Phase is GamePhase.Layout or GamePhase.Exam || (state.Phase == GamePhase.Period && stu.Seated) || stu.Seated)
        {
            var desk = state.Classrooms[stu.RoomSide].Furniture.FirstOrDefault(f =>
                f.Type == FurnitureType.Desk && (f.AssignedStudentId == stu.Id || f.Id == stu.DeskId));
            if (desk != null)
            {
                var w = Constants.LocalToWorld(stu.RoomSide, desk.X, desk.Y);
                return (w.X + 0.5f, w.Y + 0.55f, true);
            }
        }
        return (stu.WorldX, stu.WorldY, stu.Seated);
    }

    private void DrawPerson(StudentState stu, float worldX, float worldY, bool seated)
    {
        var row = Constants.StudentRoster.Select((s, i) => (s, i)).First(t => t.s.Id == stu.Id).i;
        DrawActor(row, seated ? Direction.N : stu.Facing, stu.WalkPhase, seated, worldX, worldY, stu.Emote);
        if (stu.Emote != StudentEmote.None && _state?.Phase is GamePhase.Period or GamePhase.Rotation)
        {
            var mark = stu.Emote switch
            {
                StudentEmote.HandRaised => "!",
                StudentEmote.Sleeping => "z",
                StudentEmote.Chatting => "...",
                StudentEmote.Clown => "*",
                StudentEmote.Stressed => "!!",
                StudentEmote.Calm => "+",
                StudentEmote.Mastery => "+",
                StudentEmote.None => "",
                _ => throw new ArgumentOutOfRangeException(nameof(stu.Emote), stu.Emote, null)
            };
            var bubbleW = Math.Max(12, mark.Length * 7 + 6);
            var bx = (int)(worldX * 16) - bubbleW / 2;
            var by = (int)(worldY * 16) - (seated ? 54 : 46);
            Fill(bx, by, bubbleW, 12, new Color(255, 246, 228));
            Stroke(bx, by, bubbleW, 12, new Color(42, 24, 16));
            Fill(bx + bubbleW / 2 - 1, by + 12, 3, 3, new Color(255, 246, 228));
            DrawText(mark, bx + 3, by + 1, 1, Ink);
        }
    }

    private void DrawStudentNames(GameState state)
    {
        var mouse = MapMouse(Mouse.GetState());
        var hover = Hit(mouse.X, mouse.Y, ViewX, ViewY, ViewW, ViewH) && !_menu.Open ? ScreenToWorld(mouse.X, mouse.Y) : ((float X, float Y)?)null;
        foreach (var stu in state.Students)
        {
            var pose = StudentDrawPose(state, stu);
            var show = _selectedStudent == stu.Id;
            if (!show && hover != null)
            {
                var dx = hover.Value.X - pose.X;
                var dy = hover.Value.Y - pose.Y;
                show = dx * dx + dy * dy < 0.7f;
            }
            if (show) DrawStudentName(stu, pose.X, pose.Y, pose.Seated);
        }
    }

    private void DrawStudentName(StudentState stu, float worldX, float worldY, bool seated)
    {
        var label = stu.Name;
        var width = label.Length * 7;
        var x = (int)(worldX * 16) - width / 2;
        var y = (int)(worldY * 16) - (seated ? 56 : 42);
        Fill(x - 3, y - 2, width + 6, 13, new Color(246, 230, 196));
        Stroke(x - 3, y - 2, width + 6, 13, new Color(90, 50, 24));
        DrawText(label, x, y, 1, _selectedStudent == stu.Id ? new Color(47, 138, 82) : Ink);
    }

    private void DrawFloaters(GameState state)
    {
        var chosen = new List<FloatingEffect>();
        foreach (var fx in state.Effects)
        {
            var owner = NearestStudent(state, fx.WorldX, fx.WorldY);
            var key = owner?.Id ?? $"spot:{(int)fx.WorldX}:{(int)fx.WorldY}";
            var existing = chosen.FindIndex(other =>
            {
                var otherOwner = NearestStudent(state, other.WorldX, other.WorldY);
                var otherKey = otherOwner?.Id ?? $"spot:{(int)other.WorldX}:{(int)other.WorldY}";
                return otherKey == key;
            });
            if (existing < 0) chosen.Add(fx);
            else if (fx.Age < chosen[existing].Age) chosen[existing] = fx;
        }

        foreach (var fx in chosen)
        {
            var text = ShortFloater(fx.Text);
            var fade = Math.Clamp(1f - fx.Age / Math.Max(0.2f, fx.Duration), 0f, 1f);
            var x = (int)(fx.WorldX * 16) - text.Length * 3;
            var y = (int)((fx.WorldY - 0.35f - fx.Age * 0.55f) * 16);
            var color = ParseColor(fx.Color) * fade;
            DrawText(text, x, y, 1, color, outline: true);
        }
    }

    private static StudentState? NearestStudent(GameState state, float x, float y)
    {
        StudentState? best = null;
        var bestDist = 1.3f;
        foreach (var stu in state.Students)
        {
            var dx = stu.WorldX - x;
            var dy = stu.WorldY - y;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = stu;
            }
        }
        return best;
    }

    private static string ShortFloater(string text) => text switch
    {
        "+3.5 Encouraged" => "+3",
        "+12 Mastery" => "+12",
        "Wide Awake!" => "Awake",
        "Shh! Focused" => "Focus",
        "Bonk! +Stress" => "Bonk",
        "+14 Quiz!" => "+14",
        "Confiscated!" => "Got it",
        "Board Lecture!" => "Lecture",
        _ => text.Contains("Board", StringComparison.Ordinal) ? text.Split(' ')[0] : Trim(text, 8)
    };

    private void DrawSideWall(RoomSide side)
    {
        var origin = Constants.RoomOrigins[side];
        var floorTop = 48;
        var wallH = Constants.LogicalHeight - floorTop;
        if (side == RoomSide.Left)
        {
            Fill(13, 32, 3, Constants.LogicalHeight - 32, new Color(220, 162, 90));
            Fill(16, floorTop, 3, wallH, new Color(120, 72, 36));
            Fill(19, floorTop, 2, wallH, new Color(72, 40, 20));
            Fill(21, floorTop, 4, wallH, new Color(42, 24, 16) * 0.18f);
        }
        else
        {
            var wallRight = (origin.X + Constants.RoomCols) * 16;
            Fill(wallRight, 32, 3, Constants.LogicalHeight - 32, new Color(220, 162, 90));
            Fill(wallRight - 3, floorTop, 3, wallH, new Color(120, 72, 36));
            Fill(wallRight - 5, floorTop, 2, wallH, new Color(72, 40, 20));
            Fill(wallRight - 9, floorTop, 4, wallH, new Color(42, 24, 16) * 0.18f);
        }
    }

    private void DrawCornerDressing(GameState state, RoomSide side)
    {
        var origin = Constants.RoomOrigins[side];
        TryDressPlant(state, side, origin.X, origin.Y + 1);
        TryDressPlant(state, side, origin.X + Constants.RoomCols - 1, origin.Y + Constants.RoomRows - 1);
        if (!TileOccupied(state, side, 1, Constants.RoomRows - 2))
        {
            Blit(_art.Props, new Rectangle(32, 64, 32, 24), new Rectangle((origin.X + 1) * 16, (origin.Y + Constants.RoomRows - 2) * 16 - 8, 32, 24), Color.White);
        }
    }

    private void TryDressPlant(GameState state, RoomSide side, int worldX, int worldY)
    {
        var local = Constants.WorldToLocal(side, worldX + 0.5f, worldY + 0.5f);
        if (local == null || TileOccupied(state, side, local.Value.X, local.Value.Y)) return;
        Blit(_art.Furniture, new Rectangle(0, 3 * 24, 16, 24), new Rectangle(worldX * 16, worldY * 16 - 8, 16, 24), Color.White);
    }

    private static bool TileOccupied(GameState state, RoomSide side, int localX, int localY) =>
        state.Classrooms[side].Furniture.Any(f => f.X == localX && f.Y == localY);

    private void DrawTeacher(TeacherState teacher)
    {
        var row = teacher.Side == RoomSide.Left ? 12 : 13;
        DrawActor(row, teacher.Facing, teacher.WalkPhase, false, teacher.WorldX, teacher.WorldY);
    }

    private void DrawActor(int row, Direction facing, float walk, bool seated, float worldX, float worldY, StudentEmote emote = StudentEmote.None)
    {
        var dir = facing switch
        {
            Direction.N => 0,
            Direction.E => 1,
            Direction.S => 2,
            Direction.W => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null)
        };
        var blink = ((int)(_time * 2) + row) % 11 == 0;
        var moving = _lastWalk.TryGetValue(row, out var prevWalk) && Math.Abs(walk - prevWalk) > 0.001f;
        _lastWalk[row] = walk;
        var expr = emote switch
        {
            StudentEmote.None => -1,
            StudentEmote.Calm => 0,
            StudentEmote.Mastery => 0,
            StudentEmote.Sleeping => 1,
            StudentEmote.Chatting => 2,
            StudentEmote.HandRaised => 3,
            StudentEmote.Stressed => 3,
            StudentEmote.Clown => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(emote), emote, null)
        };
        Rectangle src;
        if (seated)
        {
            // Several packed sit frames are three-quarter views. The standing
            // north idle is a clean back view, so seated students face the board.
            var sitBreath = ((int)(_time * 1.6f) + row) % 2;
            var sitFrame = blink ? 6 : sitBreath;
            src = new Rectangle(sitFrame * 16, row * 32, 16, 32);
        }
        else if (expr >= 0 && !blink && !moving)
        {
            src = new Rectangle((dir * 4 + expr) * 16, (28 + row) * 32, 16, 32);
        }
        else
        {
            var breath = ((int)(_time * 1.6f) + row) % 2;
            var frame = moving ? 2 + ((int)walk % 4) : breath;
            if (blink) frame = 6;
            src = new Rectangle((dir * 7 + frame) * 16, row * 32, 16, 32);
        }
        var bob = !seated ? ((int)(_time * 2.2f) + row) % 2 : 0;
        var dx = (int)(worldX * 16) - 8;
        // Seated students sit high enough that the head, shoulders, and arms
        // stay above the desk. The lower body is clipped where the desk begins.
        var dy = seated ? (int)(worldY * 16) - 26 : (int)(worldY * 16) - 24 + bob;
        if (!seated)
        {
            Fill(dx + 3, dy + 28, 10, 3, new Color(42, 24, 16) * 0.28f);
            Fill(dx + 4, dy + 29, 8, 2, new Color(42, 24, 16) * 0.18f);
            Blit(_art.Characters, src, new Rectangle(dx, dy, 16, 32), Color.White);
            return;
        }
        // Sit the torso on the desk so the head, shoulders, and arms stay visible.
        const int sitVisible = 24;
        Blit(_art.Characters, new Rectangle(src.X, src.Y, 16, sitVisible), new Rectangle(dx, dy, 16, sitVisible), Color.White);
    }

    private void DrawClassroomWindow(int worldTileX, bool rainy)
    {
        var dest = new Rectangle(worldTileX * 16, 2, 32, 32);
        Blit(_art.Tiles, new Rectangle(16, 16, 32, 32), dest, Color.White);
        var light = rainy ? new Color(196, 214, 226) : new Color(255, 220, 140);
        Fill(dest.X + 2, 50, 28, 34, light * 0.20f);
        Fill(dest.X + 4, 84, 24, 26, light * 0.12f);
        Fill(dest.X + 6, 110, 20, 20, light * 0.07f);
        if (!rainy) return;
        for (var i = 0; i < 8; i++)
        {
            var rx = dest.X + 8 + ((i * 3 + (int)(_time * 22)) % 16);
            var ry = dest.Y + 5 + ((i * 5 + (int)(_time * 36)) % 16);
            Fill(rx, ry, 1, 4, new Color(72, 108, 148) * 0.9f);
        }
    }

    private void DrawLink(RoomSide side, GridCoord from, GridCoord to, Color color)
    {
        var a = Constants.LocalToWorld(side, from.X, from.Y);
        var b = Constants.LocalToWorld(side, to.X, to.Y);
        var x0 = a.X * 16 + 8;
        var y0 = a.Y * 16 + 8;
        var x1 = b.X * 16 + 8;
        var y1 = b.Y * 16 + 8;
        var steps = Math.Max(4, (int)MathF.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)));
        for (var i = 0; i <= steps; i += 3)
        {
            var t = i / (float)steps;
            Fill((int)(x0 + (x1 - x0) * t), (int)(y0 + (y1 - y0) * t), 2, 2, color);
        }
    }

    private void RunCapture(float dt)
    {
        if (_capture == null) return;
        _capture.Time += dt;
        if (_screen == Screen.Title && _capture.Time > 0.8f)
        {
            StartSolo();
        }
        if (_state == null) return;
        if (_options.HudCapture) RunHudCaptureTour();
        var layoutHold = _options.HudCapture ? 14.5f : 2.2f;
        if (_state.Phase == GamePhase.Layout && _capture.Time > layoutHold && !_menu.Open)
        {
            RingBellOrReady();
        }
        if (_state.Phase == GamePhase.Period)
        {
            // gentle autoplay so the capture shows a live classroom
            var input = new InputState { Right = _capture.Time % 2 < 1, Down = _capture.Time % 3 < 0.4f };
            if ((int)(_capture.Time * 2) % 7 == 0) input.InteractPressed = true;
            var events = new List<SimSoundEvent>();
            Simulation.StepTeacherMovement(_state, RoomSide.Left, input, dt, events);
            AiRival.StepAIRivalTeacher(_state, dt, RoomSide.Right);
            Simulation.StepPeriodSimulation(_state, dt);
            AfterPhaseChange(_state);
        }
        else if (_state.Phase == GamePhase.Rotation)
        {
            Simulation.StepRotationAnimation(_state, dt);
            _rotationTimer -= dt;
            if (_rotationTimer <= 0)
            {
                Simulation.AdvanceToNextPeriodLayout(_state);
                AiRival.OptimizeAIRivalLayout(_state, RoomSide.Right);
            }
        }
        else if (_state.Phase == GamePhase.Exam && _state.ExamSummary != null)
        {
            Simulation.StepExamReveal(_state, dt);
            var revealDone = _state.ExamRevealCount >= _state.ExamSummary.StudentResults.Count || _state.ExamRevealTimer > 2.4f;
            if (revealDone && !_upgradePickedForCapture)
            {
                Simulation.ApplyUpgradeToSide(_state, RoomSide.Left, _state.ExamSummary.UpgradeOptions[0]);
                _upgradePickedForCapture = true;
            }
            if (revealDone && _upgradePickedForCapture && _state.ExamRevealTimer > 3.4f)
            {
                Simulation.StartNextTerm(_state);
                if (_state.Role == MultiplayerRole.Solo && _state.Phase == GamePhase.Layout)
                    AiRival.OptimizeAIRivalLayout(_state, RoomSide.Right);
                _upgradePickedForCapture = false;
            }
        }
        else if (_state.Phase == GamePhase.Finale)
        {
            _finaleHold += dt;
            if (_finaleHold > 2.4f) Simulation.StartNextYear(_state);
        }

        if (_capture.Time > (_options.HudCapture ? 150f : 100f)) Exit();
    }

    private void RunHudCaptureTour()
    {
        if (_capture == null || _state == null) return;
        var t = _capture.Time;
        if (_state.Phase == GamePhase.Layout && t > 2.0f && t < 13.6f)
        {
            var tabIndex = Math.Clamp((int)((t - 2.4f) / 1.3f), 0, GameMenuState.Tabs.Length - 1);
            if (!_menu.Open) OpenMenu();
            _menu.SelectTab(GameMenuState.Tabs[tabIndex]);
            _pausedByMenu = true;
        }
        else if (_menu.Open && t >= 13.6f)
        {
            CloseMenu();
        }
    }

    private InputState ReadPlayInput(KeyboardState keys, GamePadState pad) => new()
    {
        Up = InputMap.Down(keys, _settings, GameAction.MoveUp) || pad.ThumbSticks.Left.Y > 0.4f || pad.DPad.Up == ButtonState.Pressed,
        Down = InputMap.Down(keys, _settings, GameAction.MoveDown) || pad.ThumbSticks.Left.Y < -0.4f || pad.DPad.Down == ButtonState.Pressed,
        Left = InputMap.Down(keys, _settings, GameAction.MoveLeft) || pad.ThumbSticks.Left.X < -0.4f || pad.DPad.Left == ButtonState.Pressed,
        Right = InputMap.Down(keys, _settings, GameAction.MoveRight) || pad.ThumbSticks.Left.X > 0.4f || pad.DPad.Right == ButtonState.Pressed,
        DashPressed = InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Dash) || PadPressed(pad, Buttons.B),
        InteractPressed = InputMap.Pressed(keys, _prevKeys, _settings, GameAction.Interact) || PadPressed(pad, Buttons.A),
        PopQuizPressed = InputMap.Pressed(keys, _prevKeys, _settings, GameAction.PopQuiz) || PadPressed(pad, Buttons.X)
    };

    private (string? Student, string? Furniture) TooltipTargets(GameState state, int mouseX, int mouseY)
    {
        if (_selectedFurniture != null || _selectedStudent != null)
            return (_selectedStudent, _selectedFurniture);
        if (state.Phase != GamePhase.Layout || _menu.Open || HudBlocksWorldClick(state, mouseX, mouseY))
            return (null, null);
        var local = ScreenToLocal(state, mouseX, mouseY);
        if (local != null)
        {
            var hit = state.Classrooms[state.LocalSide].Furniture.FirstOrDefault(f => f.X == local.Value.X && f.Y == local.Value.Y);
            if (hit != null) return (null, hit.Id);
        }
        var hover = ScreenToWorld(mouseX, mouseY);
        foreach (var stu in state.Students.Where(s => s.RoomSide == state.LocalSide))
        {
            var pose = StudentDrawPose(state, stu);
            var dx = hover.X - pose.X;
            var dy = hover.Y - pose.Y;
            if (dx * dx + dy * dy < 0.7f) return (stu.Id, null);
        }
        return (null, null);
    }

    private GridCoord? ScreenToLocal(GameState state, int sx, int sy)
    {
        var world = ScreenToWorld(sx, sy);
        return Constants.WorldToLocal(state.LocalSide, world.X, world.Y);
    }

    private (float X, float Y) ScreenToWorld(int sx, int sy)
    {
        var lx = _camX + (sx - ViewX) / (float)Zoom;
        var ly = _camY + (sy - ViewY) / (float)Zoom;
        return (lx / 16f, ly / 16f);
    }

    private (int X, int Y) WorldToScreen(float worldX, float worldY)
    {
        var sx = ViewX + (int)MathF.Round((worldX * 16f - _camX) * Zoom);
        var sy = ViewY + (int)MathF.Round((worldY * 16f - _camY) * Zoom);
        return (sx, sy);
    }

    private bool TutorialVisible(GameState state) =>
        state.TutorialActive
        && !string.IsNullOrEmpty(Simulation.TutorialPrompt(state))
        && _tutorialDismissedStep != state.TutorialStep
        && state.Phase is not GamePhase.Exam and not GamePhase.Finale and not GamePhase.Rotation;

    private UiRect CurrentTutorialTip(GameState state)
    {
        var prompt = Simulation.TutorialPrompt(state);
        var anchor = TutorialAnchorScreen(state);
        return HudLayout.TutorialTooltip(anchor.X, anchor.Y, Math.Min(42, prompt.Length) * 7);
    }

    private (int X, int Y) TutorialAnchorScreen(GameState state)
    {
        var target = TutorialHint.TargetFor(state);
        switch (target)
        {
            case TutorialTarget.Clock:
                return (HudLayout.ClockBox().CenterX, HudLayout.ClockBox().Bottom);
            case TutorialTarget.Chatterbox:
            {
                var id = TutorialHint.ChatterboxId(state);
                var stu = state.Students.FirstOrDefault(s => s.Id == id);
                if (stu == null) return (HudLayout.ClockBox().CenterX, HudLayout.ClockBox().Bottom);
                var pose = StudentDrawPose(state, stu);
                return WorldToScreen(pose.X, pose.Y);
            }
            case TutorialTarget.Bell:
            {
                var inv = state.Classrooms[state.LocalSide].Inventory.Count;
                var bell = HudLayout.BellButton(inv);
                return (bell.CenterX, bell.Y);
            }
            case TutorialTarget.RaisedHand:
            {
                var id = TutorialHint.RaisedHandId(state);
                var stu = state.Students.FirstOrDefault(s => s.Id == id);
                if (stu == null) return (HudLayout.RaceBanner().CenterX, HudLayout.RaceBanner().Bottom);
                var pose = StudentDrawPose(state, stu);
                return WorldToScreen(pose.X, pose.Y - 0.4f);
            }
            case TutorialTarget.RaceBanner:
                return (HudLayout.RaceBanner().CenterX, HudLayout.RaceBanner().Bottom);
            case TutorialTarget.ExamCard:
                return (HudLayout.ExamCard(0).CenterX, HudLayout.ExamCard(0).Y);
            case null:
                return (HudLayout.RaceBanner().CenterX, HudLayout.RaceBanner().Bottom);
            default:
                throw new ArgumentOutOfRangeException(nameof(target), target, null);
        }
    }

    private void UpdateCamera(GameState state, float dt, MouseState mouse)
    {
        float focusX;
        float focusY;
        if (state.Phase == GamePhase.Rotation)
        {
            focusX = Constants.Hallway.CenterX * 16f;
            focusY = Constants.Hallway.CenterY * 16f;
        }
        else if (state.Phase == GamePhase.Period)
        {
            var teacher = state.Teachers[state.LocalSide];
            focusX = teacher.WorldX * 16f;
            // Keep the back wall, windows, and seated students in the live frame.
            focusY = (ViewH / (float)Zoom) * 0.5f;
        }
        else
        {
            var origin = Constants.RoomOrigins[state.LocalSide];
            focusX = (origin.X + Constants.RoomCols * 0.5f) * 16f;
            // Keep the tall back wall in frame; pan down only when the cursor asks for the rear desks.
            focusY = (ViewH / (float)Zoom) * 0.5f;
            if (state.Phase == GamePhase.Layout && Hit(mouse.X, mouse.Y, ViewX, ViewY, ViewW, ViewH) && !_menu.Open)
            {
                if (mouse.Y > ViewY + ViewH - 90) focusY += 56f;
            }
        }

        var viewWorldW = ViewW / (float)Zoom;
        var viewWorldH = ViewH / (float)Zoom;
        var desiredX = focusX - viewWorldW * 0.5f;
        var desiredY = focusY - viewWorldH * 0.5f;
        if (state.Phase != GamePhase.Rotation)
        {
            if (state.LocalSide == RoomSide.Left) desiredX = Math.Clamp(desiredX, 0f, 4f);
            else desiredX = Math.Clamp(desiredX, Constants.LogicalWidth - viewWorldW - 4f, Constants.LogicalWidth - viewWorldW);
        }
        desiredX = Math.Clamp(desiredX, 0f, Math.Max(0f, Constants.LogicalWidth - viewWorldW));
        desiredY = Math.Clamp(desiredY, 0f, Math.Max(0f, Constants.LogicalHeight - viewWorldH));

        if (!_camReady || _camPhase != state.Phase)
        {
            _camX = desiredX;
            _camY = desiredY;
            _camReady = true;
            _camPhase = state.Phase;
            return;
        }
        var k = 1f - MathF.Exp(-dt * 6.5f);
        _camX += (desiredX - _camX) * k;
        _camY += (desiredY - _camY) * k;
    }

    private void CycleSubject()
    {
        var ids = Constants.Subjects.Select(s => s.Id).ToArray();
        var idx = (Array.IndexOf(ids, _subject) + 1) % ids.Length;
        _subject = ids[idx];
    }

    private static float FitScaleToDisplay()
    {
        try
        {
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            if (mode.Width <= 0 || mode.Height <= 0) return 1f;
            const int chromeW = 16;
            const int chromeH = 72;
            var fitW = Math.Max(640, mode.Width - chromeW);
            var fitH = Math.Max(480, mode.Height - chromeH);
            return Math.Min(1f, Math.Min(fitW / (float)WindowW, fitH / (float)WindowH));
        }
        catch (Exception)
        {
            return 1f;
        }
    }

    private MouseState MapMouse(MouseState mouse)
    {
        if (_viewScale >= 0.999f) return mouse;
        return new MouseState(
            (int)Math.Floor(mouse.X / _viewScale),
            (int)Math.Floor(mouse.Y / _viewScale),
            mouse.ScrollWheelValue,
            mouse.LeftButton,
            mouse.MiddleButton,
            mouse.RightButton,
            mouse.XButton1,
            mouse.XButton2);
    }

    private void BeginSprites(bool applyViewScale)
    {
        _batch.Begin(
            samplerState: SamplerState.PointClamp,
            blendState: BlendState.AlphaBlend,
            transformMatrix: applyViewScale ? _viewTransform : Matrix.Identity);
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);
    private bool Clicked(MouseState mouse) => mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
    private static bool Hit(Point p, int x, int y, int w, int h) => Hit(p.X, p.Y, x, y, w, h);
    private static bool Hit(int px, int py, int x, int y, int w, int h) => px >= x && py >= y && px < x + w && py < y + h;
    private static bool InRoom(RoomSide side, int x, int y)
    {
        var o = Constants.RoomOrigins[side];
        return x >= o.X && x < o.X + Constants.RoomCols && y >= o.Y && y < o.Y + Constants.RoomRows;
    }

    private void BlitTile(int index, Rectangle dest) =>
        Blit(_art.Tiles, new Rectangle((index % 16) * 16, (index / 16) * 16, 16, 16), dest, Color.White);

    private void Blit(Texture2D tex, Rectangle src, Rectangle dest, Color color) =>
        _batch.Draw(tex, dest, src, color);

    private void DrawScaled(Texture2D tex, Rectangle dest, Color color) =>
        _batch.Draw(tex, dest, color);

    private void Fill(int x, int y, int w, int h, Color color) =>
        _batch.Draw(_art.Pixel, new Rectangle(x, y, w, h), color);

    private void Stroke(int x, int y, int w, int h, Color color)
    {
        Fill(x, y, w, 2, color);
        Fill(x, y + h - 2, w, 2, color);
        Fill(x, y, 2, h, color);
        Fill(x + w - 2, y, 2, h, color);
    }

    private void Button(int x, int y, int w, int h, string label, bool primary)
    {
        var mouse = MapMouse(Mouse.GetState());
        var hover = Hit(mouse.X, mouse.Y, x, y, w, h);
        Fill(x, y, w, h, primary ? new Color(46, 122, 78) : new Color(122, 62, 38));
        Fill(x + 2, y + 2, w - 4, 2, primary ? new Color(92, 176, 112) : new Color(214, 156, 78));
        Stroke(x, y, w, h, hover ? new Color(255, 236, 180) : new Color(72, 36, 24));
        if (hover) Stroke(x + 1, y + 1, w - 2, h - 2, new Color(232, 184, 84));
        DrawText(label, x + 10, y + h / 2 - 10, 2, primary ? Color.White : new Color(255, 246, 228));
    }

    private void DrawHudText(string text, int x, int y, int scale, Color color)
    {
        DrawText(text, x + scale, y + scale, scale, new Color(42, 24, 16) * 0.55f);
        DrawText(text, x, y, scale, color);
    }

    private void DrawWoodBar(int x, int y, int w, int h)
    {
        Fill(x, y, w, h, new Color(120, 72, 36));
        Fill(x, y, w, 3, new Color(196, 138, 72));
        Fill(x, y + h - 3, w, 3, new Color(72, 40, 20));
    }

    private void DrawWoodFrame(int x, int y, int w, int h)
    {
        Fill(x + 4, y, w - 8, h, new Color(74, 36, 24));
        Fill(x, y + 4, w, h - 8, new Color(74, 36, 24));
        Fill(x + 6, y + 3, w - 12, h - 6, new Color(214, 156, 72));
        Fill(x + 3, y + 6, w - 6, h - 12, new Color(214, 156, 72));
        Fill(x + 8, y + 8, w - 16, h - 16, new Color(112, 52, 32));
        DrawCorner(x, y);
        DrawCorner(x + w - 12, y);
        DrawCorner(x, y + h - 12);
        DrawCorner(x + w - 12, y + h - 12);
    }

    private void DrawCorner(int x, int y)
    {
        Fill(x, y, 12, 12, new Color(232, 184, 84));
        Fill(x + 2, y + 2, 8, 8, new Color(138, 72, 36));
        Fill(x + 4, y + 4, 4, 4, new Color(255, 226, 150));
    }

    private void DrawParchment(int x, int y, int w, int h)
    {
        Fill(x, y, w, h, new Color(246, 230, 196));
        Stroke(x, y, w, h, new Color(120, 72, 40));
        Fill(x + 3, y + 3, w - 6, 2, new Color(255, 246, 228));
    }

    private void DrawTooltipCard(int x, int y, int w, int h, bool selected)
    {
        Fill(x, y, w, h, selected ? new Color(232, 236, 196) : new Color(255, 246, 220));
        Stroke(x, y, w, h, selected ? new Color(47, 138, 82) : new Color(90, 50, 24));
        Fill(x + 3, y + 3, w - 6, 2, new Color(255, 252, 236));
        DrawCorner(x, y);
        DrawCorner(x + w - 12, y);
        DrawCorner(x, y + h - 12);
        DrawCorner(x + w - 12, y + h - 12);
    }

    private void DrawStatSlot(int x, int y, int icon, string value)
    {
        Fill(x, y, 118, 32, new Color(92, 52, 26));
        Fill(x + 2, y + 2, 114, 28, new Color(168, 108, 54));
        Blit(_art.Ui, new Rectangle(icon * 16, 40, 16, 16), new Rectangle(x + 6, y + 8, 16, 16), Color.White);
        DrawHudText(value, x + 28, y + 8, 2, Cream);
    }

    private void DrawAdditiveGlow(GameState state, bool rainy)
    {
        _batch.End();
        _batch.Begin(
            samplerState: SamplerState.PointClamp,
            blendState: BlendState.Additive,
            transformMatrix: _viewScale >= 0.999f ? Matrix.Identity : _viewTransform);
        var glow = rainy ? new Color(255, 214, 160) : new Color(255, 196, 96);
        foreach (var side in new[] { RoomSide.Left, RoomSide.Right })
        {
            var origin = Constants.RoomOrigins[side];
            foreach (var lx in new[] { 1, 5 })
            {
                var wx = (origin.X + lx) * 16 + 16;
                var sx = ViewX + (int)((wx - _camX) * Zoom);
                var sy = ViewY + (int)((28 - _camY) * Zoom);
                if (sx < ViewX - 40 || sx > ViewX + ViewW + 40) continue;
                Fill(sx - 36, sy, 72, 78, glow * 0.10f);
                Fill(sx - 20, sy + 8, 40, 50, glow * 0.08f);
            }
        }
        Fill(ViewX, ViewY, ViewW, ViewH, new Color(80, 48, 24) * 0.04f);
        _batch.End();
        BeginSprites(applyViewScale: true);
        _ = state;
    }

    private void DrawViewportLighting(GameState state, bool rainy)
    {
        for (var i = 0; i < 10; i++)
        {
            var a = 18 - i;
            Fill(ViewX, ViewY + i, ViewW, 1, new Color(42, 24, 16) * (a / 80f));
            Fill(ViewX, ViewY + ViewH - 1 - i, ViewW, 1, new Color(42, 24, 16) * (a / 70f));
            Fill(ViewX + i, ViewY, 1, ViewH, new Color(42, 24, 16) * (a / 80f));
            Fill(ViewX + ViewW - 1 - i, ViewY, 1, ViewH, new Color(42, 24, 16) * (a / 80f));
        }
        Fill(ViewX + 40, ViewY, 70, ViewH, new Color(255, 220, 140) * (rainy ? 0.07f : 0.08f));
        Fill(ViewX + 180, ViewY, 36, ViewH, new Color(255, 236, 180) * (rainy ? 0.05f : 0.06f));
        Fill(ViewX + 24, ViewY + 8, 120, 48, new Color(255, 228, 160) * 0.05f);
        _ = state;
    }

    private void DrawText(string text, int x, int y, int scale, Color color, bool outline = false)
    {
        if (outline)
        {
            DrawTextRaw(text, x - 1, y, scale, Ink);
            DrawTextRaw(text, x + 1, y, scale, Ink);
            DrawTextRaw(text, x, y - 1, scale, Ink);
            DrawTextRaw(text, x, y + 1, scale, Ink);
        }
        DrawTextRaw(text, x, y, scale, color);
    }

    private void DrawTextRaw(string text, int x, int y, int scale, Color color)
    {
        var cx = x;
        foreach (var ch in text)
        {
            var code = ch < 32 || ch > 127 ? 63 : ch;
            var i = code - 32;
            var src = new Rectangle((i % 16) * 8, (i / 16) * 10, 8, 10);
            _batch.Draw(_art.Font, new Rectangle(cx, y, 8 * scale, 10 * scale), src, color);
            cx += 7 * scale;
        }
    }

    private static Color ParseColor(string hex)
    {
        if (hex.StartsWith('#') && hex.Length >= 7)
        {
            return new Color(Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16));
        }
        return Color.White;
    }

    private void DrawWrapped(string text, int x, int y, int scale, Color color, int maxChars)
    {
        var words = text.Split(' ');
        var line = "";
        var cy = y;
        foreach (var word in words)
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (next.Length > maxChars && line.Length > 0)
            {
                DrawHudText(line, x, cy, scale, color);
                cy += 12 * scale;
                line = word;
            }
            else line = next;
        }
        if (line.Length > 0) DrawHudText(line, x, cy, scale, color);
    }

    private static string Trim(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + ".";

    private static string TypedChars(KeyboardState now, KeyboardState prev)
    {
        var s = "";
        foreach (var key in now.GetPressedKeys())
        {
            if (prev.IsKeyDown(key)) continue;
            if (key >= Keys.A && key <= Keys.Z)
            {
                var c = (char)('a' + (key - Keys.A));
                if (now.IsKeyDown(Keys.LeftShift) || now.IsKeyDown(Keys.RightShift)) c = char.ToUpperInvariant(c);
                s += c;
            }
            else if (key == Keys.Space) s += " ";
            else if (key == Keys.OemPeriod) s += ".";
        }
        return s;
    }

    private static readonly Color Ink = new(42, 24, 16);
    private static readonly Color Cream = new(255, 246, 228);

    private enum Screen { Title, Lobby, Game }
    private enum TitleField { Name, Join }
}

internal sealed class CaptureDirector
{
    private readonly string _dir;
    public float Time { get; set; }
    private bool _title, _layout, _live, _hall, _exam, _finale;
    private readonly HashSet<MenuTab> _tabs = [];

    public CaptureDirector(string dir) => _dir = dir;

    public void MaybeSave(GraphicsDevice device, int frame, object screen, GameState? state, GameMenuState menu)
    {
        if (!_title && Time > 0.4f)
        {
            Save(device, Path.Combine(_dir, "title-screen.png"));
            _title = true;
        }
        if (!_layout && state?.Phase == GamePhase.Layout && Time > 1.4f && !menu.Open)
        {
            Save(device, Path.Combine(_dir, "layout-puzzle.png"));
            _layout = true;
        }
        if (menu.Open && state != null)
        {
            var readyAt = 2.4f + (int)menu.Tab * 1.3f + 0.7f;
            if (!_tabs.Contains(menu.Tab) && Time >= readyAt)
            {
                Save(device, Path.Combine(_dir, "menu-" + GameMenuState.TabLabel(menu.Tab).ToLowerInvariant() + ".png"));
                _tabs.Add(menu.Tab);
            }
        }
        var localSeated = state != null && state.Students.Where(s => s.RoomSide == state.LocalSide).All(s => s.Seated);
        if (!_live && state?.Phase == GamePhase.Period && localSeated && state.TimeRemaining < state.PeriodDuration - 0.6f)
        {
            Save(device, Path.Combine(_dir, "live-class-period.png"));
            _live = true;
        }
        if (!_hall && state?.Phase == GamePhase.Rotation)
        {
            Save(device, Path.Combine(_dir, "hallway-rotation.png"));
            _hall = true;
        }
        if (!_exam && state?.Phase == GamePhase.Exam && state.ExamSummary != null &&
            (state.ExamRevealCount >= state.ExamSummary.StudentResults.Count || state.ExamRevealTimer > 2.4f))
        {
            Save(device, Path.Combine(_dir, "exam-day-upgrades.png"));
            _exam = true;
        }
        if (!_finale && state?.Phase == GamePhase.Finale)
        {
            Save(device, Path.Combine(_dir, "year-finale.png"));
            _finale = true;
        }
        _ = frame;
    }

    private static void Save(GraphicsDevice device, string path)
    {
        var w = device.PresentationParameters.BackBufferWidth;
        var h = device.PresentationParameters.BackBufferHeight;
        var data = new Color[w * h];
        device.GetBackBufferData(data);
        using var tex = new Texture2D(device, w, h);
        tex.SetData(data);
        using var stream = File.Create(path);
        tex.SaveAsPng(stream, w, h);
    }
}
