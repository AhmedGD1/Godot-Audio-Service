using System.Collections.Generic;
using AudioService.Adapters;
using Godot;

namespace AudioService.Handlers;

/// <summary>
/// Reuses player nodes of one type. <c>capacity</c> caps how many idle players are kept for reuse;
/// it does not limit how many play at once.
/// </summary>
public sealed class PlayerPool<TNode, TAdapter>
    where TNode : Node, new()
    where TAdapter : struct, IAudioPlayerAdapter<TNode>
{
    private readonly Node container;
    private readonly StringName busName;
    private readonly int capacity;
    private readonly TAdapter adapter = new();

    private readonly Stack<TNode> idle = new();
    private readonly List<TNode> active = [];

    public PlayerPool(Node container, StringName busName, int capacity)
    {
        this.container = container;
        this.busName = busName;
        this.capacity = capacity;
    }

    public TNode Play(AudioStream stream, float volumeDb, float pitchScale)
    {
        var player = Rent();
        adapter.Play(player, stream, busName, volumeDb, pitchScale);
        return player;
    }

    private TNode Rent()
    {
        while (idle.TryPop(out var pooled))
        {
            if (!GodotObject.IsInstanceValid(pooled))
                continue;

            active.Add(pooled);
            return pooled;
        }

        // Nothing idle: take back a player that was stopped by hand or never finished (Stop() doesn't
        // emit `finished`). It is still tracked in `active`, so it is returned as-is.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var candidate = active[i];

            if (!GodotObject.IsInstanceValid(candidate))
                active.RemoveAt(i);
            else if (!adapter.IsPlaying(candidate))
                return candidate;
        }

        var created = Create();
        active.Add(created);
        return created;
    }

    private void Release(TNode player)
    {
        // Ignore stale signals: the node was reclaimed and is playing something new (it will be
        // released by its own `finished`), or it was already released.
        if (adapter.IsPlaying(player) || !active.Remove(player))
            return;

        if (idle.Count >= capacity) player.QueueFree();
        else idle.Push(player);
    }

    private TNode Create()
    {
        var player = new TNode();
        container.AddChild(player);

        var error = player.Connect(AudioStreamPlayer.SignalName.Finished, Callable.From(() => Release(player)));
        if (error != Error.Ok)
            GD.PushError($"[AudioService] Node type '{typeof(TNode).Name}' does not expose a usable 'finished' signal; its players will only be recycled when stopped.");

        return player;
    }
}
