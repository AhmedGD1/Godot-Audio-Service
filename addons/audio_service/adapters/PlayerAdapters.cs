using Godot;

namespace AudioService.Adapters;

public readonly struct Player1DAdapter : IAudioPlayerAdapter<AudioStreamPlayer>
{
    public void Play(AudioStreamPlayer node, AudioStream stream, StringName bus, float volumeDb, float pitchScale)
    {
        node.Stream = stream;
        node.Bus = bus;
        node.VolumeDb = volumeDb;
        node.PitchScale = pitchScale;
        node.Play();
    }

    public bool IsPlaying(AudioStreamPlayer node) => node.Playing;
}

public readonly struct Player2DAdapter : IAudioPlayerAdapter<AudioStreamPlayer2D>
{
    public void Play(AudioStreamPlayer2D node, AudioStream stream, StringName bus, float volumeDb, float pitchScale)
    {
        node.Stream = stream;
        node.Bus = bus;
        node.VolumeDb = volumeDb;
        node.PitchScale = pitchScale;
        node.Play();
    }

    public bool IsPlaying(AudioStreamPlayer2D node) => node.Playing;
}

public readonly struct Player3DAdapter : IAudioPlayerAdapter<AudioStreamPlayer3D>
{
    public void Play(AudioStreamPlayer3D node, AudioStream stream, StringName bus, float volumeDb, float pitchScale)
    {
        node.Stream = stream;
        node.Bus = bus;
        node.VolumeDb = volumeDb;
        node.PitchScale = pitchScale;
        node.Play();
    }

    public bool IsPlaying(AudioStreamPlayer3D node) => node.Playing;
}
