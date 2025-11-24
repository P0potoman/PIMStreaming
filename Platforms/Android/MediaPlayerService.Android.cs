#if ANDROID
using Android.Content;
using PIMStreaming.Services;
using System.Threading.Tasks;
using System;
using PIMStreaming.Helpers;

namespace PIMStreaming.Platforms.Android
{
    public class MediaPlayerServiceAndroid : IMediaPlayerService
    {
        public double Position { get; private set; }
        public double Duration { get; private set; }

        public event EventHandler? PositionChanged;
        public event EventHandler? PlaybackStateChanged;

        BroadcastReceiver? _positionReceiver;

        public Task InitializeAsync()
        {
            // Register broadcast receiver for position updates (from MediaPlaybackService)
            try
            {
                var filter = new IntentFilter(MediaPlaybackService.ACTION_POSITION_UPDATE);
                _positionReceiver = new PositionBroadcastReceiver(this);
                global::Android.App.Application.Context.RegisterReceiver(_positionReceiver, filter);
                Logger.Log("[MediaPlayerServiceAndroid] PositionBroadcastReceiver registered");
            }
            catch (Exception ex)
            {
                Logger.Log($"[MediaPlayerServiceAndroid] RegisterReceiver error: {ex}");
            }

            return Task.CompletedTask;
        }

        public Task PauseAsync()
        {
            var intent = new Intent(global::Android.App.Application.Context, typeof(MediaPlaybackService));
            intent.SetAction(MediaPlaybackService.ACTION_PAUSE);
            global::Android.App.Application.Context.StartService(intent);
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
            Logger.Log("[MediaPlayerServiceAndroid] PauseAsync requested - event fired");
            return Task.CompletedTask;
        }

        public Task PlayAsync(string url, System.Threading.CancellationToken cancellationToken = default)
        {
            var intent = new Intent(global::Android.App.Application.Context, typeof(MediaPlaybackService));
            intent.SetAction(MediaPlaybackService.ACTION_PLAY);
            intent.PutExtra(MediaPlaybackService.EXTRA_URL, url);
            if (global::Android.OS.Build.VERSION.SdkInt >= global::Android.OS.BuildVersionCodes.O)
                global::Android.App.Application.Context.StartForegroundService(intent);
            else
                global::Android.App.Application.Context.StartService(intent);

            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
            Logger.Log($"[MediaPlayerServiceAndroid] PlayAsync requested url={url} - event fired");
            return Task.CompletedTask;
        }

        public Task SeekAsync(double positionSeconds)
        {
            var intent = new Intent(global::Android.App.Application.Context, typeof(MediaPlaybackService));
            intent.SetAction(MediaPlaybackService.ACTION_SEEK);
            intent.PutExtra(MediaPlaybackService.EXTRA_POSITION, positionSeconds);
            if (global::Android.OS.Build.VERSION.SdkInt >= global::Android.OS.BuildVersionCodes.O)
                global::Android.App.Application.Context.StartForegroundService(intent);
            else
                global::Android.App.Application.Context.StartService(intent);

            Position = positionSeconds;
            PositionChanged?.Invoke(this, EventArgs.Empty);
            Logger.Log($"[MediaPlayerServiceAndroid] SeekAsync requested pos={positionSeconds} - event fired");
            return Task.CompletedTask;
        }

        public bool IsPlaying => false;

        public Task StopAsync()
        {
            var intent = new Intent(global::Android.App.Application.Context, typeof(MediaPlaybackService));
            intent.SetAction(MediaPlaybackService.ACTION_STOP);
            try
            {
                global::Android.App.Application.Context.StartService(intent);

                if (_positionReceiver != null)
                {
                    try { global::Android.App.Application.Context.UnregisterReceiver(_positionReceiver); } catch (Exception ex) { Logger.Log($"[MediaPlayerServiceAndroid] UnregisterReceiver error: {ex}"); }
                    _positionReceiver = null;
                    Logger.Log("[MediaPlayerServiceAndroid] PositionBroadcastReceiver unregistered");
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"[MediaPlayerServiceAndroid] StopAsync error: {ex}");
            }

            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
            Logger.Log("[MediaPlayerServiceAndroid] StopAsync requested - event fired");
            return Task.CompletedTask;
        }

        // Called by BroadcastReceiver when service sends position updates
        public void NotifyPosition(double pos, double duration)
        {
            Position = pos;
            Duration = duration;
            Logger.Log($"[MediaPlayerServiceAndroid] NotifyPosition pos={pos} dur={duration}");
            PositionChanged?.Invoke(this, EventArgs.Empty);
        }

        class PositionBroadcastReceiver : BroadcastReceiver
        {
            readonly MediaPlayerServiceAndroid _owner;
            public PositionBroadcastReceiver(MediaPlayerServiceAndroid owner) => _owner = owner;

            public override void OnReceive(Context? context, Intent? intent)
            {
                try
                {
                    if (intent == null) return;
                    double pos = intent.GetDoubleExtra(MediaPlaybackService.EXTRA_POSITION, 0.0);
                    double dur = intent.GetDoubleExtra(MediaPlaybackService.EXTRA_DURATION, 0.0);
                    _owner.NotifyPosition(pos, dur);
                }
                catch (Exception ex)
                {
                    Logger.Log($"[MediaPlayerServiceAndroid] PositionReceiver OnReceive error: {ex}");
                }
            }
        }
    }
}
#endif
