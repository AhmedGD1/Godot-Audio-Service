using System;
using AudioService.Handlers;
using Godot;

namespace AudioService;

public partial class AudioHost : Node
{
    /// <summary>Bus name used by the built-in <c>PlaySfx*</c> extension methods. Register it yourself to use them.</summary>
    public static readonly StringName SfxBus = "SFX";

    /// <summary>Bus name used by the built-in <c>PlayMusic*</c>/<c>StopMusic</c> extension methods. Register it yourself to use them.</summary>
    public static readonly StringName MusicBus = "Music";

    public static AudioHost Instance { get; private set; }

    private readonly BusRegistry<PooledBusHandler> pooledBuses = new("Pooled");
    private readonly BusRegistry<StreamedBusHandler> streamedBuses = new("Streamed");

    public override void _EnterTree()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    #region Register

    /// <summary>Creates a default pooled bus. Does nothing if the bus is already registered.</summary>
    public void RegisterPooledBus(StringName busName, int capacity = 8)
    {
        if (BusExists(busName) && !pooledBuses.Contains(busName))
            pooledBuses.Set(busName, new PooledBusHandler(this, busName, capacity));
    }

    /// <summary>Registers a custom handler for its own bus, replacing any existing one.</summary>
    public void RegisterPooledBus(PooledBusHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (BusExists(handler.BusName))
            pooledBuses.Set(handler.BusName, handler);
    }

    /// <summary>Creates a default streamed bus. Does nothing if the bus is already registered.</summary>
    public void RegisterStreamedBus(StringName busName)
    {
        if (BusExists(busName) && !streamedBuses.Contains(busName))
            streamedBuses.Set(busName, new StreamedBusHandler(this, busName));
    }

    /// <summary>Registers a custom handler for its own bus, replacing any existing one.</summary>
    public void RegisterStreamedBus(StreamedBusHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (BusExists(handler.BusName))
            streamedBuses.Set(handler.BusName, handler);
    }

    #endregion

    #region Bus Capture

    public T GetPooledBus<T>(StringName busName) where T : PooledBusHandler => pooledBuses.Get<T>(busName);

    public T GetStreamedBus<T>(StringName busName) where T : StreamedBusHandler => streamedBuses.Get<T>(busName);

    public PooledBusHandler GetPooledBus(StringName busName) => pooledBuses.Get<PooledBusHandler>(busName);

    public StreamedBusHandler GetStreamedBus(StringName busName) => streamedBuses.Get<StreamedBusHandler>(busName);

    #endregion

    #region Bus Control

#pragma warning disable CA1822
    /// <summary>Sets a bus volume from linear 0..1 (clamped); 0 maps to the -80 dB silence floor.</summary>
    public void SetBusVolume(StringName busName, float linearVolume)
    {
        if (!TryGetBusIndex(busName, out int idx))
            return;

        float clamped = Mathf.Clamp(linearVolume, 0f, 1f);
        AudioServer.SetBusVolumeDb(idx, clamped <= 0f ? -80f : Mathf.LinearToDb(clamped));
    }

    /// <summary>Gets a bus volume as linear 0..1; the -80 dB silence floor maps back to 0.</summary>
    public float GetBusVolume(StringName busName)
    {
        if (!TryGetBusIndex(busName, out int idx))
            return 0f;

        float db = AudioServer.GetBusVolumeDb(idx);
        return db <= -80f ? 0f : Mathf.DbToLinear(db);
    }

    public void SetBusMute(StringName busName, bool isMuted)
    {
        if (TryGetBusIndex(busName, out int idx))
            AudioServer.SetBusMute(idx, isMuted);
    }
#pragma warning restore CA1822

    #endregion

    private static bool BusExists(StringName busName) => TryGetBusIndex(busName, out _);

    private static bool TryGetBusIndex(StringName busName, out int index)
    {
        index = AudioServer.GetBusIndex(busName);
        if (index != -1)
            return true;

        GD.PushWarning($"[AudioService] Bus '{busName}' does not exist in Godot's AudioServer layout.");
        return false;
    }
}