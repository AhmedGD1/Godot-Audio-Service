# API Reference

## `AudioHost`

The autoload singleton (`AudioHost.Instance`) that owns every registered bus. It runs with `ProcessMode.Always`, so playback and fades keep running while the scene tree is paused.

**No buses are registered automatically.** Register each bus you intend to use (typically once in an early startup script) with the registration methods below. Buses named by the built-in shortcut methods are available through `AudioHost.SfxBus` (`"SFX"`) and `AudioHost.MusicBus` (`"Music"`), but they are only wired up if you register them.

### Registration

```csharp
void RegisterPooledBus(StringName busName, int capacity = 8)
void RegisterPooledBus(PooledBusHandler handler)

void RegisterStreamedBus(StringName busName)
void RegisterStreamedBus(StreamedBusHandler handler)
```

- The name-based overloads construct the default handler for you when `busName` exists in the project's **Audio Bus Layout**. `capacity` must be at least 1. If the bus is already registered, the call does nothing.
- The handler overloads accept a handler instance you've already built — use these to register a [subclassed handler](extending.md). The handler must be non-null; it is registered under `handler.BusName` when that bus exists in the layout, replacing any handler already registered for that name.
- A registration for a bus that doesn't exist in the layout logs a `PushWarning` and is skipped.

```csharp
// Typical startup setup
AudioHost.Instance.RegisterPooledBus(AudioHost.SfxBus);
AudioHost.Instance.RegisterStreamedBus(AudioHost.MusicBus);
```

### Retrieval

```csharp
PooledBusHandler GetPooledBus(StringName busName)
T GetPooledBus<T>(StringName busName) where T : PooledBusHandler

StreamedBusHandler GetStreamedBus(StringName busName)
T GetStreamedBus<T>(StringName busName) where T : StreamedBusHandler
```

The generic overloads return the handler pre-cast to `T` — use these to get back a subclassed handler without casting yourself. If the bus isn't registered, or is registered as a different type than `T`, both overloads log a `PushError` and return `null`.

### Bus volume / mute

```csharp
void SetBusVolume(StringName busName, float linearVolume) // 0..1, clamped
float GetBusVolume(StringName busName)                    // 0..1
void SetBusMute(StringName busName, bool isMuted)
```

Thin wrappers over Godot's `AudioServer`, working in linear volume (0–1) instead of decibels. `SetBusVolume` clamps the input to 0–1 and maps `0` to the `-80 dB` silence floor; `GetBusVolume` maps that floor back to `0`. Missing buses log a `PushWarning` and no-op (or return `0`). For anything not covered here, use `AudioServer` directly — `AudioHost` doesn't try to wrap the entire `AudioServer` API.

---

## `AudioServiceExtensions`

Extension members on `AudioHost`, declared using C# 14 extension blocks. These are the everyday API — not special-cased members — so you can add your own alongside them. Calls work exactly like instance methods on `AudioHost`.

```csharp
public static class AudioServiceExtensions
{
    extension(AudioHost host)
    {
        public AudioStreamPlayer PlaySfx(AudioStream stream,
            float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f)
        public AudioStreamPlayer2D PlaySfx2D(AudioStream stream, Vector2 position,
            float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f)
        public AudioStreamPlayer3D PlaySfx3D(AudioStream stream, Vector3 position,
            float volumeDb = 0f, float pitchScale = 1f, float pitchVariance = 0f)

        public void PlayStream(StringName busName, AudioStream stream,
            double fadeDuration = 1d, float fromPosition = 0f)
        public void StopStream(StringName busName, double fadeDuration = 1d)

        public void PlayMusic(AudioStream stream,
            double fadeDuration = 1d, float fromPosition = 0f)
        public void StopMusic(double fadeDuration = 1d)

        public Task<bool> PlayStreamAsync(StringName busName, AudioStream stream,
            double fadeDuration = 1d, float fromPosition = 0f)
        public Task<bool> PlayMusicAsync(AudioStream stream,
            double fadeDuration = 1d, float fromPosition = 0f)
    }
}
```

`PlaySfx*` are shortcuts for `GetPooledBus(AudioHost.SfxBus)?.Play*(...)` — they take `volumeDb`/`pitchScale`/`pitchVariance` as individual named parameters and wrap them into an `AudioOptions` internally, so most call sites never need to construct one directly. They return the pooled player instance; don't keep the reference across plays, since the player is reused for later sounds. The `SFX` bus must be registered as pooled first (or the call logs a `PushError` and returns `null`).

`PlayMusic`/`StopMusic`/`PlayMusicAsync` are shortcuts for the streamed bus named by `AudioHost.MusicBus` (`"Music"`). `PlayStream`/`StopStream`/`PlayStreamAsync` work against any streamed bus by name. The target bus must be registered as streamed first.

`PlayStreamAsync`/`PlayMusicAsync` return `true` if the stream finished playing on its own, or `false` if it was interrupted by another `PlayStream`/`PlayStreamAsync`/`StopStream` call on the same bus or could not be started (missing bus or null stream). A looping stream never finishes on its own, so the task stays pending until interrupted.

---

## `AudioOptions`

