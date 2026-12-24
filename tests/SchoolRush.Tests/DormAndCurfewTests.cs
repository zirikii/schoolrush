using SchoolRush.Core;
using Xunit;

namespace SchoolRush.Tests;

public class DormAndCurfewTests
{
    [Fact]
    public void DormPlacementValidatesBoundsDoorClearanceAndColliders()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var events = new List<SimSoundEvent>();

        // Reject out-of-bounds and doorway clearance.
        Assert.False(DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 0, 0, out _, events));
        Assert.False(DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 13, 5, out _, events));

        // Valid floor placement succeeds and adds solid collider.
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 6, 4, out _, events));
        Assert.False(DormCustomization.TryPlaceItem(state, PropKind.DormPoster, 6, 4, out _, events));

        var dorm = WillowCreekWorld.GetZone(ZoneId.DormRoom);
        var colliders = ZoneCollision.GetColliders(dorm, state);
        Assert.True(colliders.Any(c => c.X <= 6.5f && c.Right >= 6.5f && c.Y <= 4.5f && c.Bottom >= 4.5f),
            "Placed solid DormLamp should register a footprint collider");
    }

    [Fact]
    public void DormUpgradesAndCozyDecorBoostStudyCombatAndMorningStamina()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var baseStudy = DormCustomization.StudyXpMultiplier(state);
        var baseCombat = DormCustomization.CombatXpMultiplier(state);
        var baseMorning = DormCustomization.MorningStaminaBonus(state);

        Assert.True(DormCustomization.UpgradeStudyDesk(state));
        Assert.True(DormCustomization.UpgradePunchingBag(state));
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormRug, 9, 6, out _));
        Assert.True(DormCustomization.TryPlaceItem(state, PropKind.DormLamp, 4, 3, out _));

        Assert.True(DormCustomization.StudyXpMultiplier(state) > baseStudy);
        Assert.True(DormCustomization.CombatXpMultiplier(state) > baseCombat);
        Assert.True(DormCustomization.MorningStaminaBonus(state) > baseMorning);

        var events = new List<SimSoundEvent>();
        RpgSimulation.Sleep(state, 0, events);
        Assert.True(state.LocalPlayer.MaxStamina > SkillSystem.MaxStaminaFor(1, 1),
            "Cozy dorm decor should boost morning MaxStamina");
    }

    [Fact]
    public void SurpriseInspectionPassesWhenCorkboardDisguisedAndStashHidden()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Clock.DayNumber = 3;
        state.Suspicion = 20f;
        var events = new List<SimSoundEvent>();

        DormCustomization.ToggleCorkboardDisguise(state, 0, events);
        Assert.True(state.Dorm.CorkboardDisguised);
        Assert.True(DormCustomization.ShouldTriggerSurpriseInspection(state));

        var result = DormCustomization.RunSurpriseInspection(state, 0, attemptCharmTalk: true, events);
        Assert.True(result.Passed);
        Assert.Equal(0f, result.SuspicionAdded);
        Assert.Equal(1, state.Dorm.InspectionsPassed);
        Assert.True(state.Suspicion < 20f, "Passing inspection should cool Suspicion");
    }

    [Fact]
    public void SurpriseInspectionFailsWhenExposedAndMitigatesWithCharmAndPembrookHearts()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Clock.DayNumber = 3;
        // Buy contraband -> leaves SecretStash exposed, and Corkboard starts undisguised.
        state.Money = 200;
        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "chalk_smoke_bomb", out _));
        Assert.True(DormCustomization.HasUnhiddenContraband(state));

        // Run raw failure without Charm or Pembrook hearts.
        var rawFail = DormCustomization.RunSurpriseInspection(state, 0, attemptCharmTalk: false);
        Assert.False(rawFail.Passed);
        Assert.True(rawFail.CorkboardExposed);
        Assert.True(rawFail.ContrabandExposed);
        Assert.True(rawFail.SuspicionAdded >= 30f);

        // Now level Charm to 3 + Pembrook to 2 hearts and re-inspect next day.
        state.Clock.DayNumber = 6;
        state.Suspicion = 10f;
        SkillSystem.AwardXp(state, SkillId.Charm, 160);
        SchoolLifeSystems.AddFriendship(state, NpcId.MrPembrook, 45);
        var mitigated = DormCustomization.RunSurpriseInspection(state, 0, attemptCharmTalk: true);
        Assert.False(mitigated.Passed);
        Assert.True(mitigated.CharmMitigated);
        Assert.True(mitigated.PembrookLeniencyApplied);
        Assert.True(mitigated.SuspicionAdded < rawFail.SuspicionAdded,
            "Charm mitigation + Pembrook friendship should reduce inspection penalty");
    }

    [Fact]
    public void CurfewWardenPatrolsAfter2200DetectsPlayerInFlashlightAndEscortsToDorm()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Clock.MinuteOfDay = Constants.CurfewMinute + 15;
        var p = state.GetPlayer(0);
        p.Zone = ZoneId.ClassroomsHallway;
        var events = new List<SimSoundEvent>();

        // Activate patrol and stand directly in front of Mr. Pembrook's flashlight cone.
        CurfewStealth.Step(state, 0.05f, events);
        Assert.True(state.CurfewPatrol.Active);
        state.CurfewPatrol.WorldX = 12.0f;
        state.CurfewPatrol.WorldY = 12.8f;
        state.CurfewPatrol.FacingAngleRad = 0f; // facing East
        state.CurfewPatrol.PauseTimer = 0f;
        p.WorldX = 14.5f;
        p.WorldY = 12.8f;
        p.IsSneaking = false;

        var hall = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
        Assert.True(CurfewStealth.IsPlayerInsideCone(state, hall, state.CurfewPatrol, p, ZoneCollision.GetColliders(hall, state)));

        for (var i = 0; i < 20 && p.Zone == ZoneId.ClassroomsHallway; i++)
        {
            CurfewStealth.Step(state, 0.05f, events);
        }

        Assert.Equal(ZoneId.DormRoom, p.Zone);
        Assert.Equal(1, state.CurfewPatrol.CaughtCount);
        Assert.True(state.Suspicion > 0f);
    }

    [Fact]
    public void CurfewSneakAndStealthShrinkDetectionRangeAndCoverBlocksLineOfSight()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        var p = state.GetPlayer(0);
        p.IsSneaking = false;
        var standingRange = CurfewStealth.EffectiveDetectionRange(state, p);

        p.IsSneaking = true;
        var sneakRange = CurfewStealth.EffectiveDetectionRange(state, p);
        Assert.True(sneakRange < standingRange);

        SkillSystem.AwardXp(state, SkillId.Stealth, 180);
        var highStealthSneakRange = CurfewStealth.EffectiveDetectionRange(state, p);
        Assert.True(highStealthSneakRange < sneakRange);

        // Place solid wall between Pembrook (inside Homeroom 2B west) and player (south corridor).
        state.Clock.MinuteOfDay = Constants.CurfewMinute + 15;
        state.CurfewPatrol.Active = true;
        state.CurfewPatrol.Zone = ZoneId.ClassroomsHallway;
        state.CurfewPatrol.WorldX = 5.0f;
        state.CurfewPatrol.WorldY = 7.5f;
        state.CurfewPatrol.FacingAngleRad = MathF.PI / 2f; // facing South toward the Homeroom wall
        p.Zone = ZoneId.ClassroomsHallway;
        p.WorldX = 5.0f;
        p.WorldY = 10.5f;

        var hall = WillowCreekWorld.GetZone(ZoneId.ClassroomsHallway);
        var colliders = ZoneCollision.GetColliders(hall, state);
        Assert.False(CurfewStealth.IsPlayerInsideCone(state, hall, state.CurfewPatrol, p, colliders),
            "Solid Homeroom wall should occlude Mr. Pembrook's flashlight cone");

        // Verify cone polygon returns raycast points for renderer.
        var poly = CurfewStealth.ComputeFlashlightConePoints(state.CurfewPatrol, hall, state);
        Assert.True(poly.Count >= 10);
    }

    [Fact]
    public void ForgedHallPassExcusesCurfewCatchAndSlippingPastAwardsStealthXp()
    {
        var state = RpgSimulation.CreateNewCampaign(MultiplayerMode.Solo);
        state.Money = 200;
        var events = new List<SimSoundEvent>();
        Assert.True(SchoolLifeSystems.TryBuyBlackMarketItem(state, 0, "fake_hall_pass", out _, events));

        state.Clock.MinuteOfDay = Constants.CurfewMinute + 20;
        var p = state.GetPlayer(0);
        p.Zone = ZoneId.ClassroomsHallway;
        state.CurfewPatrol.Active = true;
        state.CurfewPatrol.Zone = ZoneId.ClassroomsHallway;
        state.CurfewPatrol.WaypointIndex = 2;
        state.CurfewPatrol.WorldX = 12.0f;
        state.CurfewPatrol.WorldY = 12.8f;
        state.CurfewPatrol.FacingAngleRad = 0f;
        p.WorldX = 14.2f;
        p.WorldY = 12.8f;

        for (var i = 0; i < 20; i++) CurfewStealth.Step(state, 0.05f, events);

        // Forged Hall Pass consumed, player stays in ClassroomsHallway!
        Assert.Equal(ZoneId.ClassroomsHallway, p.Zone);
        Assert.False(SchoolLifeSystems.HasItem(state, "fake_hall_pass"));

        // Slipping out to Courtyard past curfew grants Stealth XP!
        var stealthBefore = state.Skills[SkillId.Stealth].Xp + state.Skills[SkillId.Stealth].Level * 100;
        CurfewStealth.OnPlayerExitedHallwayAtCurfew(state, p, ZoneId.Courtyard, events);
        var stealthAfter = state.Skills[SkillId.Stealth].Xp + state.Skills[SkillId.Stealth].Level * 100;
        Assert.True(stealthAfter > stealthBefore);
        Assert.Equal(1, state.CurfewPatrol.SlipsPastCount);
    }
}
