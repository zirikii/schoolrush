using System.Text.Json;
using System.Text.Json.Nodes;
using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class PlayerAppearanceTests
{
    private static readonly PlayerAppearance Rebel = AppearanceCatalog.Presets.Single(p => p.Name == "Hallway Rebel").Look;

    private static GameState AtWardrobe(MultiplayerMode mode = MultiplayerMode.Solo, int playerId = 0)
    {
        var state = RpgSimulation.CreateNewCampaign(mode);
        var spot = WillowCreekWorld.GetZone(ZoneId.DormRoom).Props.Single(p => p.Kind == PropKind.Wardrobe);
        var player = state.GetPlayer(playerId);
        player.WorldX = spot.CenterX;
        player.WorldY = spot.TileY + spot.TileH + 0.6f;
        player.Facing = Direction.N;
        return state;
    }

    private static void PressUse(GameState state, int playerId = 0) =>
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [playerId] = new(InteractPressed: true) }, 0.016f, []);

    [Fact]
    public void NewPlayersStartAsSamAndJules()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host);
        Assert.Equal(PlayerAppearance.Sam, state.GetPlayer(0).Appearance);
        Assert.Equal(PlayerAppearance.Jules, state.GetPlayer(1).Appearance);
        Assert.Equal("Sam Reyes", state.GetPlayer(0).Name);
        Assert.Equal("Jules Park", state.GetPlayer(1).Name);
        Assert.Equal(0, PlayerAppearance.Sam.CastRow);
        Assert.Equal(1, PlayerAppearance.Jules.CastRow);
        Assert.True((PlayerAppearance.Sam with { Eyes = EyeColor.Green }).CastRow == null);

        var custom = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo, "Ace", p1Look: Rebel);
        Assert.Equal(Rebel, custom.LocalPlayer.Appearance);
        Assert.Equal("Ace", custom.LocalPlayer.Name);
    }

    [Fact]
    public void EveryOptionHasNamesWrapsAndClamps()
    {
        Assert.Equal(typeof(PlayerAppearance).GetProperties().Count(p => p.CanWrite), AppearanceCatalog.Options.Count);
        Assert.Equal(AppearanceCatalog.Options.Count, AppearanceCatalog.Options.Select(o => o.Key).Distinct().Count());
        foreach (var option in AppearanceCatalog.Options)
        {
            var last = option.Names.Count - 1;
            Assert.True(last > 0);
            for (var i = 0; i <= last; i++)
            {
                Assert.Equal(i, option.Get(option.With(PlayerAppearance.Sam, i)));
                option.Swatch?.Invoke(i);
            }
            Assert.Equal(0, option.Get(option.With(PlayerAppearance.Sam, -5)));
            Assert.Equal(last, option.Get(option.With(PlayerAppearance.Sam, 999)));
            Assert.Equal(0, option.Get(option.Step(option.With(PlayerAppearance.Sam, last), 1)));
            Assert.Equal(last, option.Get(option.Step(option.With(PlayerAppearance.Sam, 0), -1)));
        }
    }

    [Fact]
    public void RandomLooksRepeatForASeedAndReachEveryChoice()
    {
        Assert.Equal(PlayerAppearance.Random(new Random(7)), PlayerAppearance.Random(new Random(7)));
        var rng = new Random(1);
        var looks = Enumerable.Range(0, 600).Select(_ => PlayerAppearance.Random(rng)).ToArray();
        foreach (var option in AppearanceCatalog.Options)
            Assert.Equal(option.Names.Count, looks.Select(option.Get).Distinct().Count());
        Assert.True(looks.All(l => l.AccentColor != l.UniformColor), "a tie should never vanish into the uniform");
    }

    /// <summary>Saves store these names, so renaming one would quietly reset that choice for existing players.</summary>
    [Fact]
    public void SavedChoiceNamesNeverChange()
    {
        const string cloth = "Navy RoyalBlue Teal Forest Crimson Burgundy Plum Rose Mustard Tan Leather Cream Charcoal Black";
        var expected = new Dictionary<string, string>
        {
            ["skin"] = "Porcelain Rose Peach Honey Bronze Sienna Umber Ebony",
            ["hair"] = "ClassicSam Spiky SidePart Curly Quiff SlickBack Bob Ponytail LongWaves",
            ["hairColor"] = "Espresso Black Chestnut Auburn Ginger Blonde Platinum Silver HotPink RebelRed Teal Violet",
            ["eyes"] = "DarkBrown Hazel Amber Green Blue Grey Violet",
            ["uniform"] = "ClassicBlazer VestAndShirt OpenHoodie PrepCardigan VarsityJacket",
            ["uniformColor"] = cloth,
            ["accentColor"] = cloth,
            ["bottoms"] = "Slacks Skirt Shorts",
            ["bottomsColor"] = "Charcoal Black Navy Khaki Olive Cream GreyPlaid CrimsonPlaid",
            ["shoes"] = "CreamTrainers WhiteTrainers RedHighTops BlueHighTops BlackBoots BrownLoafers BlackLoafers MustardKicks",
            ["accessory"] = "None Glasses CoolShades Headphones CheekBandAid Headband Beanie Scarf",
            ["accessoryColor"] = cloth,
            ["backpack"] = "None ClassicPack MessengerBag StreetPack",
            ["backpackColor"] = cloth
        };
        Assert.Equal(expected.Count, AppearanceCatalog.Options.Count);
        foreach (var option in AppearanceCatalog.Options) Assert.Equal(expected[option.Key], string.Join(' ', option.Values));
    }

    [Fact]
    public void PresetsAreDistinct()
    {
        string[] wanted = ["Sam Classic", "Prep Scholar", "Hallway Rebel", "Varsity Captain", "Art Club", "Night Owl"];
        foreach (var name in wanted) Assert.True(AppearanceCatalog.Presets.Any(p => p.Name == name), name);
        Assert.Equal(AppearanceCatalog.Presets.Count, AppearanceCatalog.Presets.Select(p => p.Look).Distinct().Count());
        Assert.Equal(PlayerAppearance.Sam, AppearanceCatalog.Presets[0].Look);
    }

    [Fact]
    public void AliasKeepsToDrawableCharactersAndFallsBack()
    {
        Assert.Equal("Sam Reyes", PlayerAlias.Clean(null));
        Assert.Equal("Sam Reyes", PlayerAlias.Clean("  \n "));
        Assert.Equal("Jules Park", PlayerAlias.Clean("", 1));
        Assert.Equal("Agent 7", PlayerAlias.Clean("  Agent   7\u2603 "));
        Assert.Equal(PlayerAlias.MaxLength, PlayerAlias.Clean(new string('x', 60)).Length);
        Assert.Equal("Night Owl", "night owl".Aggregate("", PlayerAlias.Append));
        Assert.Equal("A", PlayerAlias.Append("A", '{'));
    }

    [Fact]
    public void SavesKeepTheLookAndAlias()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Ace", "Bee", Rebel, PlayerAppearance.Random(new Random(3)));
        var loaded = SaveSystem.Deserialize(SaveSystem.Serialize(state))!;
        Assert.Equal(Rebel, loaded.GetPlayer(0).Appearance);
        Assert.Equal(state.GetPlayer(1).Appearance, loaded.GetPlayer(1).Appearance);
        Assert.Equal("Ace", loaded.GetPlayer(0).Name);
    }

    [Fact]
    public void OlderSavesLoadAsTheDrawnCharacters()
    {
        for (var version = 1; version <= 2; version++)
        {
            var json = JsonNode.Parse(SaveSystem.Serialize(RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Ace", null, Rebel, Rebel)))!;
            json["saveVersion"] = version;
            foreach (var player in json["players"]!.AsArray()) player!.AsObject().Remove("appearance");
            var loaded = SaveSystem.Deserialize(json.ToJsonString())!;
            Assert.Equal(PlayerAppearance.Sam, loaded.GetPlayer(0).Appearance);
            Assert.Equal(PlayerAppearance.Jules, loaded.GetPlayer(1).Appearance);
            Assert.Equal("Ace", loaded.GetPlayer(0).Name);
            Assert.Equal(Constants.SaveSchemaVersion, loaded.SaveVersion);
        }
    }

    [Fact]
    public void UnknownOrMissingLookValuesNeverLoseASave()
    {
        var json = JsonNode.Parse(SaveSystem.Serialize(RpgSimulation.CreateNewCampaign(p1Look: Rebel)))!;
        var look = json["players"]![0]!["appearance"]!.AsObject();
        look["hair"] = "Mohawk2099";
        look["shoes"] = 42;
        look.Remove("uniform");
        look["futureOption"] = "Cape";
        var loaded = SaveSystem.Deserialize(json.ToJsonString())!;
        Assert.Equal(Rebel with { Hair = HairStyle.ClassicSam, Shoes = ShoeStyle.CreamTrainers, Uniform = UniformStyle.ClassicBlazer }, loaded.LocalPlayer.Appearance);

        foreach (var odd in new[] { "null", "7", "\"Sam\"", "[]" })
        {
            json["players"]![0]!["appearance"] = JsonNode.Parse(odd);
            Assert.Equal(PlayerAppearance.Sam, SaveSystem.Deserialize(json.ToJsonString())!.LocalPlayer.Appearance);
        }
    }

    [Fact]
    public void WardrobeOpensTheCustomizerAndStillTidiesTheUniform()
    {
        var state = AtWardrobe();
        state.Suspicion = 20f;
        var prompt = RpgSimulation.FindNearbyInteractable(state, 0);
        Assert.Contains("Wardrobe (Customize)", prompt!.Label);

        PressUse(state);
        var session = SchoolLifeSystems.GetSession(state, 0)!;
        Assert.Equal(ActivityKind.Customizer, session.Kind);
        Assert.Equal(PlayerAppearance.Sam, session.Customizer!.Look);
        Assert.True(state.Suspicion <= 14f);

        var (x, y) = (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY);
        RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = new(Down: true) }, 0.2f, []);
        Assert.Equal((x, y), (state.LocalPlayer.WorldX, state.LocalPlayer.WorldY));
    }

    [Fact]
    public void ConfirmWearsTheDraftAndBackLeavesItOnTheHanger()
    {
        var state = AtWardrobe();
        PressUse(state);
        var draft = SchoolLifeSystems.GetSession(state, 0)!.Customizer!;
        draft.Randomize(new Random(4));
        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Cancel, Look = draft.Look, Alias = "Nope" });
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0));
        Assert.Equal(PlayerAppearance.Sam, state.LocalPlayer.Appearance);
        Assert.Equal("Sam Reyes", state.LocalPlayer.Name);

        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = Rebel, Alias = "Late" });
        Assert.Equal(PlayerAppearance.Sam, state.LocalPlayer.Appearance);

        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Open });
        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Confirm, Look = Rebel, Alias = " Ace " });
        Assert.Equal(Rebel, state.LocalPlayer.Appearance);
        Assert.Equal("Ace", state.LocalPlayer.Name);
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0));
    }

    [Fact]
    public void NobodyChangesClothesMidFightOrMidTalk()
    {
        var state = RpgSimulation.CreateNewCampaign();
        CombatSystem.StartEncounter(state, CombatEncounterId.EarlyBullyAmbush, 0, []);
        CharacterCustomization.Apply(state, 0, new AppearanceRequest { Action = AppearanceAction.Open });
        Assert.False(SchoolLifeSystems.HasActiveSession(state, 0));

        state = RpgSimulation.CreateNewCampaign();
        RpgSimulation.OpenDialogue(state, 0, SceneCast.Danny, SceneCast.Get(SceneCast.Danny), ["Hey."]);
        Assert.False(CharacterCustomization.CanOpen(state, 0));
    }

    [Fact]
    public void DraftMovesThroughTabsRowsPresetsAndUndo()
    {
        var draft = new CustomizerState(PlayerAppearance.Sam, "Sam Reyes");
        Assert.Equal(0, draft.PresetIndex);
        draft.StepChoice(1);
        Assert.Equal(SkinTone.Bronze, draft.Look.Skin);
        Assert.Equal(-1, draft.PresetIndex);
        draft.Undo();
        Assert.Equal(PlayerAppearance.Sam, draft.Look);
        Assert.False(draft.CanUndo);

        draft.StepTab(-1);
        Assert.Equal(AppearanceTab.Extras, draft.Tab);
        draft.MoveRow(-1);
        Assert.True(draft.OnPresets);
        draft.StepChoice(-1);
        Assert.Equal(AppearanceCatalog.Presets.Count - 1, draft.PresetIndex);
        draft.StepChoice(1);
        Assert.Equal(0, draft.PresetIndex);
        draft.MoveRow(1);
        Assert.Equal(0, draft.Row);

        var seen = new HashSet<Direction>();
        for (var i = 0; i < 4; i++) { seen.Add(draft.Facing); draft.Turn(1); }
        Assert.Equal(4, seen.Count);
        Assert.Equal(Direction.S, draft.Facing);

        var guest = new CustomizerState(Rebel, "Bee", playerId: 1);
        guest.Reset();
        Assert.Equal((PlayerAppearance.Jules, "Jules Park"), (guest.Look, guest.Alias));
        guest.Undo();
        Assert.Equal((Rebel, "Bee"), (guest.Look, guest.Alias));
    }

    [Fact]
    public void AliasEditingKeepsOrRestoresTheName()
    {
        var draft = new CustomizerState(PlayerAppearance.Sam, "Sam Reyes");
        draft.TypeAlias('x');
        Assert.Equal("Sam Reyes", draft.Alias);

        draft.BeginAlias();
        while (draft.Alias.Length > 0) draft.EraseAlias();
        foreach (var c in "ace high") draft.TypeAlias(c);
        draft.EndAlias(keep: true);
        Assert.Equal("Ace High", draft.Alias);

        draft.BeginAlias();
        draft.TypeAlias('z');
        draft.EndAlias(keep: false);
        Assert.Equal("Ace High", draft.Alias);

        draft.BeginAlias();
        while (draft.Alias.Length > 0) draft.EraseAlias();
        draft.EndAlias(keep: true);
        Assert.Equal("Sam Reyes", draft.Alias);
    }

    [Fact]
    public void GuestChangesClothesThroughTheHost()
    {
        var host = AtWardrobe(MultiplayerMode.Host, playerId: 1);
        var guest = RpgSimulation.CreateNewCampaign(MultiplayerMode.Guest);
        void Sync() => Over(new NetMessage { Type = "state_snapshot", Snapshot = RpgSnapshot.Pack(host) }).Snapshot!.ApplyToGuest(guest);

        PressUse(host, playerId: 1);
        Sync();
        var draft = SchoolLifeSystems.GetSession(guest, 1)!.Customizer!;
        Assert.Equal(PlayerAppearance.Jules, draft.Look);
        draft.ApplyPreset(4);
        Sync();
        Assert.True(ReferenceEquals(draft, SchoolLifeSystems.GetSession(guest, 1)!.Customizer), "a snapshot must not throw the draft away");

        var request = Over(new NetMessage { Type = "appearance_request", PlayerId = 1, Look = new AppearanceRequest { Action = AppearanceAction.Confirm, Look = draft.Look, Alias = "Bee" } }).Look!;
        CharacterCustomization.Apply(host, 1, request);
        Sync();
        Assert.False(SchoolLifeSystems.HasActiveSession(guest, 1));
        Assert.Equal(draft.Look, guest.GetPlayer(1).Appearance);
        Assert.Equal("Bee", guest.GetPlayer(1).Name);
        Assert.Equal(PlayerAppearance.Sam, guest.GetPlayer(0).Appearance);
    }

    [Fact]
    public void AGuestWhoNeverCustomizedSendsNoLook()
    {
        var hello = Over(new NetMessage { Type = "hello", Look = new AppearanceRequest() });
        var host = RpgSimulation.CreateNewCampaign(MultiplayerMode.Host, "Ace", hello.Name, null, hello.Look?.Look);
        Assert.Equal(PlayerAppearance.Jules, host.GetPlayer(1).Appearance);
        Assert.Equal("Jules Park", host.GetPlayer(1).Name);
    }

    [Fact]
    public void CustomizerControlsFitAndNeverOverlap()
    {
        var window = CustomizerLayout.Window;
        Assert.True(window.X >= 0 && window.Y >= 0 && window.Right <= HudLayout.DesignWidth && window.Bottom <= HudLayout.DesignHeight);
        foreach (var tab in Enum.GetValues<AppearanceTab>())
        {
            var controls = new List<UiRect> { CustomizerLayout.AliasBox };
            controls.AddRange(Enum.GetValues<CustomizerButton>().Select(CustomizerLayout.Button));
            controls.AddRange(Enum.GetValues<AppearanceTab>().Select(CustomizerLayout.Tab));
            controls.AddRange(Enumerable.Range(0, AppearanceCatalog.Presets.Count).Select(CustomizerLayout.Preset));
            var options = CustomizerState.OptionsIn(tab);
            for (var row = 0; row < options.Count; row++)
            {
                var area = CustomizerLayout.Row(tab, row);
                Assert.True(Within(area, CustomizerLayout.OptionsPanel), $"{tab} row {row} leaves its panel");
                for (var i = 0; i < options[row].Names.Count; i++)
                {
                    var choice = CustomizerLayout.Choice(tab, row, i);
                    Assert.True(Within(choice, area), $"{options[row].Label} choice {i} leaves its row");
                    controls.Add(choice);
                }
            }
            for (var i = 0; i < controls.Count; i++)
            {
                Assert.True(Within(controls[i], window));
                for (var j = i + 1; j < controls.Count; j++) Assert.False(controls[i].Overlaps(controls[j]));
            }
        }
        for (var i = 0; i < AppearanceCatalog.Presets.Count; i++) Assert.True(Within(CustomizerLayout.Preset(i), CustomizerLayout.PresetsPanel));
        Assert.True(Within(CustomizerLayout.Character, CustomizerLayout.PreviewPanel));

        UiRect[] menu = [HudLayout.MenuSave(), HudLayout.MenuTitle(), HudLayout.MenuCustomize(), HudLayout.MenuReport(), HudLayout.MenuPlanner(), HudLayout.MenuClose()];
        for (var i = 1; i < menu.Length; i++) Assert.True(menu[i].X >= menu[i - 1].Right);
    }

    private static bool Within(UiRect inner, UiRect outer) =>
        inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    private static NetMessage Over(NetMessage message) => Protocol.Decode(Protocol.Encode(message)) ?? throw new JsonException("The message did not survive the trip.");
}
