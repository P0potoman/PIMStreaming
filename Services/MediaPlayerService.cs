using System;
using System.Threading;
using System.Threading.Tasks;

namespace PIMStreaming.Services;

// Simple cross-platform MediaPlayer using MediaElement for prototyping.
public class MediaPlayerService : IMediaPlayerService
{
    public bool IsPlaying => false;

    public double Position => 0;
    public double Duration => 0;

    public event EventHandler? PositionChanged;
    public event EventHandler? PlaybackStateChanged;

    public Task InitializeAsync() => Task.CompletedTask;

    public Task PauseAsync()
    {
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task PlayAsync(string url, CancellationToken cancellationToken = default)
    {
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task SeekAsync(double positionSeconds)
    {
        PositionChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }
}
