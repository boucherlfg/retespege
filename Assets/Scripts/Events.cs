using System;
using System.Collections.Generic;

public static class Events
{
    public enum ID
    {
        Spawned,
        Despawned,
    }

    private static Dictionary<ID, List<Action<object>>> events = new();

    public static void Subscribe(ID id, Action<object> action)
    {
        events.TryAdd(id, new());
        events[id].Add(action);
    }

    public static void Unsubscribe(ID id, Action<object> action)
    {
        if (!events.TryGetValue(id, out var list))
            return;
        list.Remove(action);
    }

    public static void Invoke(ID id, object payload)
    {
        if (!events.TryGetValue(id, out var list))
            return;
        // Copy: handlers may spawn objects that subscribe while we iterate.
        new List<Action<object>>(list).ForEach(evt => evt.Invoke(payload));
    }
}

