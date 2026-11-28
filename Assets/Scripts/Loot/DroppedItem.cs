using UnityEngine;

/// <summary>An item lying in the world. Pops out from a point with a small arc when spawned.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class DroppedItem : MonoBehaviour
{
    [SerializeField] private float popDuration = 0.35f;
    [SerializeField] private float popHeight = 0.4f;

    private SpriteRenderer sprite;
    private Vector2 from;
    private Vector2 to;
    private float time;
    private bool popping;

    private static readonly System.Collections.Generic.List<DroppedItem> All = new();

    public ItemData Item { get; private set; }
    public Vector2 Position => transform.position;

    private void Awake() => sprite = GetComponent<SpriteRenderer>();
    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    /// <summary>Returns the item under a world position (nearest if several overlap), or null.</summary>
    public static DroppedItem FindAt(Vector2 worldPosition)
    {
        DroppedItem best = null;
        var bestDistance = float.MaxValue;
        foreach (var item in All)
        {
            if (item.sprite == null || item.sprite.sprite == null) continue;
            var bounds = item.sprite.bounds;
            if (!bounds.Contains(new Vector3(worldPosition.x, worldPosition.y, bounds.center.z))) continue;

            var distance = Vector2.Distance(worldPosition, item.Position);
            if (distance < bestDistance)
            {
                best = item;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Closest item within <paramref name="radius"/> whose data matches <paramref name="filter"/>, or null.</summary>
    public static DroppedItem FindNearest(Vector2 position, float radius, System.Predicate<ItemData> filter = null)
    {
        DroppedItem best = null;
        var bestSqr = radius * radius;
        foreach (var item in All)
        {
            var sqr = (item.Position - position).sqrMagnitude;
            if (sqr > bestSqr || item.Item == null || (filter != null && !filter(item.Item))) continue;
            best = item;
            bestSqr = sqr;
        }

        return best;
    }

    /// <summary>Removes the item from the world (call after adding it to an inventory).</summary>
    public void Consume()
    {
        All.Remove(this);
        Destroy(gameObject);
    }

    public void Setup(ItemData itemData)
    {
        Item = itemData;
        if (!sprite) sprite = GetComponent<SpriteRenderer>();
        if (itemData == null) return;

        sprite.sprite = itemData.Sprite;
        gameObject.name = $"Item_{itemData.name}";

        var despawner = GetComponent<Despawner>();
        if (despawner != null)
        {
            despawner.ReplacementPrefab = itemData.DespawnInto;
            despawner.ReplacementResolver = itemData.ResolveDespawn;
        }
    }

    /// <summary>Starts the pop animation from <paramref name="origin"/> to <paramref name="landing"/>.</summary>
    public void Launch(Vector2 origin, Vector2 landing)
    {
        from = origin;
        to = landing;
        time = 0f;
        popping = true;
        transform.position = origin;
    }

    private void Update()
    {
        if (!popping) return;

        time += Time.deltaTime;
        var t = Mathf.Clamp01(time / Mathf.Max(popDuration, 0.0001f));
        var position = Vector2.Lerp(from, to, t);
        position.y += Mathf.Sin(t * Mathf.PI) * popHeight;
        transform.position = position;

        if (t >= 1f)
        {
            transform.position = to;
            popping = false;
        }
    }
}
