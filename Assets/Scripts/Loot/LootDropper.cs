using UnityEngine;

/// <summary>
/// Reusable: put on any entity (tree, rock, monster...) and call <see cref="Drop"/> when it dies/breaks.
/// What drops is defined by the assigned <see cref="LootTable"/>, so entities can share or customise tables.
/// </summary>
public class LootDropper : MonoBehaviour
{
    [SerializeField] private LootTable table;
    [SerializeField] private DroppedItem itemPrefab;
    [Tooltip("How far from the entity items can land.")]
    [SerializeField] private float scatterRadius = 0.9f;
    [Tooltip("Offset of the drop origin from the entity's position.")]
    [SerializeField] private Vector2 originOffset = new(0f, 0.15f);

    public LootTable Table => table;

    /// <summary>Rolls the loot table and spawns the resulting items around this entity.</summary>
    public void Drop() => DropAt((Vector2)transform.position + originOffset);

    public void DropAt(Vector2 origin)
    {
        if (table == null || itemPrefab == null) return;

        foreach (var (entry, count) in table.Roll())
        {
            for (var i = 0; i < count; i++)
            {
                var item = Instantiate(itemPrefab, origin, Quaternion.identity, transform.parent);
                item.Setup(entry.item);
                item.Launch(origin, origin + Random.insideUnitCircle * scatterRadius);
            }
        }
    }
}
