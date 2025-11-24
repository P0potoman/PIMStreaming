using Microsoft.Maui.Controls;
using PIMStreaming.Services;
using System;
using System.Threading;
using Microsoft.Maui.ApplicationModel;

namespace PIMStreaming.Pages;

public partial class PlayerPage : ContentPage
{
    IMediaPlayerService? _player;
    bool _isSeeking;
    Slider? _positionSlider;
    Label? _positionLabel;

    public PlayerPage()
    {
        InitializeComponent();
        _player = ServiceLocator.Get<IMediaPlayerService>();

        var playBtn = this.FindByName<Button>("PlayButton");
        var pauseBtn = this.FindByName<Button>("PauseButton");
        var stopBtn = this.FindByName<Button>("StopButton");
        _positionSlider = this.FindByName<Slider>("PositionSlider");
        _positionLabel = this.FindByName<Label>("PositionLabel");

        if (playBtn != null)
            playBtn.Clicked += async (_, _) => await (_player?.PlayAsync("https://sample-videos.com/audio/mp3/wave.mp3") ?? System.Threading.Tasks.Task.CompletedTask);
        if (pauseBtn != null)
            pauseBtn.Clicked += async (_, _) => await (_player?.PauseAsync() ?? System.Threading.Tasks.Task.CompletedTask);
        if (stopBtn != null)
            stopBtn.Clicked += async (_, _) => await (_player?.StopAsync() ?? System.Threading.Tasks.Task.CompletedTask);

        if (_positionSlider != null)
        {
            _positionSlider.ValueChanged += (_, e) =>
            {
                if (_isSeeking) return;
                // no-op; seek handled on drag completed
            };

            _positionSlider.DragCompleted += async (_, _) =>
            {
                if (_player == null) return;
                _isSeeking = true;
                var pos = _positionSlider.Value;
                System.Diagnostics.Debug.WriteLine($"[PlayerPage] Slider drag completed, seeking to {pos}");
                _player.SeekAsync(pos);
                _isSeeking = false;
            };
        }

        if (_player != null)
        {
            _player.PositionChanged += (_, _) =>
            {
                System.Diagnostics.Debug.WriteLine($"[PlayerPage] PositionChanged event received (pos={_player.Position}, dur={_player.Duration})");
                UpdatePosition();
            };
            _player.PlaybackStateChanged += (_, _) =>
            {
                System.Diagnostics.Debug.WriteLine("[PlayerPage] PlaybackStateChanged event received");
                UpdatePlaybackState();
            };
        }

        UpdatePlaybackState();
        UpdatePosition();
    }

    void UpdatePlaybackState()
    {
        System.Diagnostics.Debug.WriteLine($"[PlayerPage] UpdatePlaybackState called. IsPlaying={_player?.IsPlaying}");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var playBtn = this.FindByName<Button>("PlayButton");
            var pauseBtn = this.FindByName<Button>("PauseButton");
            if (_player?.IsPlaying == true)
            {
                if (playBtn != null) playBtn.IsEnabled = false;
                if (pauseBtn != null) pauseBtn.IsEnabled = true;
            }
            else
            {
                if (playBtn != null) playBtn.IsEnabled = true;
                if (pauseBtn != null) pauseBtn.IsEnabled = false;
            }
        });
    }

    void UpdatePosition()
    {
        System.Diagnostics.Debug.WriteLine($"[PlayerPage] UpdatePosition called. Position={_player?.Position} Duration={_player?.Duration}");
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_player == null) return;
            var duration = _player.Duration;
            var position = _player.Position;
            if (_positionLabel != null)
                _positionLabel.Text = $"{TimeSpan.FromSeconds(position).ToString(@"mm\:ss")} / {TimeSpan.FromSeconds(duration).ToString(@"mm\:ss")}";
            if (!_isSeeking && duration > 0 && _positionSlider != null)
            {
                _positionSlider.Maximum = duration;
                _positionSlider.Value = position;
            }
        });
    }
}