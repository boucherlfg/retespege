using UnityEngine;

/// <summary>
/// Definition of an item type (log, acorn...). Shared by loot tables, dropped items and inventories.
/// Create via Assets > Create > Items > Item Data.
/// </summary>
[CreateAssetMenu(menuName = "Items/Item Data", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private Sprite sprite;
    [Tooltip("Animals can eat this item when hungry.")]
    [SerializeField] private bool edible;
    [Tooltip("How much hunger one of these removes when eaten.")]
    [SerializeField, Min(0f)] private float nutrition = 25f;
    [Tooltip("Optional: spawned in the item's place when it despawns on the ground (e.g. acorn -> sprout).")]
    [SerializeField] private GameObject despawnInto;
    [Tooltip("Optional: what it despawns into depends on the terrain it lies on (e.g. seed -> grass on green). " +
             "Overrides 'Despawn Into' on matching terrain; other terrain falls back to it.")]
    [SerializeField] private TerrainDespawn[] terrainDespawns;

    [System.Serializable]
    public struct TerrainDespawn
    {
        public TerrainTypeData terrain;
        public GameObject prefab;
    }

    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Sprite => sprite;
    public GameObject DespawnInto => despawnInto;
    public bool Edible => edible;
    public float Nutrition => nutrition;

    /// <summary>What this item turns into when it despawns at a world position (null = nothing).</summary>
    public GameObject ResolveDespawn(Vector2 worldPosition)
    {
        if (terrainDespawns != null && terrainDespawns.Length > 0)
        {
            var generator = Object.FindFirstObjectByType<TerrainGenerator>();
            var terrain = generator != null ? generator.TypeAtWorld(worldPosition) : null;
            if (terrain != null)
                foreach (var rule in terrainDespawns)
                    if (rule.terrain == terrain) return rule.prefab;
        }

        return despawnInto;
    }
}
