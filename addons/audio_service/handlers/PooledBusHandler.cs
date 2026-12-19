using System;
using AudioService.Adapters;
using Godot;

namespace AudioService.Handlers;

public class PooledBusHandler
{
    private readonly Node container;
    private readonly int capacity;

    private readonly PlayerPool<AudioStreamPlayer, Player1DAdapter> pool1D;
    private readonly PlayerPool<AudioStreamPlayer2D, Player2DAdapter> pool2D;
    private readonly PlayerPool<AudioStreamPlayer3D, Player3DAdapter> pool3D;

    private RandomNumberGenerator rng;

    public StringName BusName { get; }

    public PooledBusHandler(Node owner, StringName busName, int capacity, RandomNumberGenerator rng = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (capacity < 1)
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be at least 1.");

        BusName = busName;
        this.capacity = capacity;
        this.rng = rng ?? new RandomNumberGenerator { Seed = GD.Randi() };

        container = new Node { Name = $"{busName}_Pool" };
        owner.AddChild(container);

        pool1D = CreatePool<AudioStreamPlayer, Player1DAdapter>();
        pool2D = CreatePool<AudioStreamPlayer2D, Player2DAdapter>();
        pool3D = CreatePool<AudioStreamPlayer3D, Player3DAdapter>();
    }

    public void SeedRng(ulong seed) => rng = new RandomNumberGenerator { Seed = seed };

    #region Play

    public virtual AudioStreamPlayer Play(AudioStream stream, AudioOptions options) => Commit(pool1D, stream, options);

    public virtual AudioStreamPlayer2D Play2D(AudioStream stream, Vector2 position, AudioOptions options)
    {
        // Positional players start in Godot's internal physics step, so assigning the position
        // right after Play() lands before the first mix.
        var player = Commit(pool2D, stream, options);
        player?.GlobalPosition = position;
        return player;
    }

    public virtual AudioStreamPlayer3D Play3D(AudioStream stream, Vector3 position, AudioOptions options)
    {
        var player = Commit(pool3D, stream, options);
        player?.GlobalPosition = position;
        return player;
    }

    #endregion

    /// <summary>Extension point: create a pool for a custom node type, then play through it with <see cref="Commit"/>.</summary>
    protected PlayerPool<TNode, TAdapter> CreatePool<TNode, TAdapter>()
        where TNode : Node, new()
        where TAdapter : struct, IAudioPlayerAdapter<TNode>
    {
        return new(container, BusName, capacity);
    }

    protected TNode Commit<TNode, TAdapter>(PlayerPool<TNode, TAdapter> pool, AudioStream stream, AudioOptions options)
        where TNode : Node, new()
        where TAdapter : struct, IAudioPlayerAdapter<TNode>
    {
        if (stream == null)
        {
            GD.PushError($"[AudioService] Can't play a null pooled stream of bus: {BusName}.");
            return null;
        }

        return pool.Play(stream, options.VolumeDb, RollPitch(options));
    }

    private float RollPitch(AudioOptions options)
    {
        float pitch = options.PitchScale > 0f ? options.PitchScale : 1f;

        if (options.PitchVariance > 0f)
            pitch += rng.RandfRange(-options.PitchVariance, options.PitchVariance);

        return Mathf.Max(0.1f, pitch);
    }
}