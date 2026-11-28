using UnityEngine;

/// <summary>
/// Reusable: removes this object after a randomised lifetime (<see cref="lifetime"/> ± <see cref="variance"/> seconds).
/// Optionally leaves a <see cref="replacementPrefab"/> behind (e.g. an acorn turning into a sprout).
/// </summary>
public class Despawner : MonoBehaviour
{
    [SerializeField] private float lifetime = 30f;
    [SerializeField] private float variance = 5f;
    [Tooltip("Spawned in this object's place when it despawns. Empty = nothing.")]
    [SerializeField] private GameObject replacementPrefab;

    [Tooltip("The replacement only spawns (otherwise it just disappears) when no entity (harvestable or moving agent) is within this distance. 0 = never blocked.")]
    [SerializeField, Min(0f)] private float clearRadius = 0.5f;

    private float remaining;

    private bool IsBlocked()
    {
        if (clearRadius <= 0f) return false;
        var position = (Vector2)transform.position;
        if (Harvestable.AnyWithin(position, clearRadius, gameObject)) return true;

        foreach (var agent in FindObjectsByType<AStarAgentMover>(FindObjectsSortMode.None))
            if (agent.gameObject != gameObject && ((Vector2)agent.transform.position - position).sqrMagnitude <= clearRadius * clearRadius)
                return true;
        return false;
    }

    public GameObject ReplacementPrefab
    {
        get => replacementPrefab;
        set => replacementPrefab = value;
    }

    /// <summary>Optional: decides the replacement at expiry from the position (e.g. depending on the terrain).
    /// Takes precedence over <see cref="ReplacementPrefab"/>.</summary>
    public System.Func<Vector2, GameObject> ReplacementResolver { get; set; }

    private void OnEnable() => remaining = Mathf.Max(0f, lifetime + Random.Range(-variance, variance));

    private void Update()
    {
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;

        var replacement = ReplacementResolver != null ? ReplacementResolver(transform.position) : replacementPrefab;
        // Only transform when the spot is free; otherwise it just disappears.
        if (replacement != null && !IsBlocked())
            Instantiate(replacement, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
