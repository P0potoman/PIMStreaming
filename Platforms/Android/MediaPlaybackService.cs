#if ANDROID
using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using Android.Runtime;
using AndroidX.Core.App;
using System;
using System.Threading.Tasks;
using System.Timers;
using PIMStreaming.Helpers;

namespace PIMStreaming.Platforms.Android
{
    [Service]
    public class MediaPlaybackService : Service
    {
        public const string ACTION_PLAY = "com.pimstreaming.action.PLAY";
        public const string ACTION_PAUSE = "com.pimstreaming.action.PAUSE";
        public const string ACTION_STOP = "com.pimstreaming.action.STOP";
        public const string ACTION_POSITION_UPDATE = "com.pimstreaming.action.POSITION_UPDATE";
        public const string ACTION_SEEK = "com.pimstreaming.action.SEEK";
        public const string EXTRA_URL = "extra_url";
        public const string EXTRA_POSITION = "extra_position";
        public const string EXTRA_DURATION = "extra_duration";

        const int NOTIFICATION_ID = 1001;
        const string CHANNEL_ID = "pimstreaming_media_channel";

        MediaPlayer? _player;
        string _currentUrl = "";
        System.Timers.Timer? _timer;

        public override void OnCreate()
        {
            base.OnCreate();
            Logger.Log("MediaPlaybackService: OnCreate");

            _player = new MediaPlayer();
            _player.SetWakeMode(global::Android.App.Application.Context, WakeLockFlags.Partial);
            CreateNotificationChannel();
        }

        public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
        {
            try
            {
                var action = intent?.Action;
                Logger.Log($"MediaPlaybackService: OnStartCommand action={action}");

                if (action == ACTION_PLAY)
                {
                    var url = intent?.GetStringExtra(EXTRA_URL);
                    Logger.Log($"ACTION_PLAY received url={url}");
                    if (!string.IsNullOrEmpty(url))
                    {
                        _ = PlayUrlAsync(url!);
                    }
                }
                else if (action == ACTION_PAUSE)
                {
                    Logger.Log("ACTION_PAUSE received");
                    if (_player?.IsPlaying == true)
                        _player?.Pause();
                    UpdateNotification();
                }
                else if (action == ACTION_SEEK)
                {
                    var pos = intent?.GetDoubleExtra(EXTRA_POSITION, 0.0) ?? 0.0;
                    Logger.Log($"ACTION_SEEK received pos={pos}");
                    if (_player != null) _player.SeekTo((int)(pos * 1000));
                }
                else if (action == ACTION_STOP)
                {
                    Logger.Log("ACTION_STOP received");
                    StopSelf();
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"MediaPlaybackService error: {ex}");
            }

            return StartCommandResult.Sticky;
        }

        async Task PlayUrlAsync(string url)
        {
            try
            {
                Logger.Log($"PlayUrlAsync start url={url}");

                if (_player == null)
                    _player = new MediaPlayer();

                if (_currentUrl != url)
                {
                    _player.Reset();
                    _player.SetDataSource(url);
                    var tcs = new TaskCompletionSource<bool>();
                    _player.Prepared += (s, e) => tcs.TrySetResult(true);
                    _player.PrepareAsync();
                    await tcs.Task;
                    _currentUrl = url;
                    Logger.Log("Player prepared");
                }

                _player.Start();
                Logger.Log("Player started");

                StartForeground(NOTIFICATION_ID, BuildNotification());
                StartPositionTimer();
            }
            catch (Exception ex)
            {
                Logger.Log($"PlayUrl error: {ex}");
            }
        }

        void StartPositionTimer()
        {
            Logger.Log("StartPositionTimer");

            _timer?.Stop();
            _timer = new System.Timers.Timer(1000);
            _timer.Elapsed += (s, e) => {
                try
                {
                    if (_player == null) return;
                    var pos = _player.CurrentPosition / 1000.0;
                    var dur = _player.Duration / 1000.0;
                    var i = new Intent(ACTION_POSITION_UPDATE);
                    i.PutExtra(EXTRA_POSITION, pos);
                    i.PutExtra(EXTRA_DURATION, dur);
                    SendBroadcast(i);

                    Logger.Log($"Broadcast position={pos} duration={dur}");
                }
                catch (Exception ex)
                {
                    Logger.Log($"Timer tick error: {ex}");
                }
            };
            _timer.Start();
        }

        void StopPositionTimer()
        {
            Logger.Log("StopPositionTimer");
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
        }

        void OnPrepared(object? sender, EventArgs? e)
        {
            if (_player == null) return;
            _player.Prepared -= OnPrepared;
            _player.Start();
            UpdateNotification();
        }

        Notification BuildNotification()
        {
            var intent = new Intent(this, typeof(MainActivity));
            intent.SetFlags(ActivityFlags.SingleTop);

            PendingIntentFlags baseFlags = PendingIntentFlags.UpdateCurrent;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
                baseFlags |= PendingIntentFlags.Immutable;

            var pendingIntent = PendingIntent.GetActivity(this, 0, intent, baseFlags);

            var builder = new NotificationCompat.Builder(this, CHANNEL_ID)
                .SetContentTitle("PIMStreaming")
                .SetContentText((_player?.IsPlaying == true) ? "Playing" : "Paused")
                .SetSmallIcon(global::Android.Resource.Drawable.IcMediaPlay)
                .SetContentIntent(pendingIntent)
                .SetOngoing(_player?.IsPlaying == true);

            // Add pause/play action
            var actionIntent = new Intent(this, typeof(MediaPlaybackService));
            actionIntent.SetAction((_player?.IsPlaying == true) ? ACTION_PAUSE : ACTION_PLAY);
            if (!(_player?.IsPlaying == true))
                actionIntent.PutExtra(EXTRA_URL, _currentUrl);

            var actionPending = PendingIntent.GetService(this, 1, actionIntent, baseFlags);
            var actionIcon = (_player?.IsPlaying == true) ? global::Android.Resource.Drawable.IcMediaPause : global::Android.Resource.Drawable.IcMediaPlay;
            builder.AddAction(actionIcon, (_player?.IsPlaying == true) ? "Pause" : "Play", actionPending);

            return builder.Build();
        }

        void UpdateNotification()
        {
            var notification = BuildNotification();
            var nm = NotificationManager.FromContext(this);
            nm.Notify(NOTIFICATION_ID, notification);
            Logger.Log("Notification updated");
        }

        void CreateNotificationChannel()
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(CHANNEL_ID, "Media Playback", NotificationImportance.Low)
                {
                    Description = "Media playback controls"
                };
                var nm = (NotificationManager?)GetSystemService(NotificationService);
                nm?.CreateNotificationChannel(channel);
                Logger.Log("Notification channel created");
            }
        }

        public override IBinder? OnBind(Intent? intent) => null;

        public override void OnDestroy()
        {
            base.OnDestroy();
            try
            {
                StopPositionTimer();
                if (_player != null)
                {
                    if (_player.IsPlaying) _player.Stop();
                    _player.Release();
                    _player = null;
                }
                Logger.Log("MediaPlaybackService destroyed");
            }
            catch (Exception ex)
            {
                Logger.Log($"OnDestroy error: {ex}");
            }
        }
    }
}
#endif
