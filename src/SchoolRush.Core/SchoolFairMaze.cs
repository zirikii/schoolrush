namespace SchoolRush.Core;

public sealed class MarchingBandUnit
{
    public string Id { get; set; } = "";
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public float MinX { get; set; }
    public float MaxX { get; set; }
    public float Speed { get; set; } = 3.2f;
    public int Dir { get; set; } = 1;
    public float HitCooldown { get; set; }
}

public sealed class ShortcutBeacon
{
    public float WorldX { get; set; }
    public float WorldY { get; set; }
    public Direction PointDir { get; set; } = Direction.N;
}

public sealed class FairMazeState
{
    public List<MarchingBandUnit> MarchingBands { get; set; } = [];
    public List<ShortcutBeacon> DannyShortcuts { get; set; } = [];
    public float DunkTankX { get; set; } = 13.0f;
    public float DunkTankY { get; set; } = 5.0f;
    public float DunkTankCooldown { get; set; }
    /// <summary>The tank ignores passers-by until this runs out, so nobody is soaked before the fight starts.</summary>
    public float DunkTankHoldTimer { get; set; }
    public float DunkSplashTimer { get; set; }
    public float ConfettiCannonX { get; set; } = 13.0f;
    public float ConfettiCannonY { get; set; } = 11.5f;
    /// <summary>Seconds until the cannon is loaded again, or 0 when it is ready to fire.</summary>
    public float ConfettiTimer { get; set; }
    public float ConfettiBurstTimer { get; set; }
    public float RoccoHoldTimer { get; set; } = 5.0f;
    public int ReinforcementsBlocked { get; set; }
}

public sealed class Act1VictorySummary
{
    public bool Showing { get; set; } = true;
    public int DaysSpent { get; set; }
    public int WeekReached { get; set; }
    public int CoverBlownCount { get; set; }
    public int CluesCollected { get; set; }
    public int EnemiesDefeated { get; set; }
    public int GadgetsUsed { get; set; }
    public int TagTeamAssists { get; set; }
    public Dictionary<SkillId, int> SkillLevels { get; set; } = [];
    public List<string> TopFriendships { get; set; } = [];
    public string NextActTeaser { get; set; } =
        "NEXT TIME: Chief Vance would like to know how you feel about boats. Somebody at Harbourview International Academy keeps sinking them, and Uncle Lou has already bought the hat.";
}

/// <summary>
/// Authoritative map builder, dynamic hazards (marching band, dunk tank, confetti cannon),
/// ally cameos (Danny, Rocco, Uncle Lou), and victory summary for the Milestone 9 School Fair Maze Finale.
/// </summary>
public static class SchoolFairMaze
{
    public const int Width = 26;
    public const int Height = 18;

    /// <summary>How close the marching band has to come to bump somebody.</summary>
    public const float BandReach = 0.95f;
    /// <summary>How near the tank an enemy sets it off.</summary>
    public const float DunkPadRadius = 1.35f;
    public const float BurstRadius = 4.5f;
    /// <summary>How far in front of the cannon the middle of its burst is.</summary>
    public const float BurstAhead = 1.5f;
    /// <summary>Before the last round the cannon is only a nice surprise. Loading it takes this long.</summary>
    private const float EarlyLoadSeconds = 20f;

