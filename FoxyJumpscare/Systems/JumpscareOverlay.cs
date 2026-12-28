using System.Diagnostics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using FoxyJumpscare.Core;

namespace FoxyJumpscare.Systems;

public sealed class JumpscareOverlay : IDisposable
{
    private readonly JumpscareFrames _frames = new();
    private long _startTimestamp;
    private long _lastDrawTimestamp;

    public int FrameCount => _frames.Count;
    public double LongestDrawGapMs { get; private set; }

    public void Play()
    {
        _startTimestamp = Stopwatch.GetTimestamp();
        _lastDrawTimestamp = _startTimestamp;
        LongestDrawGapMs = 0;
        Stop();
        Services.PluginInterface.UiBuilder.DisableAutomaticUiHide = true;
        Services.PluginInterface.UiBuilder.Draw += Draw;
    }

    public void Dispose()
    {
        Stop();
        _frames.Dispose();
    }

    private void Stop()
    {
        Services.PluginInterface.UiBuilder.Draw -= Draw;
        Services.PluginInterface.UiBuilder.DisableAutomaticUiHide = false;
    }

    private void Draw()
    {
        var now = Stopwatch.GetTimestamp();
        LongestDrawGapMs = Math.Max(LongestDrawGapMs, Stopwatch.GetElapsedTime(_lastDrawTimestamp, now).TotalMilliseconds);
        _lastDrawTimestamp = now;

        if (JumpscareAnimation.FrameAt(Stopwatch.GetElapsedTime(_startTimestamp, now), _frames.Count) is not { } frame)
        {
            Stop();
            Diagnostics.Event($"jumpscare ended, longest gap {LongestDrawGapMs:F1} ms");
            return;
        }

        var viewport = ImGuiHelpers.MainViewport;
        ImGui.GetForegroundDrawList(viewport)
            .AddImage(_frames[frame].Handle, viewport.Pos, viewport.Pos + viewport.Size);
    }
}
