using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Reusable simple item container (<see cref="ItemData"/> -> count). Put on anything that can carry items.</summary>
public class Inventory : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public ItemData item;
        public int count;
    }

    // Serialized as a list so the contents are visible in the Inspector while playing.
    [SerializeField] private List<Slot> slots = new();

    /// <summary>Raised after the contents change: (item, newCount).</summary>
    public event Action<ItemData, int> OnChanged;

    public IReadOnlyList<Slot> Slots => slots;

    public int Count(ItemData item)
    {
        foreach (var slot in slots)
            if (slot.item == item) return slot.count;
        return 0;
    }

    public void Add(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return;

        Slot target = null;
        foreach (var slot in slots)
        {
            if (slot.item != item) continue;
            target = slot;
            break;
        }

        if (target == null)
        {
            target = new Slot { item = item };
            slots.Add(target);
        }

        target.count += amount;
        OnChanged?.Invoke(item, target.count);
    }

    /// <summary>Removes up to <paramref name="amount"/>; returns false (and removes nothing) if there isn't enough.</summary>
    public bool Remove(ItemData item, int amount = 1)
    {
        if (Count(item) < amount) return false;

        for (var i = 0; i < slots.Count; i++)
        {
            if (slots[i].item != item) continue;

            slots[i].count -= amount;
            var left = slots[i].count;
            if (left <= 0) slots.RemoveAt(i);
            OnChanged?.Invoke(item, Mathf.Max(left, 0));
            return true;
        }

        return false;
    }
}
