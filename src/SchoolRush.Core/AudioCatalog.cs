namespace SchoolRush.Core;

public enum MusicTrack
{
    ClassroomStudy,
    StealthInvestigation,
    CombatBrawl
}

public enum SfxClip
{
    UiClick,
    MenuConfirm,
    QuestFanfare,
    SchoolBell,
    Dash,
    DodgeWhoosh,
    PunchHit,
    HeavyHit,
    BlockParry,
    EnemyKo,
    ClueFound,
    SuspicionAlert,
    FurniturePlace,
    QuizCorrect,
    QuizWrong,
    WaterPour,
    SeedPlanted,
    HarvestPop,
    StrawRustle,
    HenCluck,
    BunnySqueak,
    HeartChime,
    Confession
}

public enum VoiceLine
{
    SamIntro,
    SamCombat,
    SamClue,
    SamCover,
    LouBriefing,
    LouCase,
    RoccoTaunt,
    RoccoDefeat,
    ViperTaunt,
    ViperDefeat,
    MercerPopQuiz,
    MercerBackToClass
}

/// <summary>A clip's file and the older synthesized file that stands in when it is missing. Paths are relative to Content/audio.</summary>
public readonly record struct AudioAsset(string File, string? Fallback);

public readonly record struct SfxCue(SfxClip Clip, float Volume);

/// <summary>
/// Which file each clip lives in and which clip each simulation event plays. Mirrors
/// Content/audio/elevenlabs/audio-manifest.json; AudioCatalogTests keeps the two in step. The garden's sounds are made by
/// tools/build_garden_sounds.py and the two romance chimes by tools/build_romance_sfx.py.
/// </summary>
public static class AudioCatalog
{
    public static AudioAsset AssetFor(MusicTrack track) => track switch
    {
        MusicTrack.ClassroomStudy => Music("music_classroom_study"),
        MusicTrack.StealthInvestigation => Music("music_stealth_investigation"),
        MusicTrack.CombatBrawl => Music("music_combat_brawl"),
        _ => throw new ArgumentOutOfRangeException(nameof(track), track, null)
    };

    public static AudioAsset AssetFor(SfxClip clip) => clip switch
    {
        SfxClip.UiClick => Sfx("sfx_ui_click", "click"),
        SfxClip.MenuConfirm => Sfx("sfx_menu_confirm", "click"),
        SfxClip.QuestFanfare => Sfx("sfx_fanfare_quest", "fanfare"),
        SfxClip.SchoolBell => Sfx("sfx_school_bell", "bell"),
        SfxClip.Dash => Sfx("sfx_dash", "dash"),
        SfxClip.DodgeWhoosh => Sfx("sfx_dodge_whoosh", "dash"),
        SfxClip.PunchHit => Sfx("sfx_punch_hit", "place"),
        SfxClip.HeavyHit => Sfx("sfx_heavy_hit", "place"),
        SfxClip.BlockParry => Sfx("sfx_block_parry", "bell"),
        SfxClip.EnemyKo => Sfx("sfx_enemy_ko", "place"),
        SfxClip.ClueFound => Sfx("sfx_clue_found", "quiz"),
        SfxClip.SuspicionAlert => Sfx("sfx_suspicion_alert", "dash"),
        SfxClip.FurniturePlace => Sfx("sfx_furniture_place", "place"),
        SfxClip.QuizCorrect => Sfx("sfx_quiz_correct", "success"),
        SfxClip.QuizWrong => Sfx("sfx_quiz_wrong", "dash"),
        SfxClip.WaterPour => Garden("water_pour", "place"),
        SfxClip.SeedPlanted => Garden("seed_planted", "place"),
        SfxClip.HarvestPop => Garden("harvest_pop", "click"),
        SfxClip.StrawRustle => Garden("straw_rustle", "place"),
        SfxClip.HenCluck => Garden("hen_cluck", "click"),
        SfxClip.BunnySqueak => Garden("bunny_squeak", "click"),
        SfxClip.HeartChime => new("romance_heart_chime.wav", "success.wav"),
        SfxClip.Confession => new("romance_confession.wav", "fanfare.wav"),
        _ => throw new ArgumentOutOfRangeException(nameof(clip), clip, null)
    };

    public static AudioAsset AssetFor(VoiceLine line) => line switch
    {
        VoiceLine.SamIntro => Voice("voice_sam_intro"),
        VoiceLine.SamCombat => Voice("voice_sam_combat"),
        VoiceLine.SamClue => Voice("voice_sam_clue"),
        VoiceLine.SamCover => Voice("voice_sam_cover"),
        VoiceLine.LouBriefing => Voice("voice_lou_briefing"),
        VoiceLine.LouCase => Voice("voice_lou_case"),
        VoiceLine.RoccoTaunt => Voice("voice_rocco_taunt"),
        VoiceLine.RoccoDefeat => Voice("voice_rocco_defeat"),
        VoiceLine.ViperTaunt => Voice("voice_viper_taunt"),
        VoiceLine.ViperDefeat => Voice("voice_viper_defeat"),
        VoiceLine.MercerPopQuiz => Voice("voice_mercer_popquiz"),
        VoiceLine.MercerBackToClass => Voice("voice_mercer_backtoclass"),
        _ => throw new ArgumentOutOfRangeException(nameof(line), line, null)
    };

