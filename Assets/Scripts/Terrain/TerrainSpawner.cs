using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// Population phase run by <see cref="TerrainGenerator"/> after the terrain is generated: scatters prefabs
/// (trees, rocks, grass...) on the terrain types each rule allows. Rules are applied in order and a tile
/// holds at most one object, so earlier rules have priority.
/// </summary>
[RequireComponent(typeof(TerrainGenerator))]
public class TerrainSpawner : MonoBehaviour
{
    [Serializable]
    public class SpawnRule
    {
        public string label;
        public GameObject prefab;
        [Tooltip("Terrain types this can spawn on.")]
        public TerrainTypeData[] terrains;
        [Min(0)] [Tooltip("How many to spawn. Capped by the number of free eligible tiles.")]
        public int amount = 50;
    }

    [SerializeField] private SpawnRule[] rules = Array.Empty<SpawnRule>();
    [Tooltip("Random offset inside the tile, so objects don't sit on a visible grid.")]
    [SerializeField, Range(0f, 0.5f)] private float jitter = 0.35f;

    [SerializeField] private int seed = 4242;

    private const string ContainerName = "Spawned";

    /// <summary>Re-spawns everything on the current terrain (generating the terrain first if there is none).</summary>
    [Button(ButtonSizes.Large)]
    public void Generate()
    {
        var generator = GetComponent<TerrainGenerator>();
        if (generator.TypeAt(generator.Origin) == null) generator.Generate(); // no map yet; this also populates
        else
        {
            Populate(generator);
            generator.RescanPathfinding();
        }
    }

    [Button("New Random Seed + Generate")]
    public void GenerateWithNewSeed()
    {
        seed = UnityEngine.Random.Range(0, 1000000);
        Generate();
    }

    public void Populate(TerrainGenerator generator)
    {
        Clear();
        if (rules == null || rules.Length == 0) return;

        var container = new GameObject(ContainerName);
        container.transform.SetParent(transform, false);
        // Spawned in the editor = preview only: never saved into the scene.
        var preview = !Application.isPlaying;
        if (preview) container.hideFlags = HideFlags.DontSave;

        var rng = new System.Random(seed);
        var occupied = new HashSet<Vector3Int>();
        var size = generator.Size;

        foreach (var rule in rules)
        {
            if (rule == null || rule.prefab == null || rule.terrains == null) continue;

            // Free tiles of the allowed terrains.
            var candidates = new List<Vector3Int>();
            for (var x = 0; x < size.x; x++)
                for (var y = 0; y < size.y; y++)
                {
                    var cell = generator.Origin + new Vector3Int(x, y, 0);
                    if (occupied.Contains(cell)) continue;
                    if (Array.IndexOf(rule.terrains, generator.TypeAt(cell)) < 0) continue;
                    candidates.Add(cell);
                }

            var count = Mathf.Min(rule.amount, candidates.Count);
            if (count < rule.amount)
                Debug.LogWarning($"TerrainSpawner: only room for {count} of {rule.amount} '{rule.label}'.", this);

            for (var i = 0; i < count; i++)
            {
                // Partial Fisher-Yates: pick a random remaining candidate.
                var pick = rng.Next(i, candidates.Count);
                (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
                var cell = candidates[i];

                occupied.Add(cell);
                var offset = new Vector2(
                    ((float)rng.NextDouble() * 2f - 1f) * jitter,
                    ((float)rng.NextDouble() * 2f - 1f) * jitter);
                var position = (Vector2)generator.CellCenter(cell) + offset;

                var instance = Instantiate(rule.prefab, position, Quaternion.identity, container.transform);
                instance.name = rule.prefab.name;
                if (preview) instance.hideFlags = HideFlags.DontSave;
            }
        }
    }

    public void Clear()
    {
        var existing = transform.Find(ContainerName);
        if (existing == null) return;
        if (Application.isPlaying) Destroy(existing.gameObject);
        else DestroyImmediate(existing.gameObject);
    }
}
