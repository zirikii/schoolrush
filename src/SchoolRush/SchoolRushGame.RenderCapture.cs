using SchoolRush.Core;

namespace SchoolRush;

/// <summary>The still pictures of <see cref="RenderShowcase"/>, for comparing how two versions of the game draw the same thing.</summary>
public sealed partial class SchoolRushGame
{
    private int _showcaseFrame;

    private void RunCaptureRender()
    {
        if (_capture == null) return;
        const int frames = RenderShowcase.SettleFrames;
        _capture.ShotDue = null;
        var (index, frame) = Math.DivRem(_showcaseFrame++, frames);
        if (index >= RenderShowcase.Spots.Count)
        {
            Exit();
            return;
        }
        var spot = RenderShowcase.Spots[index];
        if (frame == 0) Enter(RenderShowcase.SetUp(spot), isNew: true);
        _time = RenderShowcase.StartTime + frame * RenderShowcase.FrameSeconds;
        if (frame == frames - 1) _capture.ShotDue = spot.Id;
    }
}
