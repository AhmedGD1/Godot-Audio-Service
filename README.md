# Audio Service

A lightweight, extensible audio management addon for Godot (C#). It gives you a single autoload — `AudioHost` — that manages **buses** for you, so you stop wiring up `AudioStreamPlayer` nodes by hand and start calling `PlaySfx()` / `PlayMusic()` instead.

```csharp
AudioHost.Instance.RegisterPooledBus("SFX");
AudioHost.Instance.RegisterStreamedBus("Music");

AudioHost.Instance.PlaySfx(ClickSound);
AudioHost.Instance.PlaySfx3D(ExplosionSound, worldPosition);
AudioHost.Instance.PlayMusic(GameplayTheme, fadeDuration: 1.5f);
```

## Why

Godot gives you `AudioStreamPlayer`, `AudioStreamPlayer2D`, and `AudioStreamPlayer3D` as raw building blocks. Audio Service adds the layer most games end up hand-rolling on top of them:

- **Pooling** — one-shot sounds reuse a pool of players per bus instead of spawning/freeing nodes constantly.
- **Crossfading** — streamed audio alternates between two channels and tweens volume automatically.
- **Bus-driven behavior** — behavior (pooled vs. streamed) is attached to a Godot audio bus, not scattered across scenes.

## Installation

1. Copy `addons/audio_service` into your project's `addons/` folder.
2. Enable **Audio Service** under **Project → Project Settings → Plugins**.
3. Make sure the bus names you intend to use (for example `SFX`, `Music`, or any custom ones) exist in **Project → Audio Bus Layout**.

The plugin registers an `AudioHost` autoload for you — no manual autoload setup needed.

## Quick start

**No buses are registered automatically.** Register the buses you want yourself, typically once in an early startup script:

```csharp
AudioHost.Instance.RegisterPooledBus("SFX");
AudioHost.Instance.RegisterStreamedBus("Music");
```

Then use them:

```csharp
// One-shot SFX
AudioHost.Instance.PlaySfx(ClickSound);

// Positional SFX (2D / 3D)
AudioHost.Instance.PlaySfx2D(ImpactSound, worldPosition2D);
AudioHost.Instance.PlaySfx3D(ImpactSound, worldPosition3D);

// Per-call tuning: quieter, slightly pitched up, with variance so repeats don't sound identical
AudioHost.Instance.PlaySfx(ClickSound,
    volumeDb: -4f,
    pitchScale: 1.1f,
    pitchVariance: 0.05f
);

// Music, crossfaded automatically between two channels
AudioHost.Instance.PlayMusic(GameplayTheme, fadeDuration: 1.5f);
AudioHost.Instance.StopMusic(fadeDuration: 3f);
```

The built-in extension members target two conventional bus names:

| Bus     | Mode     | Meaning |
|---------|----------|---------|
| `SFX`   | Pooled   | Fire-and-forget one-shots, players are recycled |
| `Music` | Streamed | Long-running tracks, crossfaded via two alternating channels |

`PlaySfx*` uses the pooled bus named by `AudioHost.SfxBus` (`"SFX"`), and `PlayMusic*`/`StopMusic` use the streamed bus named by `AudioHost.MusicBus` (`"Music"`). Register them (or replace them with custom handlers) only if you want to use those shortcut methods. Everything else can use any bus name you register.

## Custom buses

You aren't limited to `SFX` and `Music`. Register any bus your project's audio layout defines:

```csharp
AudioHost.Instance.RegisterPooledBus("UI", capacity: 8);
AudioHost.Instance.RegisterStreamedBus("Ambience");

// Pooled: fetch the handler and play directly
var uiBus = AudioHost.Instance.GetPooledBus("UI");
uiBus?.Play(UiClickSound, new AudioOptions(VolumeDb: -3f));

// Streamed: use the PlayStream/StopStream helpers
AudioHost.Instance.PlayStream("Ambience", AmbienceLoop, fadeDuration: 4f);
```

The bus name must already exist in your project's Audio Bus Layout — otherwise registration logs a console warning and the bus isn't added.

## Designed to be extended

Audio Service is deliberately built as a small set of overridable pieces rather than a closed API. Reach past the convenience methods whenever you need to:

- **Subclass the bus handlers.** `PooledBusHandler` and `StreamedBusHandler` are unsealed with `virtual` entry points (`Play` / `Play2D` / `Play3D` / `PlayStream` / `PlayStreamAsync` / `StopStream` / `SetStreamPaused`), so you can override playback behavior wholesale — e.g. add a concurrency cap, layer in analytics, or change how a bus responds to `Play`.
- **Register your own handler instance.** `AudioHost.RegisterPooledBus(handler)` and `RegisterStreamedBus(handler)` accept a handler instance you construct yourself (replacing any handler already registered for that bus), and the matching generic `GetPooledBus<T>` / `GetStreamedBus<T>` return it back fully typed — no casting required.
- **Add new player types.** Pooling logic is written once, generically, against `IAudioPlayerAdapter<TNode>` — implement that interface for a new node type and the same pooling pipeline (via `CreatePool` and `Commit`) can pool it. `Player1DAdapter`, `Player2DAdapter`, and `Player3DAdapter` are the three adapters shipped out of the box.
- **Add your own high-level API.** `PlaySfx`, `PlaySfx2D`, `PlaySfx3D`, `PlayMusic`, and `StopMusic` are declared as C# 14 extension members on `AudioHost` in `AudioServiceExtensions.cs` (inside an `extension(AudioHost host)` block) — not special-cased members. Add your own the same way (e.g. `PlayVoiceLine`, `DuckMusic`) instead of modifying `AudioHost` itself.
- **Control randomness.** Each `PooledBusHandler` takes an optional `RandomNumberGenerator` at construction (or reseed later via `SeedRng(ulong)`), so pitch-variance rolls can be made deterministic — useful for replays or tests.
- **Bus volume/mute helpers.** `SetBusVolume`, `GetBusVolume`, and `SetBusMute` on `AudioHost` work off linear volume (0–1, clamped) and wrap Godot's `AudioServer` for you, but you can always drop to `AudioServer` directly for anything more advanced.

```csharp
// Example: a custom pooled handler subclass registered with the handler-instance overload
public class CustomPooledBusHandler : PooledBusHandler
{
    public CustomPooledBusHandler(Node owner, StringName busName, int capacity, RandomNumberGenerator rng = null)
        : base(owner, busName, capacity, rng) { }

    // override Play / Play2D / Play3D here to customize playback behavior
}

AudioHost.Instance.RegisterPooledBus(new CustomPooledBusHandler(AudioHost.Instance, "SFX", capacity: 16));
var handler = AudioHost.Instance.GetPooledBus<CustomPooledBusHandler>("SFX"); // typed, no cast
```

`AudioHost` runs with `ProcessMode.Always`, so playback and fades keep running while the scene tree is paused.

## Documentation

- [Getting Started](docs/getting-started.md)
- [API Reference](docs/api-reference.md)
- [Custom Buses](docs/custom-buses.md)
- [Extending](docs/extending.md)
