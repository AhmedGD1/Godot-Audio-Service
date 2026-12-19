# Extending

Audio Service is built as a small set of overridable pieces rather than a closed API. This page covers every extension seam, from smallest to largest change.

## Overview

| Seam | Override | Use for |
|---|---|---|
| Randomness | `SeedRng(ulong)` | Deterministic pitch variance (tests, replays) |
| Playback | `virtual Play` / `Play2D` / `Play3D` / `PlayStream` / `PlayStreamAsync` / `StopStream` / `SetStreamPaused` | Intercept or wrap playback entirely |
| Node type | `IAudioPlayerAdapter<TNode>` | Pool a node type Audio Service doesn't ship support for |
| Registration | `RegisterPooledBus(handler)` / `RegisterStreamedBus(handler)` | Wire your subclass into `AudioHost` |
| High-level API | C# 14 extension blocks on `AudioHost` | Add project-specific shortcuts |

None of these require modifying the library itself — every one is a subclass, an interface implementation, a registration call, or an extension method from your own code.

## Your own high-level API

`PlaySfx`, `PlaySfx2D`, `PlaySfx3D`, `PlayMusic`, and `StopMusic` are C# 14 extension members declared on `AudioHost`, not special-cased members. Add your own in an `extension(AudioHost host)` block the same way instead of modifying `AudioHost` itself:

```csharp
public static class MyAudioExtensions
{
    extension(AudioHost host)
    {
        public void PlayVoiceLine(AudioStream stream)
            => host.GetPooledBus("VoiceOver")?.Play(stream, new AudioOptions(VolumeDb: -2f));
    }
}
```

Register the bus those extensions target yourself; no buses are registered automatically.

## Deterministic randomness

The smallest override: no subclassing at all.

```csharp
AudioHost.Instance.RegisterPooledBus(AudioHost.SfxBus);
AudioHost.Instance.GetPooledBus(AudioHost.SfxBus)?.SeedRng(seed: 12345);
```

Every `PooledBusHandler` owns its own `RandomNumberGenerator`, used for `AudioOptions.PitchVariance`. Reseeding it makes pitch-variance rolls reproducible — useful for automated tests or deterministic replays where audio randomness shouldn't drift the outcome.

## Intercepting playback

Override `Play`/`Play2D`/`Play3D` (pooled) or `PlayStream`/`PlayStreamAsync`/`StopStream`/`SetStreamPaused` (streamed) to wrap or gate playback entirely. This is the seam to reach for when the decision has to happen *before* a player is even acquired, or when you need to run logic around the whole call.

**Example — log every SFX play:**

```csharp
public partial class LoggingPooledBusHandler : PooledBusHandler
{
    public LoggingPooledBusHandler(Node owner, StringName busName, int capacity)
        : base(owner, busName, capacity) { }

    public override AudioStreamPlayer Play(AudioStream stream, AudioOptions options)
    {
        GD.Print($"[Audio] Playing {stream?.ResourcePath}");
        return base.Play(stream, options);
    }
}
```

Calling `base.Play(...)` keeps the original pooling/pitch-variance behavior — you're wrapping it, not replacing it. You can also skip calling `base.Play` altogether to veto playback (e.g. a debounce that returns `null` if the same stream just played).

## Custom node types

The deepest seam: teach the pooling system about a node type it doesn't ship support for, by implementing `IAudioPlayerAdapter<TNode>` — the same interface `Player1DAdapter`/`Player2DAdapter`/`Player3DAdapter` implement for the built-in types.

```csharp
public readonly struct MyCustomPlayerAdapter : IAudioPlayerAdapter<MyCustomPlayer>
{
    public void Play(MyCustomPlayer node, AudioStream stream, StringName bus, float volumeDb, float pitchScale)
    {
        node.Stream = stream;
        node.Bus = bus;
        node.VolumeDb = volumeDb;
        node.PitchScale = pitchScale;
        node.Play();
    }

    public bool IsPlaying(MyCustomPlayer node) => node.Playing;
}
```

From a subclassed `PooledBusHandler`, call `CreatePool<MyCustomPlayer, MyCustomPlayerAdapter>()` and expose a method that plays through it with `Commit(pool, stream, options)` — this reuses all the existing pooling, capacity, and pitch-variance logic without duplicating any of it.

Pooled nodes are returned to the idle pool when they emit a signal named `finished`, so a custom node type must expose one (the built-in `AudioStreamPlayer` types all do); otherwise an error is logged and finished players aren't moved to the idle pool automatically (they can still be reclaimed lazily once the idle pool is empty).

Implement adapters as `readonly struct`, not `class` — this lets the JIT devirtualize the interface calls in the generic pooling code instead of going through interface dispatch.

## Registering a subclassed handler

However you've extended `PooledBusHandler` or `StreamedBusHandler`, wire it into `AudioHost` with the handler registration overloads. Nothing is registered automatically, so your handler is the only one for that bus unless you register another:

```csharp
var handler = new LoggingPooledBusHandler(AudioHost.Instance, "SFX", capacity: 16);
AudioHost.Instance.RegisterPooledBus(handler);

// later, fetch it back fully typed — no casting required:
var typed = AudioHost.Instance.GetPooledBus<LoggingPooledBusHandler>("SFX");
```

The handler is registered under its own `BusName` when that bus exists in the layout; passing a handler for a bus that already has one replaces the registry entry.