    /// <summary>Volumes sit in the 0.55-0.70 band; clips recorded hot are at the low end.</summary>
    public static SfxCue CueFor(SimSoundEvent ev) => ev switch
    {
        SimSoundEvent.DoorTransition => new(SfxClip.FurniturePlace, 0.55f),
        SimSoundEvent.Interact => new(SfxClip.UiClick, 0.60f),
        SimSoundEvent.ClueFound => new(SfxClip.ClueFound, 0.65f),
        SimSoundEvent.SkillUp => new(SfxClip.QuizCorrect, 0.60f),
        SimSoundEvent.SuspicionUp => new(SfxClip.SuspicionAlert, 0.55f),
        SimSoundEvent.CoverBlown => new(SfxClip.SchoolBell, 0.65f),
        SimSoundEvent.MilestoneComplete => new(SfxClip.QuestFanfare, 0.60f),
        SimSoundEvent.Sleep => new(SfxClip.SchoolBell, 0.55f),
        SimSoundEvent.DialogueAdvance => new(SfxClip.UiClick, 0.55f),
        SimSoundEvent.Error => new(SfxClip.SuspicionAlert, 0.55f),
        SimSoundEvent.AttackLight => new(SfxClip.PunchHit, 0.55f),
        SimSoundEvent.AttackHeavy => new(SfxClip.HeavyHit, 0.65f),
        SimSoundEvent.DodgeRoll => new(SfxClip.DodgeWhoosh, 0.60f),
        SimSoundEvent.BlockParry => new(SfxClip.BlockParry, 0.65f),
        SimSoundEvent.GadgetThrow => new(SfxClip.Dash, 0.60f),
        SimSoundEvent.EnemyHit => new(SfxClip.PunchHit, 0.70f),
        SimSoundEvent.PlayerHurt => new(SfxClip.HeavyHit, 0.70f),
        SimSoundEvent.BossVictory => new(SfxClip.QuestFanfare, 0.70f),
        SimSoundEvent.EnemyKo => new(SfxClip.EnemyKo, 0.60f),
        SimSoundEvent.EnemyDash => new(SfxClip.Dash, 0.65f),
        SimSoundEvent.FurniturePlaced => new(SfxClip.FurniturePlace, 0.65f),
        SimSoundEvent.QuizCorrect => new(SfxClip.QuizCorrect, 0.65f),
        SimSoundEvent.QuizWrong => new(SfxClip.QuizWrong, 0.55f),
        SimSoundEvent.WaterPour => new(SfxClip.WaterPour, 0.60f),
        SimSoundEvent.SeedPlanted => new(SfxClip.SeedPlanted, 0.65f),
        SimSoundEvent.HarvestPop => new(SfxClip.HarvestPop, 0.60f),
        SimSoundEvent.StrawRustle => new(SfxClip.StrawRustle, 0.60f),
        SimSoundEvent.HenCluck => new(SfxClip.HenCluck, 0.60f),
        SimSoundEvent.BunnySqueak => new(SfxClip.BunnySqueak, 0.55f),
        SimSoundEvent.RomanceHeart => new(SfxClip.HeartChime, 0.60f),
        SimSoundEvent.RomanceConfess => new(SfxClip.Confession, 0.65f),
        _ => throw new ArgumentOutOfRangeException(nameof(ev), ev, null)
    };

    /// <summary>The first of an asset's files that exists and holds playable PCM, or null when neither does.</summary>
    public static string? Locate(string audioRoot, AudioAsset asset)
    {
        var path = Path.Combine(audioRoot, asset.File);
        if (WavHeader.TryRead(path) != null) return path;
        if (asset.Fallback == null) return null;
        path = Path.Combine(audioRoot, asset.Fallback);
        return WavHeader.TryRead(path) != null ? path : null;
    }

    private static AudioAsset Music(string id) => new(Path.Combine("elevenlabs", "music", id + ".wav"), "music.wav");
    private static AudioAsset Sfx(string id, string fallback) => new(Path.Combine("elevenlabs", "sfx", id + ".wav"), fallback + ".wav");
    private static AudioAsset Garden(string id, string fallback) => new(Path.Combine("garden", id + ".wav"), fallback + ".wav");
    private static AudioAsset Voice(string id) => new(Path.Combine("elevenlabs", "voice", id + ".wav"), null);
}
