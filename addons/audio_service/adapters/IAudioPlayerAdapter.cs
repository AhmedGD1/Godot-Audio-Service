using Godot;

namespace AudioService.Adapters;

/// <summary>
/// Bridges Godot's three unrelated player types (AudioStreamPlayer, 2D, 3D). They share no base
/// exposing Stream/Bus/VolumeDb/PitchScale, so this keeps <c>PlayerPool</c> generic without boxing.
/// </summary>
public interface IAudioPlayerAdapter<TNode> where TNode : Node
{
    /// <summary>Configures the node and starts playback.</summary>
    void Play(TNode node, AudioStream stream, StringName bus, float volumeDb, float pitchScale);

    bool IsPlaying(TNode node);
}
