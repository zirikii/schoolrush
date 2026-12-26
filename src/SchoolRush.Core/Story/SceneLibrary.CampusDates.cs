using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

/// <summary>
/// The four dates that can be had again and again. Each place has one shape, and the four people each have their own words
/// for it, so every beat only plays for the one who came.
/// </summary>
public static partial class SceneLibrary
{
    private const string RowsStop = "stop_rows", HutchStop = "stop_hutch", WillowStop = "stop_willow";

    /// <summary>Where the two of them sit or stand, how they come in, and where a co-op partner keeps watch.</summary>
    private sealed record DateFloor(ZoneId Zone, ScenePoint GuestFrom, ScenePoint YouFrom, ScenePoint Guest, ScenePoint You, ScenePoint LookOut);

    private static readonly DateFloor GardenBench = new(ZoneId.SchoolGarden, new(12.0f, 7.9f), new(13.4f, 7.9f), new(15.95f, 5.75f), new(17.05f, 5.75f), new(18.8f, 7.9f));
    private static readonly DateFloor RoofCrate = new(ZoneId.Rooftop, new(11.8f, 6.3f), new(15.2f, 6.3f), new(12.5f, 4.6f), new(14.5f, 4.6f), new(16.8f, 6.6f));
    private static readonly DateFloor StageFront = new(ZoneId.MusicRoom, new(11.6f, 5.9f), new(15.2f, 5.9f), new(12.5f, 3.9f), new(14.6f, 3.9f), new(9.2f, 5.4f));
    private static readonly DateFloor WillowShade = new(ZoneId.Courtyard, new(16.9f, 7.6f), new(20.2f, 7.6f), new(17.6f, 5.6f), new(19.9f, 5.6f), new(15.2f, 7.4f));

    private static SceneScript DateScript(Func<NpcId, IEnumerable<SceneBeat>> withGuest) =>
        new(MusicTrack.ClassroomStudy, null, [.. RomanceSystem.Candidates.SelectMany(id => withGuest(id).Select(beat => For(id, beat)))]) { KeepsStamina = true };

    private static SceneBeat For(NpcId id, SceneBeat beat)
    {
        var also = beat.When;
        return beat with { When = state => RomanceDates.Guest(state) == id && also?.Invoke(state) != false };
    }

