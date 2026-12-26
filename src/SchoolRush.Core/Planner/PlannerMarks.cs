namespace SchoolRush.Core;

/// <summary>What a thing on a page means, which decides its color.</summary>
public enum PlannerInk
{
    Ink,
    Soft,
    Good,
    Waiting,
    Bad,
    Gold
}

/// <summary>The sizes of handwriting in the planner.</summary>
public enum PlannerType
{
    Small,
    Note,
    Head,
    Title,
    Huge
}

/// <summary>
/// One thing on a page of the planner, and the place it takes up. A page is only a list of these, so what is on it can
/// be checked for room without a screen, and whoever draws it has nothing left to decide.
/// </summary>
public abstract record PlannerMark(UiRect Area)
{
    /// <summary>Lies under other things, which are meant to be on top of it.</summary>
    public virtual bool IsBackground => false;
}

/// <param name="Lit">The one that the arrow keys are on, or that today is.</param>
public sealed record PanelMark(UiRect Area, bool Lit = false) : PlannerMark(Area)
{
    public override bool IsBackground => true;
}

public sealed record TextMark(UiRect Area, string Text, PlannerType Type, PlannerInk Ink) : PlannerMark(Area)
{
    public static int Advance(PlannerType type) => type switch
    {
        PlannerType.Small => 8,
        PlannerType.Note => 9,
        PlannerType.Head => 11,
        PlannerType.Title => 14,
        PlannerType.Huge => 28,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static int Height(PlannerType type) => type switch
    {
        PlannerType.Small => 15,
        PlannerType.Note => 19,
        PlannerType.Head => 22,
        PlannerType.Title => 20,
        PlannerType.Huge => 36,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}

/// <param name="Faded">Not there yet.</param>
public sealed record IconMark(UiRect Area, MenuIcon Icon, bool Faded = false) : PlannerMark(Area);

/// <param name="Notch">Where on the bar a line is drawn to reach, from 0 to 1.</param>
public sealed record BarMark(UiRect Area, float Ratio, PlannerInk Ink, float? Notch = null) : PlannerMark(Area);

public sealed record TickMark(UiRect Area, bool IsDone) : PlannerMark(Area);

public sealed record SubjectMark(UiRect Area, SubjectId Subject) : PlannerMark(Area);

/// <summary>A square of a garden bed, with whatever grows in it.</summary>
public sealed record PlotMark(UiRect Area, CropKind? Crop, CropStage Stage, bool IsWatered) : PlannerMark(Area);

public sealed record PacketMark(UiRect Area, CropKind Crop, bool Faded) : PlannerMark(Area);

public sealed record GoodMark(UiRect Area, string ItemId) : PlannerMark(Area);

public enum GardenTool
{
    WateringCan,
    Hay
}

public sealed record ToolMark(UiRect Area, GardenTool Tool) : PlannerMark(Area);

public sealed record AnimalMark(UiRect Area, string AnimalId) : PlannerMark(Area);

/// <param name="IsFriendship">Friendship is a different color from the hearts that lead somewhere.</param>
public sealed record HeartsMark(UiRect Area, int Filled, int Most, int Scale = 1, bool IsFriendship = false) : PlannerMark(Area)
{
    /// <summary>From one heart to the next at a scale of 1.</summary>
    public const int Step = 14;
}

/// <summary>Somebody's face, from the hair down to the collar.</summary>
public sealed record FaceMark(UiRect Area, CastLook Look) : PlannerMark(Area);

public sealed record StarsMark(UiRect Area, int Filled, int Most) : PlannerMark(Area)
{
    public const int Step = 22;
}

public sealed record RibbonMark(UiRect Area, RecitalMedal Medal, bool Medley) : PlannerMark(Area);

/// <summary>One small square for each tier of something, filled up to the one it is on.</summary>
public sealed record PipsMark(UiRect Area, int Filled, int Most) : PlannerMark(Area)
{
    public const int Step = 18;
}

/// <summary>The plaque from the hallway outside Dorm 204, with whoever's name is on it.</summary>
public sealed record PlaqueMark(UiRect Area) : PlannerMark(Area)
{
    public const int Scale = 3;
}
