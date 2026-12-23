namespace SchoolRush.Core;

public sealed class RivalDialogueCue
{
    public const float HoldSeconds = 4.2f;
    public const float FadeSeconds = 1.1f;

    public string Line { get; private set; } = "";
    public string Speaker { get; private set; } = "";
    public float Age { get; private set; }
    public bool Visible => Opacity > 0.02f;
    public float Opacity
    {
        get
        {
            if (string.IsNullOrEmpty(Line)) return 0f;
            if (Age <= HoldSeconds) return 1f;
            var fade = (Age - HoldSeconds) / FadeSeconds;
            return Math.Clamp(1f - fade, 0f, 1f);
        }
    }

    public void Tick(float dt, string speaker, string line)
    {
        if (!string.Equals(Line, line, StringComparison.Ordinal) || !string.Equals(Speaker, speaker, StringComparison.Ordinal))
        {
            Speaker = speaker;
            Line = line;
            Age = 0f;
            return;
        }
        Age += dt;
    }

    public void Dismiss()
    {
        Age = HoldSeconds + FadeSeconds;
    }
}
