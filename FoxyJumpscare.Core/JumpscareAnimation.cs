namespace FoxyJumpscare.Core;

public static class JumpscareAnimation
{
    private const double FramesPerSecond = 30;

    public static int? FrameAt(TimeSpan elapsed, int frameCount)
    {
        var frame = (int)(elapsed.TotalSeconds * FramesPerSecond);
        return frame < frameCount ? frame : null;
    }
}
