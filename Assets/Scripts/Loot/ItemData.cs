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
    [Tooltip("Optional: spawned in the item's place when it despawns on the ground (e.g. acorn -> sprout).")]
    [SerializeField] private GameObject despawnInto;

    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Sprite => sprite;
    public GameObject DespawnInto => despawnInto;
}