```csharp
public readonly record struct AudioOptions(
    float VolumeDb = 0f,
    float PitchScale = 1f,
    float PitchVariance = 0f
);
```

Passed to any `Play`/`PlaySfx*` call. `PitchVariance` adds a random offset (`± PitchVariance`) to `PitchScale` on every play, so repeated sounds (footsteps, clicks) don't sound identical. The randomness source is the owning `PooledBusHandler`'s RNG (see below) — seed it for deterministic output. A `PitchScale` of `0` (as from `default(AudioOptions)`) is treated as `1`, and the final pitch is clamped to at least `0.1`.

---

## `PooledBusHandler`

Backs a pooled bus (conventionally `"SFX"`). Unsealed; the playback entry points are `virtual`, so it's a supported base class for subclassing. Exposes `StringName BusName`.

```csharp
public StringName BusName { get; }

public PooledBusHandler(Node owner, StringName busName, int capacity, RandomNumberGenerator rng = null)

public virtual AudioStreamPlayer   Play(AudioStream stream, AudioOptions options)
public virtual AudioStreamPlayer2D Play2D(AudioStream stream, Vector2 position, AudioOptions options)
public virtual AudioStreamPlayer3D Play3D(AudioStream stream, Vector3 position, AudioOptions options)

public void SeedRng(ulong seed)

protected PlayerPool<TNode, TAdapter> CreatePool<TNode, TAdapter>()
    where TNode : Node, new()
    where TAdapter : struct, IAudioPlayerAdapter<TNode>

protected TNode Commit<TNode, TAdapter>(PlayerPool<TNode, TAdapter> pool,
    AudioStream stream, AudioOptions options)
    where TNode : Node, new()
    where TAdapter : struct, IAudioPlayerAdapter<TNode>
```

| Member | Purpose |
|---|---|
| `Play` / `Play2D` / `Play3D` | Entry points. Override to intercept playback entirely (logging, debouncing, concurrency limits). `Play2D`/`Play3D` position the returned player within world space. Null streams log a `PushError` and return `null`. |
| `SeedRng` | Reseeds the pitch-variance RNG for deterministic output. |
| `CreatePool` | Extension point: creates a `PlayerPool` for a custom node type using its adapter, backed by this handler's container node and `capacity`. |
| `Commit` | Validates the stream and plays it through the given pool using `AudioOptions` (rolling pitch variance). |

`capacity` must be at least 1. It caps the number of **idle** players kept per node type (1D/2D/3D each have their own pool); it does not cap how many sounds can play simultaneously.

A player is returned to the idle pool when its node emits the `finished` signal. Built-in `AudioStreamPlayer`/`2D`/`3D` nodes do; a custom node type used with a pool must expose a signal named `finished` as well (otherwise an error is logged). Players that stop without emitting `finished` (e.g. a looping stream stopped by hand) can still be reclaimed lazily — once the idle pool is empty, a later request scans active players for any that are no longer playing.

Positional (`2D`/`3D`) players are parented under the `AudioHost` autoload, i.e. in the root viewport / default `World3D`. In multi-viewport or custom-`World3D` setups, their panning and attenuation follow the root viewport's audio listener rather than a `SubViewport`'s listener.

---

## `StreamedBusHandler`

Backs a streamed bus (conventionally `"Music"`). Unsealed, with `virtual` entry points. Exposes `StringName BusName`.

```csharp
public StringName BusName { get; }

public StreamedBusHandler(Node owner, StringName busName)

public virtual void PlayStream(AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f)
public virtual Task<bool> PlayStreamAsync(AudioStream stream, double fadeDuration = 1d, float fromPosition = 0f)
public virtual void StopStream(double fadeDuration = 1d)
public virtual void SetStreamPaused(bool paused)
```

Internally alternates between two `AudioStreamPlayer` channels: starting a new stream sets the incoming channel to `-80 dB`, plays it, and fades it to `0 dB` while fading any playing outgoing channel out to `-80 dB` before stopping it. Only one `Tween` is active at a time — starting a new crossfade kills any in-flight one first. Passing a `null` stream logs a `PushError` and leaves current playback untouched.

`StopStream` fades out and stops every playing channel (including a channel still fading out from an interrupted crossfade) once the fade completes. `PlayStreamAsync` returns `true` when the stream finishes naturally, or `false` when interrupted by another play/stop call on the same bus or unable to start. `SetStreamPaused` pauses or resumes both channels.

---

## `IAudioPlayerAdapter<TNode>`

```csharp
public interface IAudioPlayerAdapter<TNode> where TNode : Node
{
    void Play(TNode node, AudioStream stream, StringName bus, float volumeDb, float pitchScale);
    bool IsPlaying(TNode node);
}
```

The seam that lets `PlayerPool`/`PooledBusHandler.Commit` pool any node type, not just the three built-in Godot player types. Implemented as `readonly struct`s (not classes) so calls are devirtualized/inlined by the JIT rather than going through interface dispatch.

Shipped implementations: `Player1DAdapter` (`AudioStreamPlayer`), `Player2DAdapter` (`AudioStreamPlayer2D`), `Player3DAdapter` (`AudioStreamPlayer3D`). See [Extending](extending.md#custom-node-types) for how to add your own.