    public static ZoneDefinition BuildZone()
    {
        var tiles = new ZoneTileKind[Width * Height];
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var border = x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
                if (border)
                {
                    tiles[y * Width + x] = ZoneTileKind.HedgeWall;
                }
                else if (y == 1)
                {
                    tiles[y * Width + x] = ZoneTileKind.BrickWall;
                }
                else if (x is >= 11 and <= 14 || y is >= 8 and <= 10 || y is 4 or 14)
                {
                    tiles[y * Width + x] = ZoneTileKind.CobblePath;
                }
                else
                {
                    tiles[y * Width + x] = IsTrodden(x, y) ? ZoneTileKind.FairGround : ZoneTileKind.Grass;
                }
            }
        }

        // Funhouse mirror maze dividers creating readable flanks and shortcuts
        for (var x = 5; x <= 8; x++) tiles[6 * Width + x] = ZoneTileKind.MirrorWall;
        for (var x = 17; x <= 20; x++) tiles[6 * Width + x] = ZoneTileKind.MirrorWall;
        for (var y = 11; y <= 13; y++)
        {
            tiles[y * Width + 7] = ZoneTileKind.MirrorWall;
            tiles[y * Width + 18] = ZoneTileKind.MirrorWall;
        }

        return new ZoneDefinition
        {
            Id = ZoneId.SchoolFairMaze,
            DisplayName = "Autumn School Fair Maze",
            Subtitle = "Act 1 Finale - Funhouse Mirrors, Dunk Tank & Confetti Chaos",
            Width = Width,
            Height = Height,
            IsIndoor = false,
            IsSafeZone = false,
            DefaultSpawnX = 12.5f,
            DefaultSpawnY = 15.4f,
            Tiles = tiles,
            Portals =
            [
                new ZonePortal
                {
                    Id = "fair_exit_to_courtyard",
                    Label = "Return to Willow Courtyard",
                    TileX = 12,
                    TileY = 16,
                    TileW = 2,
                    TileH = 1,
                    TargetZone = ZoneId.Courtyard,
                    TargetX = WillowCreekWorld.FairArchFront.X,
                    TargetY = WillowCreekWorld.FairArchFront.Y,
                    TargetFacing = Direction.N,
                    RequiredFlag = "act1_complete",
                    LockedMessage = "Viper is still in here somewhere, and he's got the badge!"
                }
            ],
            Props =
            [
                new ZoneProp
                {
                    Id = "fair_cotton_west",
                    Kind = PropKind.CottonCandyStall,
                    Label = "Cotton-Candy Stall",
                    Hint = "Sweet sticky cover",
                    TileX = 2,
                    TileY = 3,
                    Interactive = false
                },
                new ZoneProp
                {
                    Id = "fair_cotton_east",
                    Kind = PropKind.CottonCandyStall,
                    Label = "Popcorn & Candy Booth",
                    Hint = "Fairground snack stand",
                    TileX = 22,
                    TileY = 3,
                    Interactive = false
                },
                new ZoneProp
                {
                    Id = "fair_mirror_north",
                    Kind = PropKind.FunhouseMirror,
                    Label = "Funhouse Mirror",
                    Hint = "Makes everybody look like they're up to something",
                    TileX = 3,
                    TileY = 11,
                    Interactive = false
                },
                new ZoneProp
                {
                    Id = "fair_mirror_east",
                    Kind = PropKind.FunhouseMirror,
                    Label = "Funhouse Mirror",
                    Hint = "Distorts reflections",
                    TileX = 21,
                    TileY = 11,
                    Interactive = false
                },
                new ZoneProp
                {
                    Id = "fair_dunk_tank",
                    Kind = PropKind.DunkTank,
                    Label = "Dunk Tank Target",
                    Hint = "Splash nearby enemies!",
                    TileX = 12,
                    TileY = 4,
                    Interactive = true
                },
                new ZoneProp
                {
                    Id = "fair_confetti_cannon",
                    Kind = PropKind.ConfettiCannon,
                    Label = "Uncle Lou's Confetti Cannon",
                    Hint = "Blast confetti to stun Viper!",
                    TileX = 12,
                    TileY = 11,
                    Facing = Direction.N,
                    Interactive = true
                }
            ]
        };
    }

    /// <summary>Grass that a day of visitors has worn away: round the stalls, and along both sides of the mirrors.</summary>
    private static bool IsTrodden(int x, int y)
    {
        var fromEdge = Math.Min(x, Width - 1 - x);
        return fromEdge <= 5 && y is >= 2 and <= 5
               || fromEdge is >= 4 and <= 9 && y is >= 5 and <= 7
               || fromEdge is >= 2 and <= 8 && y is >= 11 and <= 13;
    }

    public static FairMazeState CreateInitialState() => new()
    {
        MarchingBands =
        [
            new MarchingBandUnit { Id = "band_north", WorldX = 5.5f, WorldY = 8.4f, MinX = 3.0f, MaxX = 10.5f, Speed = 3.1f, Dir = 1 },
            new MarchingBandUnit { Id = "band_south", WorldX = 20.5f, WorldY = 14.3f, MinX = 15.0f, MaxX = 22.5f, Speed = 3.4f, Dir = -1 }
        ],
        DannyShortcuts =
        [
            new ShortcutBeacon { WorldX = 9.8f, WorldY = 12.2f, PointDir = Direction.N },
            new ShortcutBeacon { WorldX = 16.0f, WorldY = 12.2f, PointDir = Direction.N },
            new ShortcutBeacon { WorldX = 12.8f, WorldY = 7.4f, PointDir = Direction.N }
        ],
        DunkTankHoldTimer = 3.0f,
        RoccoHoldTimer = 7.5f
    };

    public static void Step(GameState state, CombatState combat, float dt, List<SimSoundEvent> events)
    {
        var maze = combat.FairMaze;
        if (maze == null) return;

        if (maze.DunkTankCooldown > 0f) maze.DunkTankCooldown = Math.Max(0f, maze.DunkTankCooldown - dt);
        if (maze.DunkTankHoldTimer > 0f) maze.DunkTankHoldTimer = Math.Max(0f, maze.DunkTankHoldTimer - dt);
        if (maze.DunkSplashTimer > 0f) maze.DunkSplashTimer = Math.Max(0f, maze.DunkSplashTimer - dt);
        if (maze.ConfettiBurstTimer > 0f) maze.ConfettiBurstTimer = Math.Max(0f, maze.ConfettiBurstTimer - dt);
        maze.ConfettiTimer = Math.Max(0f, maze.ConfettiTimer - dt);

        // 1. Roaming marching band parades bump players & enemies with brass slapstick knockback
        foreach (var band in maze.MarchingBands)
        {
            if (band.HitCooldown > 0f) band.HitCooldown = Math.Max(0f, band.HitCooldown - dt);
            band.WorldX += band.Dir * band.Speed * dt;
            if (band.WorldX >= band.MaxX)
            {
                band.WorldX = band.MaxX;
                band.Dir = -1;
            }
            else if (band.WorldX <= band.MinX)
            {
                band.WorldX = band.MinX;
                band.Dir = 1;
            }

            if (band.HitCooldown > 0f) continue;

            foreach (var p in state.Players)
            {
                if (p.Zone != ZoneId.SchoolFairMaze) continue;
                var pc = combat.GetOrCreatePlayerCombat(p.PlayerId);
                if (pc.Downed || pc.InvulnTimer > 0f) continue;
                if (CombatSystem.Hypot(p.WorldX - band.WorldX, p.WorldY - band.WorldY) < BandReach)
                {
                    pc.KnockbackVx += band.Dir * 6.5f;
                    pc.KnockbackVy += p.WorldY < band.WorldY ? -4.0f : 4.0f;
                    pc.InvulnTimer = 0.45f;
                    band.HitCooldown = 0.7f;
                    RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, p.WorldX, p.WorldY - 0.6f, "HONK! TUBA BUMP!", "#F5C95B");
                    CombatSystem.AddTrauma(combat, 0.22f);
                    events.Add(SimSoundEvent.PlayerHurt);
                }
            }

            foreach (var enemy in combat.Enemies)
            {
                if (!enemy.IsAlive) continue;
                if (CombatSystem.Hypot(enemy.WorldX - band.WorldX, enemy.WorldY - band.WorldY) < BandReach)
                {
                    enemy.KnockbackVx += band.Dir * 7.0f;
                    enemy.StunTimer = Math.Max(enemy.StunTimer, 0.8f);
                    band.HitCooldown = 0.7f;
                    RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, enemy.WorldX, enemy.WorldY - 0.6f, "MARCHING BAND BONK!", "#F5C95B");
                    events.Add(SimSoundEvent.EnemyHit);
                }
            }
        }

        // 2. Dunk tank hazard splashes any enemy lured onto the central target pad
        if (maze.DunkTankCooldown <= 0f && maze.DunkTankHoldTimer <= 0f)
        {
            foreach (var enemy in combat.Enemies)
            {
                if (!enemy.IsAlive || enemy.IsDecoy) continue;
                if (CombatSystem.Hypot(enemy.WorldX - maze.DunkTankX, enemy.WorldY - maze.DunkTankY) < DunkPadRadius)
                {
                    TriggerDunkTank(state, combat, events);
                    break;
                }
            }
        }

        // 3. Rocco, and Ms. Mercer if she knows, keep the rest of the crew outside
        maze.RoccoHoldTimer -= dt;
        if (maze.RoccoHoldTimer <= 0f)
        {
            maze.RoccoHoldTimer = 9.0f;
            maze.ReinforcementsBlocked++;
            var mercersTurn = combat.Fair is { MercerAtTheGate: true } && maze.ReinforcementsBlocked % 2 == 0;
            var spot = mercersTurn ? FairRounds.MercerSpot : FairRounds.RoccoSpot;
            RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, spot.X, spot.Y - 1.1f, "BLOCKED!", "#F28C52");
            // Each of them says it once. After that they are busy.
            if (combat.Remarks.Count > 0 || maze.ReinforcementsBlocked != (mercersTurn ? 2 : 1)) return;
            if (mercersTurn) CombatRemarks.Say(combat, SceneCast.Mercer, "Detention. Yes, all of you. Form a line.", 3f);
            else CombatRemarks.Say(combat, SceneCast.Rocco, "None shall pass! I've always wanted to say that.", 3f);
        }
    }

    public static void TriggerDunkTank(GameState state, CombatState combat, List<SimSoundEvent> events)
    {
        var maze = combat.FairMaze;
        if (maze == null || maze.DunkTankCooldown > 0f) return;

        // Lou spent an evening teaching this student to fall over. He would hate to waste a splash.
        maze.DunkTankCooldown = StoryPlan.Played(state, SceneId.TrainWithLou) ? 5.0f : 7.0f;
        maze.DunkSplashTimer = 1.4f;
        combat.AreaEffects.Add(new CombatAreaEffect
        {
            Kind = AreaEffectKind.DunkSplash,
            WorldX = maze.DunkTankX,
            WorldY = maze.DunkTankY,
            Radius = 2.6f,
            Remaining = 1.4f,
            Duration = 1.4f
        });
        CombatSystem.AddTrauma(combat, 0.4f);
        events.Add(SimSoundEvent.GadgetThrow);
        RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, maze.DunkTankX, maze.DunkTankY - 0.5f, "SPLASH! DUNK TANK!", "#7EC8E3");

        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive) continue;
            if (CombatSystem.Hypot(enemy.WorldX - maze.DunkTankX, enemy.WorldY - maze.DunkTankY) <= 2.8f)
            {
                CombatSystem.DamageEnemy(combat, enemy, enemy.IsDecoy ? enemy.Hp : Math.Min(22f, enemy.Hp - 1f));
                if (enemy.IsDecoy) continue;
                enemy.StunTimer = Math.Max(enemy.StunTimer, 2.0f);
                enemy.SlowTimer = Math.Max(enemy.SlowTimer, 4.0f);
                var chalkCameOff = enemy.IsBoss && combat.Fair is { Post: FairPost.Lights };
                if (chalkCameOff) enemy.VulnerableTimer = Math.Max(enemy.VulnerableTimer, 4.5f);
                RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, enemy.WorldX, enemy.WorldY - 0.8f, chalkCameOff ? "SOAKED! NO CHALK!" : "SOAKED! -22", "#7EC8E3");
            }
        }
    }

    /// <summary>Whether someone is inside the circle of confetti that <see cref="FireConfettiCannon"/> draws.</summary>
    public static bool CannonReaches(FairMazeState maze, CombatEnemy enemy) =>
        CombatSystem.Hypot(enemy.WorldX - maze.ConfettiCannonX, enemy.WorldY - (maze.ConfettiCannonY - BurstAhead)) <= BurstRadius;

    public static void FireConfettiCannon(GameState state, CombatState combat, List<SimSoundEvent> events, bool manual)
    {
        var maze = combat.FairMaze;
        if (maze == null) return;
        if (maze.ConfettiTimer > 0f)
        {
            RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, maze.ConfettiCannonX, maze.ConfettiCannonY - 0.9f, $"LOADING... {MathF.Ceiling(maze.ConfettiTimer)}", "#FFF6E4");
            events.Add(SimSoundEvent.Error);
            return;
        }

        maze.ConfettiTimer = combat.Fair is { Post: not FairPost.Cannon } ? EarlyLoadSeconds : FairRounds.LoadSeconds(combat.Fair);
        maze.ConfettiBurstTimer = 2.2f;
        combat.AreaEffects.Add(new CombatAreaEffect
        {
            Kind = AreaEffectKind.ConfettiBurst,
            WorldX = maze.ConfettiCannonX,
            WorldY = maze.ConfettiCannonY - BurstAhead,
            Radius = BurstRadius,
            Remaining = 2.2f,
            Duration = 2.2f
        });
        CombatSystem.AddTrauma(combat, 0.55f);
        CombatSystem.TriggerHitStop(combat, 0.06f);
        events.Add(SimSoundEvent.MilestoneComplete);

        foreach (var enemy in combat.Enemies)
        {
            if (!enemy.IsAlive || !CannonReaches(maze, enemy)) continue;
            if (enemy.IsDecoy)
            {
                CombatSystem.DamageEnemy(combat, enemy, enemy.Hp);
            }
            else if (enemy.Archetype == EnemyArchetype.ViperCraneBoss)
            {
                enemy.StunTimer = Math.Max(enemy.StunTimer, 2.2f);
                enemy.VulnerableTimer = Math.Max(enemy.VulnerableTimer, 3.0f);
                RpgSimulation.AddCallout(state, ZoneId.SchoolFairMaze, enemy.WorldX, enemy.WorldY - 0.9f, manual ? "BOOM! WIDE OPEN!" : "BOOM! HIT HIM!", "#F5C95B");
            }
            else
            {
                enemy.StunTimer = Math.Max(enemy.StunTimer, 1.8f);
            }
        }
    }

    public static Act1VictorySummary BuildVictorySummary(GameState state, CombatState? combat)
    {
        var skills = new Dictionary<SkillId, int>();
        foreach (var skill in SkillSystem.AllSkills)
        {
            skills[skill] = SkillSystem.GetLevel(state, skill);
        }

        var topFriends = state.Npcs
            .OrderByDescending(n => n.FriendshipHearts)
            .ThenByDescending(n => n.FriendshipPoints)
            .Take(4)
            .Select(n => $"{n.Name} ({n.FriendshipHearts} hearts)")
            .ToList();

        return new Act1VictorySummary
        {
            Showing = true,
            DaysSpent = state.Clock.DayNumber,
            WeekReached = state.Clock.Week,
            CoverBlownCount = state.CoverBlownCount,
            CluesCollected = state.CaseBoard.Clues.Count,
            EnemiesDefeated = combat?.TotalEnemiesDefeated ?? 0,
            GadgetsUsed = combat?.TotalGadgetsUsed ?? 0,
            TagTeamAssists = combat?.TagTeamAssists ?? 0,
            SkillLevels = skills,
            TopFriendships = topFriends
        };
    }
}
