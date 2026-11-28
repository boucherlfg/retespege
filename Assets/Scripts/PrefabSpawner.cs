using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable: every <see cref="interval"/> ± <see cref="variance"/> seconds spawns <see cref="prefab"/> next to this
/// object (e.g. a burrow spawning rabbits). The cap counts every living instance of that prefab in the world,
/// no matter which spawner made it, so several spawners share one limit.
/// </summary>
public class PrefabSpawner : MonoBehaviour
{
    [SerializeField] private GameObject prefab;
    [Tooltip("Maximum living instances of the prefab in the whole world.")]
    [SerializeField, Min(0)] private int maxAlive = 50;
    [SerializeField, Min(0f)] private float interval = 30f;
    [SerializeField, Min(0f)] private float variance = 5f;
    [Tooltip("Spawned at a random distance between these values from this object.")]
    [SerializeField, Min(0f)] private float minRadius = 0.4f;
    [SerializeField, Min(0f)] private float maxRadius = 0.8f;

    private static readonly Dictionary<GameObject, int> Alive = new();

    private float remaining;
    private TerrainGenerator terrain;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Alive.Clear();

    private void OnEnable() => remaining = NextDelay();

    private float NextDelay() => Mathf.Max(0.1f, interval + Random.Range(-variance, variance));

    private void Update()
    {
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;

        remaining = NextDelay();
        if (prefab == null) return;
        Alive.TryGetValue(prefab, out var count);
        if (count >= maxAlive) return;

        var instance = Instantiate(prefab, PickPosition(), Quaternion.identity, transform.parent);
        instance.name = prefab.name;
        Alive[prefab] = count + 1;
        instance.AddComponent<Tracker>().Prefab = prefab;
        foreach (var listener in instance.GetComponents<ISpawnedBy>()) listener.OnSpawnedBy(transform);
    }

    private Vector2 PickPosition()
    {
        if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();

        var position = (Vector2)transform.position;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            position = (Vector2)transform.position + Random.insideUnitCircle.normalized * Random.Range(minRadius, Mathf.Max(minRadius, maxRadius));
            var type = terrain != null ? terrain.TypeAtWorld(position) : null;
            if (type == null || !type.Collidable) break; // not in water
        }

        return position;
    }

    /// <summary>Added to spawned instances so the world-wide count drops when they are destroyed.</summary>
    private class Tracker : MonoBehaviour
    {
        public GameObject Prefab;

        private void OnDestroy()
        {
            if (Prefab != null && Alive.TryGetValue(Prefab, out var count))
                Alive[Prefab] = Mathf.Max(0, count - 1);
        }
    }
}