    private static string KeyFor(NpcId id) => id switch
    {
        NpcId.MsMercer => Mercer,
        NpcId.MrPembrook => Pembrook,
        NpcId.Clara => Clara,
        NpcId.Julian => Julian,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    private static SceneScript GardenStroll() => DateScript(id =>
    {
        var (who, says, stops) = (KeyFor(id), DateTalk.Of(DateSpot.GardenStroll, id), DateTalk.Stroll(id));
        Say At(string stop, string line) => new(who, line) { When = state => state.Scene?.Found == stop };
        return
        [
            .. Arrive(GardenBench, who, "Garden Stroll", "Officially, a soil survey."),
            new Act(s =>
            {
                s.MarkSpot(RowsStop, 9.5f, 9.0f);
                s.MarkSpot(HutchStop, 15.6f, 8.6f);
                s.MarkSpot(WillowStop, 20.4f, 6.3f);
            }),
            new Say(who, says.Arrive),
            LookOutLine("I'm the look-out. If anybody asks, I'm counting worms. Go on. I'm not listening."),
            new TalkTo("Stroll to the beds, the pen or the willow  [{talk}]", RowsStop, HutchStop, WillowStop) { Pace = 0.75f, LeaderOnly = true, EachTick = (s, dt) => s.Follow(who, dt) },
            new Act(s => s.Watch(s.Actor(who), s.Leader)),
            At(RowsStop, stops.Rows), At(HutchStop, stops.Hutch), At(WillowStop, stops.Willow),

            new Fade(1f, 0.5f),
            new Act(s =>
            {
                s.CutTo(GardenBench.Zone, GardenBench.You, GardenBench.LookOut, Direction.S);
                foreach (var stop in new[] { RowsStop, HutchStop, WillowStop }) s.Remove(stop);
                s.Place(who, GardenBench.Guest.X, GardenBench.Guest.Y).Seated = true;
                s.Scene.LeaderSits = true;
            }),
            new Fade(0f, 0.6f),
            .. TalkItOver(DateSpot.GardenStroll, id, who, says),
            .. GoHome(GardenBench, who)
        ];
    });

    private static SceneScript RooftopTea() => DateScript(id =>
    {
        var (who, says) = (KeyFor(id), DateTalk.Of(DateSpot.RooftopTea, id));
        string[] pours = ["Warm the pot", "Four minutes...", "Pour!"];
        return
        [
            .. Arrive(RoofCrate, who, "Rooftop Tea", "Officially, a drainage inspection."),
            new Say(who, says.Arrive),
            LookOutLine("I'll take the stairs. One knock for a teacher, two for a biscuit."),
            .. SitDown(RoofCrate, who),
            .. TellATale(DateSpot.RooftopTea, id, who, says),
            new KeepTime("Pour the tea: tap [{talk}] in the middle", pours.Length, 0.7f, (s, hit) =>
            {
                s.Callout(13.5f, 3.7f, pours[hit - 1], "#FFF6E4");
                s.Effect(hit < pours.Length ? SceneEffectKind.Splash : SceneEffectKind.Stars, 13.5f, 4.1f, 0.8f);
            }),
            new Pause(0.6f),
            .. AskAndAnswer(DateSpot.RooftopTea, id, who, says),
            .. GoHome(RoofCrate, who)
        ];
    });

    private static SceneScript MusicDuet() => DateScript(id =>
    {
        var (who, says) = (KeyFor(id), DateTalk.Of(DateSpot.MusicDuet, id));
        string[] count = ["Two...", "three...", "four...", "Together!"];
        return
        [
            .. Arrive(StageFront, who, "Music Room Duet", "Officially, a sound check."),
            new Say(who, says.Arrive),
            LookOutLine("I'll be the audience. I've been told I'm a very good one. I hardly rustle."),
            new Walk(who, StageFront.Guest) { Speed = 2.6f },
            new Carry((s, player) => player == s.Leader ? StageFront.You : new(player.WorldX, player.WorldY), 2.6f),
            new Walk(who) { Wait = true },
            new Act(s => (s.Actor(who).Facing, s.Leader.Facing) = (Direction.E, Direction.W)),
            .. TellATale(DateSpot.MusicDuet, id, who, says),
            new Act(s => (s.Actor(who).Facing, s.Leader.Facing) = (Direction.S, Direction.S)),
            new KeepTime("Play it together: tap [{talk}] in the middle", count.Length, 0.85f, (s, hit) =>
            {
                var from = hit % 2 == 1 ? s.Leader.WorldX : s.Actor(who).X;
                for (var i = 0; i < hit; i++) s.Effect(SceneEffectKind.Note, from - 0.6f + i * 0.4f, 2.4f - i % 2 * 0.3f, 1.2f);
                if (hit == count.Length) for (var i = 0; i < 4; i++) s.Effect(SceneEffectKind.Stars, 12f + i, 2.6f - i % 2 * 0.4f, 0.8f);
                s.Callout(13.5f, 2.5f, count[hit - 1], hit == count.Length ? "#F28C52" : "#F6D476");
            }),
            new Pause(0.7f),
            new Act(s => (s.Actor(who).Facing, s.Leader.Facing) = (Direction.E, Direction.W)),
            .. AskAndAnswer(DateSpot.MusicDuet, id, who, says),
            .. GoHome(StageFront, who)
        ];
    });

    private static SceneScript WillowPicnic() => DateScript(id =>
    {
        var (who, says) = (KeyFor(id), DateTalk.Of(DateSpot.WillowPicnic, id));
        return
        [
            .. Arrive(WillowShade, who, "Willow Picnic", "Officially, litter duty."),
            new Say(who, says.Arrive),
            LookOutLine("I'll walk up and down looking responsible. Save me a crust."),
            .. SitDown(WillowShade, who),
            .. TellATale(DateSpot.WillowPicnic, id, who, says),
            new Act(s => DropLeaves(s, 5)),
            new KeepTime("Catch the falling leaves: tap [{talk}] in the middle", 3, 0.75f, (s, hit) =>
            {
                s.Callout(s.Leader.WorldX, s.Leader.WorldY - 1.1f, hit < 3 ? $"Caught {hit}!" : "All three!", "#F6D476");
                DropLeaves(s, 4);
            }),
            new Pause(0.6f),
            .. AskAndAnswer(DateSpot.WillowPicnic, id, who, says),
            .. GoHome(WillowShade, who)
        ];

        static void DropLeaves(SceneStage stage, int count)
        {
            for (var i = 0; i < count; i++) stage.Effect(SceneEffectKind.Leaf, 17.2f + i * 3.4f / count, 2.9f + i % 3 * 0.35f, 2.2f + i % 2 * 0.6f);
        }
    });

    private static IEnumerable<SceneBeat> Arrive(DateFloor floor, string who, string title, string cover) =>
    [
        new Fade(1f, 0.5f),
        new Act(s =>
        {
            s.CutTo(floor.Zone, floor.YouFrom, floor.LookOut, Direction.W);
            (s.Scene.JustTheCast, s.Scene.TableIsSet) = (true, true);
            s.Place(who, floor.GuestFrom.X, floor.GuestFrom.Y, Direction.E);
            s.Caption(title, cover);
        }),
        new Fade(0f, 0.7f)
    ];

    private static Say LookOutLine(string line) => new(Partner, line) { When = InCoop };

    private static IEnumerable<SceneBeat> SitDown(DateFloor floor, string who) =>
    [
        new Walk(who, floor.Guest) { Speed = 2.6f },
        new Carry((s, player) => player == s.Leader ? floor.You : new(player.WorldX, player.WorldY), 2.6f),
        new Walk(who) { Wait = true },
        new Act(s =>
        {
            (s.Actor(who).Facing, s.Actor(who).Seated) = (Direction.S, true);
            (s.Leader.Facing, s.Scene.LeaderSits) = (Direction.S, true);
        }),
        new Pause(0.4f)
    ];

    private static IEnumerable<SceneBeat> TalkItOver(DateSpot spot, NpcId id, string who, DateTalk.Outing says) =>
        [.. TellATale(spot, id, who, says), .. AskAndAnswer(spot, id, who, says)];

    private static IEnumerable<SceneBeat> TellATale(DateSpot spot, NpcId id, string who, DateTalk.Outing says)
    {
        bool IsNew(GameState state) => RomanceSystem.Of(state, state.Scene!.LeaderId, id).Dates.GetValueOrDefault(spot) % 2 == 0;
        return [new Say(who, says.Tale) { When = IsNew }, new Say(who, says.NextTale) { When = state => !IsNew(state) }];
    }

    private static IEnumerable<SceneBeat> AskAndAnswer(DateSpot spot, NpcId id, string who, DateTalk.Outing says)
    {
        var options = says.Answers.Select((a, i) => new SceneChoice(a.Answer, $"date_{spot}_{id}_{i + 1}".ToLowerInvariant())).ToArray();
        bool IsFond(GameState state) => RomanceSystem.BondWith(state, state.Scene!.LeaderId, id) is Bond.Sweetheart or Bond.Partner;
        return
        [
            // They asked this last time as well, and only today's answer counts.
            new Act(s => s.State.WorldFlags.RemoveWhere(f => options.Any(o => o.Flag == f))),
            new Choose(who, says.Question, options),
            .. says.Answers.Select((a, i) => new Say(who, a.Reply) { When = Chose(options[i].Flag) }),
            new Act(RomanceDates.Reward),
            new Pause(1.2f),
            new Say(who, says.Fond) { When = IsFond },
            new Say(who, says.Friendly) { When = state => !IsFond(state) }
        ];
    }

    /// <summary>In the dark everything is packed up and everyone goes back to their day, so the lights come up on an ordinary afternoon.</summary>
    private static IEnumerable<SceneBeat> GoHome(DateFloor floor, string who) =>
    [
        new Fade(1f, 0.7f),
        new Act(s =>
        {
            s.Remove(who);
            (s.Scene.JustTheCast, s.Scene.TableIsSet, s.Scene.LeaderSits) = (false, false, false);
            RomanceDates.PassTheTime(s.State);
            RpgSimulation.RefreshNpcSchedules(s.State);
            s.CutTo(floor.Zone, s.OpenFloor(floor.Zone, floor.YouFrom.X, floor.YouFrom.Y), s.OpenFloor(floor.Zone, floor.LookOut.X, floor.LookOut.Y), Direction.S);
        }),
        new Fade(0f, 0.7f)
    ];
}
