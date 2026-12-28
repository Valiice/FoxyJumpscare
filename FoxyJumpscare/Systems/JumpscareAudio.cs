using FoxyJumpscare.Core;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace FoxyJumpscare.Systems;

public sealed class JumpscareAudio(Configuration configuration) : IDisposable
{
    private const string _screamResource = "scream.mp3";
    private static readonly TimeSpan _stopTimeout = TimeSpan.FromSeconds(1);

    private CancellationTokenSource _stopSource = new();
    private Task _playback = Task.CompletedTask;

    public bool IsPlaying => !_playback.IsCompleted;

    public void Play()
    {
        _stopSource.Cancel();
        _stopSource = new CancellationTokenSource();

        var volume = configuration.Volume;
        var stopToken = _stopSource.Token;
        _playback = _playback.ContinueWith(_ => PlayScream(volume, stopToken), TaskScheduler.Default);
    }

    public void Dispose()
    {
        _stopSource.Cancel();
        _playback.Wait(_stopTimeout * 2);
    }

    private static void PlayScream(float volume, CancellationToken stopToken)
    {
        if (stopToken.IsCancellationRequested)
            return;

        try
        {
            using var stream = typeof(JumpscareAudio).Assembly.GetManifestResourceStream(_screamResource)!;
            using var reader = new Mp3FileReaderBase(stream, format => new AcmMp3FrameDecompressor(format));
            using var device = new WaveOutEvent();
            device.Init(new VolumeSampleProvider(reader.ToSampleProvider()) { Volume = volume });
            PlayUntilStopped(device, reader.TotalTime, stopToken);
        }
        catch (Exception ex)
        {
            Diagnostics.Error(ex, "playing the scream");
        }
    }

    private static void PlayUntilStopped(WaveOutEvent device, TimeSpan duration, CancellationToken stopToken)
    {
        // NAudio raises PlaybackStopped on a raw pool thread, where an exception (even a disposed event) kills the game.
        var stopped = new ManualResetEvent(false);
        device.PlaybackStopped += (_, _) => stopped.Set();

        device.Play();
        WaitHandle.WaitAny([stopped, stopToken.WaitHandle], duration + _stopTimeout);
        device.Stop();
        var stoppedInTime = stopped.WaitOne(_stopTimeout);
        Diagnostics.Event($"scream ended, interrupted={stopToken.IsCancellationRequested} stopped={stoppedInTime}");
    }
}
