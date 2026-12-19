using System.Threading.Tasks;
using Godot;

namespace AudioService;

public static class AudioServiceExtensions
{
    extension(AudioHost host)
    {
        #region SFX

        public AudioStreamPlayer PlaySfx(AudioStream stream, float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f) =>
            host.GetPooledBus(AudioHost.SfxBus)?.Play(stream, new(volumeDb, pitchScale, pitchVariance));

        public AudioStreamPlayer2D PlaySfx2D(AudioStream stream, Vector2 position, float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f) =>
            host.GetPooledBus(AudioHost.SfxBus)?.Play2D(stream, position, new(volumeDb, pitchScale, pitchVariance));

        public AudioStreamPlayer3D PlaySfx3D(AudioStream stream, Vector3 position, float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f) =>
            host.GetPooledBus(AudioHost.SfxBus)?.Play3D(stream, position, new(volumeDb, pitchScale, pitchVariance));

        #endregion

        #region Streams

        public void PlayStream(StringName busName, AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f) =>
            host.GetStreamedBus(busName)?.PlayStream(stream, fadeDuration, fromPosition);

        public void StopStream(StringName busName, double fadeDuration = 1d) =>
            host.GetStreamedBus(busName)?.StopStream(fadeDuration);

        /// <returns>
        /// True if the stream finished playing on its own; false if it was interrupted
        /// by another PlayStream/PlayStreamAsync/StopStream call on the same bus before it finished,
        /// or could not be started.
        /// </returns>
        public Task<bool> PlayStreamAsync(StringName busName, AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f)
        {
            var bus = host.GetStreamedBus(busName);
            return bus is null ? Task.FromResult(false) : bus.PlayStreamAsync(stream, fadeDuration, fromPosition);
        }

        #endregion

        #region Music

        public void PlayMusic(AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f) =>
            host.PlayStream(AudioHost.MusicBus, stream, fadeDuration, fromPosition);

        public void StopMusic(double fadeDuration = 1d) =>
            host.StopStream(AudioHost.MusicBus, fadeDuration);

        /// <returns>Same contract as <see cref="PlayStreamAsync"/>, on the Music bus.</returns>
        public Task<bool> PlayMusicAsync(AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f) =>
            host.PlayStreamAsync(AudioHost.MusicBus, stream, fadeDuration, fromPosition);

        #endregion
    }
}
