using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One possible drop: an item with a chance and a quantity range.</summary>
[Serializable]
public class DropEntry
{
    public ItemData item;
    [Range(0f, 1f)] [Tooltip("Chance (0-1) that this entry drops at all.")]
    public float chance = 1f;
    [Min(0)] public int minCount = 1;
    [Min(0)] public int maxCount = 1;

    /// <summary>Rolls how many of this item drop (0 if the chance fails).</summary>
    public int Roll()
    {
        if (chance < 1f && UnityEngine.Random.value > chance) return 0;
        var max = Mathf.Max(minCount, maxCount);
        return UnityEngine.Random.Range(minCount, max + 1);
    }
}

/// <summary>Reusable, shareable drop table. Create via Assets > Create > Loot > Loot Table.</summary>
[CreateAssetMenu(menuName = "Loot/Loot Table", fileName = "LootTable")]
public class LootTable : ScriptableObject
{
    [SerializeField] private List<DropEntry> entries = new();

    public IReadOnlyList<DropEntry> Entries => entries;

    /// <summary>True if any entry could drop an item matching <paramref name="filter"/>.</summary>
    public bool CanDrop(Predicate<ItemData> filter)
    {
        foreach (var entry in entries)
            if (entry.item != null && entry.chance > 0f && entry.maxCount > 0 && filter(entry.item)) return true;
        return false;
    }

    /// <summary>Rolls every entry independently and returns the resulting (entry, count) pairs.</summary>
    public List<(DropEntry entry, int count)> Roll()
    {
        var results = new List<(DropEntry, int)>();
        foreach (var entry in entries)
        {
            var count = entry.Roll();
            if (count > 0) results.Add((entry, count));
        }

        return results;
    }
}
