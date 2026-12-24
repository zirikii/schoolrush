using SchoolRush.Core;

namespace SchoolRush.PlaytestProbe;

/// <summary>Plays every Act 1 fight many times with imperfect scripted players and prints win rates.</summary>
internal static class FightProbe
{
    private const float Dt = 1f / 60f;
    private const float TimeLimitSeconds = 180f;

    private readonly record struct Bout(string Name, CombatEncounterId Id, int CombatLevel)
    {
        /// <summary>The scene answers and training that change this fight.</summary>
        public string[] Flags { get; init; } = [];
        public SceneId[] Trained { get; init; } = [];
    }

    private static readonly Bout[] Bouts =
    [
        new("first Rocco", CombatEncounterId.EarlyBullyAmbush, 1),
        new("roof, untrained", CombatEncounterId.RooftopShowdown, 2),
        new("roof, untrained", CombatEncounterId.RooftopShowdown, 3),
        .. StoryPlan.Training.Select(left => new Bout($"roof, no {left.Friend}", CombatEncounterId.RooftopShowdown, 3)
        {
            Trained = [.. StoryPlan.Training.Where(t => t.Friend != left.Friend).Select(t => t.Scene)]
        }),
        new("shed, sneaking in", CombatEncounterId.GangHangoutRaid, 3),
        new("shed, sneaking in", CombatEncounterId.GangHangoutRaid, 4),
        new("shed, front door", CombatEncounterId.GangHangoutRaid, 3) { Flags = [SceneLibrary.ShedFrontDoorFlag] },
        new("shed, front door", CombatEncounterId.GangHangoutRaid, 4) { Flags = [SceneLibrary.ShedFrontDoorFlag] },
        new("fair", CombatEncounterId.SchoolFairFinale, 4),
        new("fair", CombatEncounterId.SchoolFairFinale, 5)
    ];

    public static void Run(int rounds)
    {
        Console.WriteLine($"fight                lvl bot      win%  seconds  hp-left  enemy-hp-left   ({rounds} rounds each)");
        foreach (var bout in Bouts)
        {
            foreach (var skill in BotSkill.All)
            {
                var wins = 0;
                float seconds = 0f, hp = 0f, enemyHp = 0f;
                for (var seed = 0; seed < rounds; seed++)
                {
                    var r = Play(bout, skill, seed);
                    if (r.Won) wins++;
                    seconds += r.Seconds;
                    hp += r.PlayerHp;
                    enemyHp += r.EnemyHp;
                }
                Console.WriteLine($"{bout.Name,-20} {bout.CombatLevel,3} {skill.Name,-8} {100f * wins / rounds,4:0}  {seconds / rounds,7:0.0}  {100f * hp / rounds,6:0}%  {100f * enemyHp / rounds,6:0}%");
            }
        }
    }

    /// <summary>Plays the whole story with real fights and prints how each fight went, defeats included.</summary>
    public static int RunCampaign(int campaigns)
    {
        const float longestCampaignSeconds = 3600f;
        var stuck = 0;
        Console.WriteLine($"{"bot",-8} {"seed",4} {"answer",6}  minutes  fights (seconds, health left)");
        foreach (var skill in BotSkill.All)
        {
            for (var seed = 0; seed < campaigns; seed++)
            {
                var answer = seed % 3;
                var state = RpgSimulation.CreateNewCampaign();
                SceneDirector.StartOpening(state);
                var player = new AutoPlayer(state, skill, seed) { Pick = _ => answer, LeftOut = StoryPlan.Training[seed % 4].Friend };
                var finished = player.PlayUntil(s => s.Act1Victory is { Showing: false }, longestCampaignSeconds);
                if (!finished) stuck++;
                var fights = string.Join("  ", player.Fights.Select(f => $"{f.Id} {(f.Won ? $"won {f.Seconds:0}s {100f * f.HealthLeft:0}%" : $"lost {f.Seconds:0}s")}"));
                Console.WriteLine($"{skill.Name,-8} {seed,4} {answer + 1,6}  {player.Seconds / 60f,7:0.0}  {fights}{(finished ? "" : $"  STUCK at {StoryRunner.Describe(state)}")}");
            }
        }
        return stuck == 0 ? 0 : 1;
    }

    private static (bool Won, float Seconds, float PlayerHp, float EnemyHp) Play(Bout bout, BotSkill skill, int seed)
    {
        var state = RpgSimulation.CreateNewCampaign();
        state.WorldFlags.UnionWith(bout.Flags);
        foreach (var scene in bout.Trained) state.SceneDays[scene] = 1;
        while (SkillSystem.GetLevel(state, SkillId.Combat) < bout.CombatLevel) SkillSystem.AwardXp(state, SkillId.Combat, 5);
        var events = new List<SimSoundEvent>();
        var combat = CombatSystem.StartEncounter(state, bout.Id, 0, events);
        var player = state.GetPlayer(0);
        player.Hp = player.MaxHp;

        var nudge = new Random(seed);
        var zone = WillowCreekWorld.GetZone(combat.Zone);
        (player.WorldX, player.WorldY) = ZoneCollision.NearestFree(
            zone, player.WorldX + (float)(nudge.NextDouble() - 0.5), player.WorldY + (float)(nudge.NextDouble() - 0.5), ZoneCollision.GetColliders(zone, state));

        var bot = new CombatBot(skill, seed);
        var t = 0f;
        var lastPlayerHp = player.Hp;
        for (; combat.Active && t < TimeLimitSeconds; t += Dt)
        {
            if (player.Hp > 0f) lastPlayerHp = player.Hp;
            RpgSimulation.Step(state, new Dictionary<int, RpgInputState> { [0] = bot.Next(state, 0, Dt) }, Dt, events, minutesPerSecond: 0f);
            events.Clear();
        }

        var won = !combat.Active && combat.LastOutcomeVictory;
        return (won, t, won ? lastPlayerHp / player.MaxHp : 0f, combat.Enemies.Sum(e => e.Hp) / combat.Enemies.Sum(e => e.MaxHp));
    }
}
