# Getting Started

## Installation

1. Copy `addons/audio_service` into your project's `addons/` folder.
2. Enable **Audio Service** under **Project → Project Settings → Plugins**.
3. Make sure the bus names you intend to use (for example `SFX`, `Music`, or any custom ones) exist in **Project → Audio Bus Layout**.

The plugin registers an `AudioHost` autoload for you — no manual autoload setup needed. Access it anywhere via `AudioHost.Instance`.

## Register your buses

No buses are registered automatically. Register the ones you want, usually once in an early startup script:

```csharp
AudioHost.Instance.RegisterPooledBus("SFX");
AudioHost.Instance.RegisterStreamedBus("Music");
```

The bus names must already exist in your project's **Audio Bus Layout**, or registration logs a console warning and the bus isn't added. Audio Service never creates buses in the layout for you.

## Your first sound

```csharp
AudioHost.Instance.PlaySfx(ClickSound);
```

That's it. `ClickSound` is any `AudioStream` (a `.wav`, `.ogg`, or `.mp3` resource). Behind the scenes, `AudioHost` pulls a player out of a pool, plays your sound, and returns the player to the pool automatically when it finishes — no node bookkeeping required on your part.

`PlaySfx*` targets the pooled bus named by `AudioHost.SfxBus` (`"SFX"`), so register `"SFX"` as pooled (or register a custom pooled handler for it) before using these shortcuts.

## Positional sound

```csharp
AudioHost.Instance.PlaySfx2D(ImpactSound, worldPosition2D);
AudioHost.Instance.PlaySfx3D(ImpactSound, worldPosition3D);
```

Same pooling behavior, but the returned player is positioned in world space so it pans/attenuates naturally.

## Music

```csharp
AudioHost.Instance.PlayMusic(GameplayTheme, fadeDuration: 1.5f);
AudioHost.Instance.StopMusic(fadeDuration: 3f);
```

Calling `PlayMusic` again while something is already playing crossfades automatically — the old track fades out while the new one fades in. You never have to track what's currently playing yourself.

`PlayMusic*`/`StopMusic` target the streamed bus named by `AudioHost.MusicBus` (`"Music"`), so register `"Music"` as streamed (or register a custom streamed handler for it) first.

`AudioHost` runs with `ProcessMode.Always`, so playback and fades keep running while the scene tree is paused.

## Next steps

- [API Reference](api-reference.md) — every public method on `AudioHost`, the handlers, and `AudioOptions`.
- [Custom Buses](custom-buses.md) — registering and using your own buses beyond `SFX`/`Music`.
- [Extending](extending.md) — subclassing handlers, custom node types, and custom extension methods.
