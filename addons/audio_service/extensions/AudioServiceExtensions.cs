using System.Threading.Tasks;
using Godot;

namespace AudioService;

public static class AudioServiceExtensions
{
    #region SFX

    public static AudioStreamPlayer PlaySfx(this AudioHost host, AudioStream stream, float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f) => 
        host.GetPooledBus(AudioHost.SfxBus)?.Play(stream, new(volumeDb, pitchScale, pitchVariance));

    public static AudioStreamPlayer2D PlaySfx2D(this AudioHost host, AudioStream stream, Vector2 position, float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f) => 
        host.GetPooledBus(AudioHost.SfxBus)?.Play2D(stream, position, new(volumeDb, pitchScale, pitchVariance));

    public static AudioStreamPlayer3D PlaySfx3D(this AudioHost host, AudioStream stream, Vector3 position, float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f) => 
        host.GetPooledBus(AudioHost.SfxBus)?.Play3D(stream, position, new(volumeDb, pitchScale, pitchVariance));

    #endregion

    #region Streams

    public static void PlayStream(this AudioHost host, StringName busName, AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f) => 
        host.GetStreamedBus(busName)?.PlayStream(stream, fadeDuration, fromPosition);

    public static void StopStream(this AudioHost host, StringName busName, double fadeDuration = 1d) => 
        host.GetStreamedBus(busName)?.StopStream(fadeDuration);

    /// <returns>
    /// True if the stream finished playing on its own; false if it was interrupted
    /// by another PlayStream/PlayStreamAsync/StopStream call on the same bus before it finished,
    /// or could not be started.
    /// </returns>
    public static Task<bool> PlayStreamAsync(this AudioHost host, StringName busName, AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f)
    {
        var bus = host.GetStreamedBus(busName);
        return bus is null ? Task.FromResult(false) : bus.PlayStreamAsync(stream, fadeDuration, fromPosition);
    }

    #endregion

    #region Music

    public static void PlayMusic(this AudioHost host, AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f) => 
        host.PlayStream(AudioHost.MusicBus, stream, fadeDuration, fromPosition);

    public static void StopMusic(this AudioHost host, double fadeDuration = 1d) => 
        host.StopStream(AudioHost.MusicBus, fadeDuration);

    /// <returns>Same contract as <see cref="PlayStreamAsync"/>, on the Music bus.</returns>
    public static Task<bool> PlayMusicAsync(this AudioHost host, AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f) => 
        host.PlayStreamAsync(AudioHost.MusicBus, stream, fadeDuration, fromPosition);

    #endregion
}
