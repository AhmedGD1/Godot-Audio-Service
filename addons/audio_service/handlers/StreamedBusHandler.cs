using System;
using System.Threading.Tasks;
using Godot;

namespace AudioService.Handlers;

public class StreamedBusHandler
{
    private const float MUTE = -80f;
    private const float NORMAL = 0f;

    private static readonly NodePath PropertyVolumeDb = "volume_db";

    private readonly Node owner;
    private readonly AudioStreamPlayer channelA;
    private readonly AudioStreamPlayer channelB;

    private Tween tween;
    private AudioStreamPlayer activeChannel;
    private TaskCompletionSource<bool> pendingPlay;

    public StringName BusName { get; }

    public StreamedBusHandler(Node owner, StringName busName)
    {
        ArgumentNullException.ThrowIfNull(owner);

        this.owner = owner;
        BusName = busName;

        channelA = CreateChannel("A");
        channelB = CreateChannel("B");
    }

    public virtual void PlayStream(AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f)
    {
        if (stream is null)
        {
            GD.PushError($"[AudioService] Can't play a null streamed stream of bus: {BusName}.");
            return;
        }

        CancelPendingPlay();
        SetStreamPaused(false);

        var incoming = activeChannel == channelA ? channelB : channelA;
        var outgoing = incoming == channelA ? channelB : channelA;
        double duration = Math.Max(0d, fadeDuration);

        incoming.VolumeDb = MUTE;
        incoming.Stream = stream;
        incoming.Play(Mathf.Max(0f, fromPosition));
        activeChannel = incoming;

        var fade = BeginFade();
        fade.TweenProperty(incoming, PropertyVolumeDb, NORMAL, duration);

        if (outgoing.Playing)
            FadeOut(fade, outgoing, duration);
    }

    /// <summary>Completes true when the stream finishes on its own, false when interrupted or not started.</summary>
    public virtual async Task<bool> PlayStreamAsync(AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f)
    {
        PlayStream(stream, fadeDuration, fromPosition);

        var player = activeChannel;
        if (player is null || !player.Playing || player.Stream != stream)
            return false;

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnFinished() => tcs.TrySetResult(true);

        pendingPlay = tcs;
        player.Finished += OnFinished;

        try
        {
            return await tcs.Task;
        }
        finally
        {
            player.Finished -= OnFinished;

            if (ReferenceEquals(pendingPlay, tcs))
                pendingPlay = null;
        }
    }

    public virtual void StopStream(double fadeDuration = 1d)
    {
        CancelPendingPlay();

        if (!channelA.Playing && !channelB.Playing)
            return;

        double duration = Math.Max(0d, fadeDuration);
        var fade = BeginFade();

        if (channelA.Playing) FadeOut(fade, channelA, duration);
        if (channelB.Playing) FadeOut(fade, channelB, duration);
    }

    public virtual void SetStreamPaused(bool paused)
    {
        channelA.StreamPaused = paused;
        channelB.StreamPaused = paused;
    }

    private AudioStreamPlayer CreateChannel(string suffix)
    {
        var channel = new AudioStreamPlayer { Bus = BusName, Name = $"{BusName}_Channel{suffix}" };
        owner.AddChild(channel);
        return channel;
    }

    private Tween BeginFade()
    {
        if (tween != null && tween.IsValid())
            tween.Kill();

        tween = owner.CreateTween().SetParallel();
        return tween;
    }

    private static void FadeOut(Tween fade, AudioStreamPlayer channel, double duration)
    {
        fade.TweenProperty(channel, PropertyVolumeDb, MUTE, duration);
        fade.TweenCallback(Callable.From(channel.Stop)).SetDelay(duration);
    }

    private void CancelPendingPlay()
    {
        var pending = pendingPlay;
        pendingPlay = null;
        pending?.TrySetResult(false);
    }
}