using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a living entity (player, monster...) that other things can notice, e.g. rabbits flee from it.
/// Registers itself so lookups don't need physics queries.
/// </summary>
public class Creature : MonoBehaviour
{
    private static readonly List<Creature> All = new();

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    /// <summary>True if any creature other than <paramref name="ignore"/> is within <paramref name="radius"/>.</summary>
    public static bool AnyWithin(Vector2 position, float radius, GameObject ignore = null)
    {
        var sqr = radius * radius;
        foreach (var creature in All)
            if (creature.gameObject != ignore && ((Vector2)creature.transform.position - position).sqrMagnitude <= sqr)
                return true;
        return false;
    }
}
