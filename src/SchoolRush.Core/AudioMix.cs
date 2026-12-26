namespace SchoolRush.Core;

/// <summary>Bus levels and the maths behind the volume slider. Levels are linear gains before the master volume.</summary>
public static class AudioMix
{
    public const float MusicLevel = 0.28f;
    /// <summary>How much of the music is left under a hushed scene, and how long it takes to drop there or come back.</summary>
    public const float HushedMusic = 0.3f;
    public const float HushSeconds = 1.6f;
    public const float SfxLevel = 0.60f;
    /// <summary>The talking notes. They repeat all through a scene, so they sit under everything that happens only once.</summary>
    public const float TalkLevel = 0.62f;
    /// <summary>One note of an instrument. Tune and chords come on top of each other, so each stays well under the top.</summary>
    public const float NoteLevel = 0.62f;
    /// <summary>How much of the music is left while someone is talking without a recording.</summary>
    public const float MusicUnderTalk = 0.7f;

    /// <summary>Effects drop a little while someone is speaking, so a fanfare never buries the line it lands on.</summary>
    public const float SfxUnderVoice = 0.6f;

    /// <summary>The slider is squared so its whole travel sounds even. Zero and mute are true silence.</summary>
    public static float MasterGain(float slider, bool muted)
    {
        if (muted) return 0f;
        var clamped = Math.Clamp(slider, 0f, 1f);
        return clamped * clamped;
    }

    /// <summary>The voices were recorded at different loudness, so the quiet ones sit at the top of the 0.85-0.95 band.</summary>
    public static float VoiceLevel(VoiceLine line) => line switch
    {
        VoiceLine.SamCover or VoiceLine.MercerPopQuiz or VoiceLine.MercerBackToClass => 0.85f,
        VoiceLine.SamIntro or VoiceLine.SamClue or VoiceLine.SamCombat or VoiceLine.LouCase => 0.95f,
        VoiceLine.LouBriefing or VoiceLine.RoccoTaunt or VoiceLine.RoccoDefeat or VoiceLine.ViperTaunt or VoiceLine.ViperDefeat => 0.90f,
        _ => throw new ArgumentOutOfRangeException(nameof(line), line, null)
    };

    /// <summary>Fighting and gardening sounds repeat quickly, so they vary in pitch by up to a semitone, and no two hens cluck alike. Tuned stings do not vary.</summary>
    public static float PitchSpread(SfxClip clip) => clip switch
    {
        SfxClip.Dash or SfxClip.DodgeWhoosh or SfxClip.PunchHit or SfxClip.HeavyHit or SfxClip.BlockParry or SfxClip.EnemyKo => 1f / 12f,
        SfxClip.WaterPour or SfxClip.SeedPlanted or SfxClip.HarvestPop or SfxClip.StrawRustle => 1f / 12f,
        SfxClip.HenCluck or SfxClip.BunnySqueak => 0.1f,
        SfxClip.UiClick or SfxClip.MenuConfirm or SfxClip.QuestFanfare or SfxClip.SchoolBell or SfxClip.ClueFound or
            SfxClip.SuspicionAlert or SfxClip.FurniturePlace or SfxClip.QuizCorrect or SfxClip.QuizWrong or SfxClip.HeartChime or SfxClip.Confession => 0f,
        _ => throw new ArgumentOutOfRangeException(nameof(clip), clip, null)
    };
}

/// <summary>Lowers the music under speech. Kept apart from the music level so it never overwrites the player's setting.</summary>
public sealed class MusicDucker
{
    public const float DuckedLevel = 0.4f;
    public const float AttackSeconds = 0.25f;
    public const float ReleaseSeconds = 0.5f;

    public float Level { get; private set; } = 1f;

    public void Update(float dt, float target)
    {
        const float travel = 1f - DuckedLevel;
        Level = Level > target
            ? Math.Max(target, Level - travel * dt / AttackSeconds)
            : Math.Min(target, Level + travel * dt / ReleaseSeconds);
    }
}
