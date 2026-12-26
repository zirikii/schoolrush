namespace SchoolRush.Core;

public static class Constants
{
    public const int TileSize = 32;
    public const int LogicalWidth = 800;
    public const int LogicalHeight = 480;
    public const int DefaultZoom = 2;

    public const float PlayerWalkSpeed = 4.6f;
    public const float PlayerSprintSpeed = 6.8f;
    public const float SidekickSpeed = 4.9f;
    public const float NpcSpeed = 3.2f;

    public const float SprintStaminaPerSec = 10f;
    public const float StaminaRegenPerSec = 14f;
    public const float InteractRadius = 1.75f;
    public const float PortalCooldownSeconds = 0.55f;

    public const int DayStartMinute = 7 * 60;      // 07:00
    public const int LateWakeMinute = 8 * 60;      // 08:00 after midnight pass-out
    public const int CurfewMinute = 22 * 60;       // 22:00 curfew warning
    public const int PassOutMinute = 24 * 60;      // 24:00 pass-out
    public const float DefaultMinutesPerSecond = 2.0f;

    public const float MaxSuspicion = 100f;
    public const float HighAlertSuspicion = 70f;
    public const float CoverBlownResetSuspicion = 35f;
    public const int CoverBlownFine = 25;
    public const int PassOutFine = 15;
    public const float SafeZoneSuspicionDecayPerSec = 1.6f;
    public const float BaseSuspicionDecayPerSec = 0.25f;
    public const float CurfewSuspicionPerSec = 1.8f;

    public const int StartingMoney = 120;
    public const int MaxSkillLevel = 10;
    public const int SaveSchemaVersion = 4;

    public static int XpForLevel(int level) => 40 + Math.Max(0, level - 1) * 35;
}
