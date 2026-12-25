using static SchoolRush.Core.SceneCast;

namespace SchoolRush.Core;

public static partial class SceneLibrary
{
    /// <summary>Where the camera waits by the gate, and where it can see the badge with the dog still out of the picture.</summary>
    private static ScenePoint GateShot => new(55.5f, 7.5f);
    private static ScenePoint BadgeShot => new(17f, 7.5f);
    private static ScenePoint DogShot => new(12.5f, 7.5f);

    private static ScenePoint KidsPlace => new(14.5f, 10.4f);

    private const float KidRuns = 3.4f;

    /// <summary>
    /// The film before the game: a sunny fairground, a small boy who runs the length of it to see the police dog, the badge,
    /// and why there is an officer inside the dog. It plays by itself in about half a minute.
    /// </summary>
    private static SceneBeat[] CivicDayMorning() =>
    [
        new Act(s => (s.Scene.Camera, s.Scene.Bars, s.Scene.Shade) = (GateShot, 1f, 1f)),
        new Fade(0f, 1.6f),
        new Act(s =>
        {
            s.Caption("Civic Day", "Willow Creek, Sunday morning");
            s.Send(Kid, KidRuns, new(59f, 8.7f), new(54f, 7.8f), new(42f, 7.8f), new(37.5f, 9.4f), new(24.5f, 9.4f), new(20f, 7.9f), new(16.4f, 8.6f), KidsPlace);
        }),
        new Narrate("Once a year, all of Willow Creek comes out to say thank you to the people who look after it.", 5.4f) { EachTick = FairgroundLife },
        new Pan(BadgeShot, 13.5f),
        new Narrate("There is a band. There is cotton candy. There are six kinds of pie, and an argument about each one.", 6.6f) { EachTick = FairgroundLife },
        new Act(s =>
        {
            const float stroll = 1.7f;
            s.Send(VisitorKey(1), stroll, new(25.6f, 8.5f), new(22.4f, 5.2f), new(22.4f, 5.3f));
            s.Send(VisitorKey(2), stroll, new(26.2f, 8.5f), new(23.7f, 5.2f), new(23.7f, 5.3f));
        }),
        new Narrate("And for one day only, the Mayor's Star Badge comes out of its glass case, where everybody can see it.", 6.9f) { EachTick = FairgroundLife },
        new Act(s =>
        {
            for (var i = 0; i < 3; i++) s.Effect(SceneEffectKind.Stars, s.Actor(Stand).X - 0.6f + i * 0.6f, s.Actor(Stand).Y - 1.5f + i % 2 * 0.4f, 1.6f + i * 0.3f);
            s.Actor(Thief).Facing = Direction.W;
        }),
        new Narrate("On Friday, somebody phoned the station. They said it would be gone by lunchtime.", 5f) { EachTick = FairgroundLife },
        new Pan(DogShot, 2.6f),
        new Carry((s, p) => p.PlayerId == s.Scene.LeaderId ? new(3.5f, 7.6f) : new(2.4f, 8.6f), 1.3f),
        new Act(s =>
        {
            foreach (var player in s.Players) player.Facing = Direction.S;
        }),
        new Narrate("So Chief Vance put her newest officer right beside it. Undercover. Where nobody would ever think to look.", 5.4f) { EachTick = FairgroundLife },
        new Act(s =>
        {
            foreach (var player in s.Players)
            {
                player.Facing = Direction.E;
                s.Effect(SceneEffectKind.Heart, player.WorldX, player.WorldY - 1.7f, 1.6f);
            }
            BringTheKidAlong(s);
        }),
        new Pan(null, 1f)
    ];

    /// <summary>A last quiet moment at the badge: somebody wants a photo with the dog.</summary>
    private static SceneBeat[] PhotoWithTheDog() =>
    [
        new Walk(ProudVisitor) { To = s => [s.BesideLeader(ProudVisitor)], Wait = true, Speed = 2.6f },
        new Act(s => s.Meet(ProudVisitor)),
        new Say(ProudVisitor, "Excuse me, Officer Dog? One photo, for my gran. She cried at the parade, and we haven't had the parade yet."),
        new Act(s =>
        {
            s.Leader.Facing = s.Actor(ProudVisitor).Facing = Direction.S;
            s.Effect(SceneEffectKind.Stars, s.Leader.WorldX, s.Leader.WorldY - 1.6f, 1.1f);
            s.Callout(s.Leader.WorldX, s.Leader.WorldY - 1f, "*click*", "#FFF6E4");
            s.Events.Add(SimSoundEvent.Interact);
        }),
        new Pause(1.1f),
        new Act(s => s.Meet(ProudVisitor)),
        new Say(ProudVisitor, "Oh, that's lovely. You didn't even blink."),
        new Walk(ProudVisitor, new ScenePoint(11.2f, 10.6f)) { Speed = 2.6f },
        new Pause(1.4f)
    ];

    /// <summary>The band warms up, and people look round as a small boy runs past them.</summary>
    private static void FairgroundLife(SceneStage stage, float dt)
    {
        const float noteEvery = 0.45f, passing = 2f;
        var beat = (int)(stage.Scene.BeatTime / noteEvery);
        if (beat != (int)((stage.Scene.BeatTime - dt) / noteEvery))
        {
            var player = stage.Actor(Band[beat % Band.Length].Who);
            stage.Effect(SceneEffectKind.Note, player.X + 0.5f, player.Y - 1.5f, 1.4f);
        }

        var kid = stage.Actor(Kid);
        if (kid.Path.Count == 0) return;
        foreach (var (row, x, y, _, hello, _) in Visitors)
        {
            var visitor = stage.Actor(VisitorKey(row));
            if (visitor.Path.Count > 0 || MathF.Abs(kid.X - x) > passing) continue;
            visitor.Facing = kid.Y > y ? Direction.S : Direction.N;
            if (hello.Length > 0 && kid.X <= x && kid.X + kid.Speed * dt > x) stage.Shout(visitor, hello);
        }
        const float callsOutAt = 67f;
        if (kid.X <= callsOutAt && kid.X + kid.Speed * dt > callsOutAt) stage.Shout(kid, "Where's the DOG?!");
    }

    /// <summary>For anyone who hurried through the film: the boy is still far off, so he turns up at the edge of the picture.</summary>
    private static void BringTheKidAlong(SceneStage stage)
    {
        const float outOfSight = 26.5f;
        if (stage.Actor(Kid) is not { X: > outOfSight } kid) return;
        (kid.X, kid.Y) = (outOfSight, 9.4f);
        stage.Send(Kid, KidRuns, new(24.5f, 9.4f), new(20f, 7.9f), new(16.4f, 8.6f), KidsPlace);
    }
}
