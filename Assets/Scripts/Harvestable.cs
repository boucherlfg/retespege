using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable: anything the player can hit until it breaks (tree, stump, rock, bush...).
/// Each hit plays <see cref="HitAnimation"/> if present. When it breaks it drops its loot and either
/// disappears or - if a remnant prefab is set - leaves that behind (e.g. a tree leaves a stump).
/// A remnant with a <see cref="Regrower"/> can bring the original back later.
/// </summary>
public class Harvestable : MonoBehaviour
{
    private static readonly List<Harvestable> All = new();

    [Tooltip("Hits needed to break it.")]
    [SerializeField] private int hitsToBreak = 3;
    [Tooltip("Dropped when it breaks. Defaults to the first LootDropper on this object.")]
    [SerializeField] private LootDropper loot;
    [Tooltip("Spawned in its place when it breaks (e.g. a stump). Empty = it just disappears.")]
    [SerializeField] private GameObject remnantPrefab;
    [Tooltip("Hungry animals may attack this to make it drop food (e.g. berry bush, grass, grain).")]
    [SerializeField] private bool forageable;
    [Tooltip("Click area size, relative to the object's base. Zero = use the whole sprite.")]
    [SerializeField] private Vector2 clickSize = Vector2.zero;

    private SpriteRenderer sprite;
    private HitAnimation hitAnimation;
    private int hitsTaken;

    /// <summary>Raised after every hit (also the one that breaks it).</summary>
    public event Action OnHit;
    /// <summary>Raised once when it breaks.</summary>
    public event Action OnBroken;

    public Vector2 Position => transform.position;
    public bool IsBroken { get; private set; }

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        hitAnimation = GetComponent<HitAnimation>();
        if (loot == null) loot = GetComponent<LootDropper>();
    }

    // Reset on enable so an object that was hidden (a tree turned into a stump) comes back fresh.
    private void OnEnable()
    {
        hitsTaken = 0;
        IsBroken = false;
        All.Add(this);
    }

    private void OnDisable() => All.Remove(this);

    /// <summary>Registers one hit. Returns true when this hit broke it.</summary>
    public bool Hit(Vector2 attackerPosition)
    {
        if (IsBroken) return true;

        hitsTaken++;
        if (hitAnimation != null) hitAnimation.PlayFrom(attackerPosition);
        OnHit?.Invoke();

        if (hitsTaken < hitsToBreak) return false;

        Break();
        return true;
    }

    private void Break()
    {
        IsBroken = true;
        All.Remove(this);
        if (loot != null) loot.Drop();

        if (remnantPrefab != null)
        {
            Instantiate(remnantPrefab, transform.position, transform.rotation);
            OnBroken?.Invoke();
            Destroy(gameObject);
            return;
        }

        OnBroken?.Invoke();
        // Let the last hit reaction play out before it disappears.
        Destroy(gameObject, hitAnimation != null ? 0.3f : 0f);
    }

    private Bounds ClickBounds()
    {
        if (clickSize.sqrMagnitude < 0.0001f || sprite == null)
            return sprite != null ? sprite.bounds : new Bounds(transform.position, Vector3.one * 0.5f);

        var center = new Vector3(transform.position.x, transform.position.y + clickSize.y * 0.5f, 0f);
        return new Bounds(center, new Vector3(clickSize.x, clickSize.y, 100f));
    }

    /// <summary>True if an unbroken harvestable (other than <paramref name="ignore"/>) is within <paramref name="radius"/>.</summary>
    public static bool AnyWithin(Vector2 position, float radius, GameObject ignore = null)
    {
        var sqr = radius * radius;
        foreach (var item in All)
            if (item.gameObject != ignore && ((Vector2)item.transform.position - position).sqrMagnitude <= sqr)
                return true;
        return false;
    }

    public LootDropper Loot => loot;
    public bool Forageable => forageable;

    /// <summary>Closest unbroken harvestable within <paramref name="radius"/> that matches <paramref name="filter"/>, or null.</summary>
    public static Harvestable FindNearest(Vector2 position, float radius, Predicate<Harvestable> filter = null)
    {
        Harvestable best = null;
        var bestSqr = radius * radius;
        foreach (var item in All)
        {
            var sqr = ((Vector2)item.transform.position - position).sqrMagnitude;
            if (sqr > bestSqr || item.IsBroken || (filter != null && !filter(item))) continue;
            best = item;
            bestSqr = sqr;
        }

        return best;
    }

    /// <summary>Returns the harvestable under a world position (closest to its base if several overlap), or null.</summary>
    public static Harvestable FindAt(Vector2 worldPosition)
    {
        Harvestable best = null;
        var bestDistance = float.MaxValue;
        foreach (var item in All)
        {
            var bounds = item.ClickBounds();
            if (!bounds.Contains(new Vector3(worldPosition.x, worldPosition.y, bounds.center.z)))
                continue;

            var distance = Vector2.Distance(worldPosition, item.Position);
            if (distance < bestDistance)
            {
                best = item;
                bestDistance = distance;
            }
        }

        return best;
    }
}
