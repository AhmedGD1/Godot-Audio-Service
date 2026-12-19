using System.Collections.Generic;
using Godot;

namespace AudioService;

internal sealed class BusRegistry<THandler>(string label) where THandler : class
{
    private readonly Dictionary<StringName, THandler> handlers = [];

    public bool Contains(StringName busName) => handlers.ContainsKey(busName);

    public void Set(StringName busName, THandler handler) => handlers[busName] = handler;

    public T Get<T>(StringName busName) where T : class, THandler
    {
        if (!handlers.TryGetValue(busName, out var handler))
        {
            GD.PushError($"[AudioService] {label} bus '{busName}' is not registered.");
            return null;
        }

        if (handler is T typed)
            return typed;

        GD.PushError($"[AudioService] {label} bus '{busName}' is registered as '{handler.GetType().Name}', not '{typeof(T).Name}'.");
        return null;
    }
}
