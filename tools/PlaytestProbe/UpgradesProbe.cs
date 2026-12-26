using Microsoft.Xna.Framework;
using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>Saves the whole screen for every dorm tier, the hallway before and after, and a report card for every standing.</summary>
internal sealed class UpgradesProbe : Game
{
    private readonly string _folder;
    private ScreenPainter _painter = null!;

    public UpgradesProbe(string folder)
    {
        _folder = folder;
        _ = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 320, PreferredBackBufferHeight = 240, GraphicsProfile = Microsoft.Xna.Framework.Graphics.GraphicsProfile.HiDef };
    }

    protected override void LoadContent() => _painter = new ScreenPainter(GraphicsDevice, ScreenView.Fit(HudLayout.DesignWidth, HudLayout.DesignHeight));

    protected override void Update(GameTime gameTime)
    {
        for (var tier = 1; tier <= DormCustomization.TopTier; tier++)
        {
            var room = At(ZoneId.DormRoom, 7.5f, 5.5f);
            (room.Dorm.StudyDeskTier, room.Dorm.PunchingBagTier) = (tier, tier);
            Save($"dorm-tier-{tier}", room);
        }
        foreach (var hour in new[] { 12, 21 })
        {
            var room = At(ZoneId.DormRoom, 7.5f, 5.5f, hour);
            (room.Dorm.StudyDeskTier, room.Dorm.PunchingBagTier) = (DormCustomization.TopTier, DormCustomization.TopTier);
            room.Dorm.OwnedDecorIds = [.. DormCustomization.PlaceableSpecs.Select(s => s.ItemId)];
            foreach (var (kind, x, y) in new[] { (PropKind.FairyLights, 2, 1), (PropKind.HonorRibbonShelf, 4, 1), (PropKind.RecitalPoster, 0, 6), (PropKind.ChamomilePot, 7, 2), (PropKind.BunnyCushion, 9, 4), (PropKind.DormLamp, 8, 2) })
                if (!DormCustomization.TryPlaceItem(room, kind, x, y, out var message)) Console.WriteLine($"{kind}: {message}");
            (room.ToastMessage, room.ToastTimer) = (null, 0f);
            Save($"dorm-decor-{hour}", room);
        }

        foreach (var honor in Enum.GetValues<HonorTier>())
        {
            var state = At(ZoneId.ClassroomsHallway, 4.5f, 12.2f, players: honor == HonorTier.HonorRoll ? 2 : 1);
            Grade(state, honor);
            AcademicRecordSystem.Apply(state, 0, new GradesRequest { Open = true });
            Save($"card-{honor}-pencil", state);
            AcademicRecordSystem.Apply(state, 0, new GradesRequest());
            AcademicRecordSystem.IssueReportCard(state);
            SchoolLifeSystems.OpenReportCard(state, 0, ReportView.Issued);
            Save($"card-{honor}-stamped", state);
            SchoolLifeSystems.CloseSession(state, 0);
            if (honor >= HonorTier.HonorRoll) CampusUpgrades.SetTier(state, CampusUpgradeKind.HallwayPlanters, 2);
            Save($"hall-{honor}", state);
            state.LocalPlayer.WorldX = 3f;
            state.LocalPlayer.WorldY = 11.2f;
            RpgSimulation.Interact(state, 0, []);
            Save($"plaque-{honor}", state);
        }
        Exit();
    }

    private static GameState At(ZoneId zone, float x, float y, int hour = 12, int players = 1)
    {
        var state = RpgSimulation.CreateNewCampaign(players > 1 ? MultiplayerMode.Host : MultiplayerMode.Solo, "Sam", players > 1 ? "Christopher Moltisanti" : null);
        state.Scene = null;
        StateDials.SetTime(state, hour * 60);
        foreach (var player in state.Players) (player.Zone, player.WorldX, player.WorldY, player.IsConnected) = (zone, x + player.PlayerId * 1.4f, y, true);
        return state;
    }

    private static void Grade(GameState state, HonorTier honor)
    {
        var scores = honor switch { HonorTier.DeansList => new[] { 98f, 94f, 91f, 96f }, HonorTier.HonorRoll => [91f, 88f, 79f, 94f], HonorTier.GoodStanding => [84f, 78f, 70f, 86f], _ => [66f, 73f, 52f, 74f] };
        foreach (var subject in Enum.GetValues<SubjectId>()) state.Grades.Scores[subject] = scores[(int)subject];
    }

    private void Save(string name, GameState state)
    {
        var (cameraX, cameraY) = WorldCamera.Target(state);
        var talk = new Conversation();
        talk.Update(state, 1f / 60f);
        talk.Finish();
        _painter.Paint(state, talk, cameraX, cameraY, time: 1f);
        using var file = File.Create(Path.Combine(_folder, name + ".png"));
        _painter.Picture.SaveAsPng(file, _painter.Picture.Width, _painter.Picture.Height);
        Console.WriteLine($"saved {name}.png");
    }
}
