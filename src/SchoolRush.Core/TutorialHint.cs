namespace SchoolRush.Core;

public enum TutorialTarget
{
    Clock,
    Chatterbox,
    Bell,
    RaisedHand,
    RaceBanner,
    ExamCard
}

public static class TutorialHint
{
    public static TutorialTarget? TargetFor(GameState state)
    {
        if (!state.TutorialActive) return null;
        return state.TutorialStep switch
        {
            1 => TutorialTarget.Chatterbox,
            2 => TutorialTarget.Bell,
            3 => TutorialTarget.RaisedHand,
            4 => TutorialTarget.RaceBanner,
            5 => TutorialTarget.ExamCard,
            _ => TutorialTarget.RaceBanner
        };
    }

    public static string? ChatterboxId(GameState state) =>
        state.Students.FirstOrDefault(s => s.RoomSide == state.LocalSide && s.Trait == StudentTrait.Chatterbox)?.Id;

    public static string? RaisedHandId(GameState state) =>
        state.Students.FirstOrDefault(s => s.RoomSide == state.LocalSide && (s.Emote == StudentEmote.HandRaised || s.HandRaisedTimer > 0))?.Id
        ?? state.Students.FirstOrDefault(s => s.RoomSide == state.LocalSide)?.Id;
}
