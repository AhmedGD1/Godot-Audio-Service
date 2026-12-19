# Custom Buses

Every bus is opt-in. Nothing is registered automatically, so you can register only the buses your project needs, including the conventional `SFX` and `Music` buses if you use the helper extensions.

## Prerequisite

The bus name must already exist in **Project → Audio Bus Layout** before you register it. If it doesn't, registration logs a warning and the bus isn't registered — Audio Service never creates buses in the layout for you, it only attaches behavior to buses that already exist.

## Pooled custom bus

Use `Pooled` mode for anything fire-and-forget: UI sounds, footsteps, impacts.

```csharp
AudioHost.Instance.RegisterPooledBus("UI", capacity: 8);

var uiBus = AudioHost.Instance.GetPooledBus("UI");
uiBus?.Play(UiClickSound, new AudioOptions(VolumeDb: -3f));
```

Registering by name creates a default `PooledBusHandler` and does nothing if that bus is already registered. To register the conventional shortcut bus used by `PlaySfx*`:

```csharp
AudioHost.Instance.RegisterPooledBus(AudioHost.SfxBus); // "SFX"
```

`capacity` (must be at least 1) caps how many idle players are kept around per node type (1D/2D/3D each have their own pool). Once a bus's pool is full, additional finished players are freed instead of recycled. Note this only caps *idle* players, not how many sounds can play at once.

## Streamed custom bus

Use `Streamed` mode for anything long-running and singular: music, ambience, voice-over, a second music layer.

```csharp
AudioHost.Instance.RegisterStreamedBus("Ambience");

AudioHost.Instance.PlayStream("Ambience", AmbienceLoop, fadeDuration: 4f);
AudioHost.Instance.StopStream("Ambience", fadeDuration: 2f);
```

Registering by name creates a default `StreamedBusHandler` and does nothing if that bus is already registered. To register the conventional shortcut bus used by `PlayMusic*`/`StopMusic`:

```csharp
AudioHost.Instance.RegisterStreamedBus(AudioHost.MusicBus); // "Music"
```

`PlayMusic`/`StopMusic` are just `PlayStream`/`StopStream` pinned to `"Music"` — the underlying mechanism (two alternating channels, automatic crossfade) is identical for any streamed bus.

## Choosing pooled vs. streamed

| | Pooled | Streamed |
|---|---|---|
| Use for | Short one-shots, potentially many at once | Long-running, one active track at a time |
| Overlap behavior | Multiple instances play simultaneously | New track crossfades out the previous one |
| Backing nodes | A pool of `AudioStreamPlayer`(2D/3D), sized by `capacity` | Exactly two `AudioStreamPlayer` channels, alternated |

## Re-registering a bus

The name-based overloads (`RegisterPooledBus(busName, ...)` / `RegisterStreamedBus(busName)`) are intentionally idempotent: if a bus is already registered, the call does nothing. To replace a bus with a different handler, pass a handler instance to `RegisterPooledBus(PooledBusHandler)` / `RegisterStreamedBus(StreamedBusHandler)`; it's stored under the handler's `BusName` (provided that bus exists in the layout), replacing any previous handler for that name.

## Next steps

To register a bus backed by your own handler subclass instead of the default behavior, see [Extending](extending.md).
