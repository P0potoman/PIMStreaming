using System;
using System.Threading;
using System.Threading.Tasks;

namespace PIMStreaming.Services;

public interface IMediaPlayerService
{
    Task InitializeAsync();
    Task PlayAsync(string url, CancellationToken cancellationToken = default);
    Task PauseAsync();
    Task StopAsync();
    Task SeekAsync(double positionSeconds);
    bool IsPlaying { get; }

    // Status
    double Position { get; }
    double Duration { get; }

    event EventHandler? PositionChanged;
    event EventHandler? PlaybackStateChanged;
}