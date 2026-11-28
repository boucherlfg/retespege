using UnityEngine;

/// <summary>
/// Reusable: every <see cref="interval"/> ± <see cref="variance"/> seconds, rolls a loot table and lets the items
/// fall somewhere around this object (e.g. a tree shedding leaves, branches, berries and acorns).
/// Items never land on collidable terrain (water).
/// </summary>
public class PeriodicDropper : MonoBehaviour
{
    [SerializeField] private LootTable table;
    [SerializeField] private DroppedItem itemPrefab;
    [SerializeField, Min(0f)] private float interval = 30f;
    [SerializeField, Min(0f)] private float variance = 5f;
    [Tooltip("Items land at a random distance between these two values.")]
    [SerializeField, Min(0f)] private float minRadius = 0.5f;
    [SerializeField, Min(0f)] private float maxRadius = 3f;
    [Tooltip("Offset of the drop origin from this object's position.")]
    [SerializeField] private Vector2 originOffset = new(0f, 0.15f);

    private float remaining;
    private TerrainGenerator terrain;

    // Reset on enable so a regrown tree starts a fresh cycle.
    private void OnEnable() => remaining = NextDelay();

    private float NextDelay() => Mathf.Max(0.1f, interval + Random.Range(-variance, variance));

    private void Update()
    {
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;

        remaining = NextDelay();
        Drop();
    }

    private void Drop()
    {
        if (table == null || itemPrefab == null) return;

        var origin = (Vector2)transform.position + originOffset;
        foreach (var (entry, count) in table.Roll())
            for (var i = 0; i < count; i++)
            {
                var item = Instantiate(itemPrefab, origin, Quaternion.identity, transform.parent);
                item.Setup(entry.item);
                item.Launch(origin, PickLanding());
            }
    }

    private Vector2 PickLanding()
    {
        if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();

        var landing = (Vector2)transform.position;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var direction = Random.insideUnitCircle.normalized;
            landing = (Vector2)transform.position + direction * Random.Range(minRadius, Mathf.Max(minRadius, maxRadius));
            var type = terrain != null ? terrain.TypeAtWorld(landing) : null;
            if (type == null || !type.Collidable) break;
        }

        return landing;
    }
}
