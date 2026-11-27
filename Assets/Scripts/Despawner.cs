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

    private float remaining;

    public GameObject ReplacementPrefab
    {
        get => replacementPrefab;
        set => replacementPrefab = value;
    }

    private void OnEnable() => remaining = Mathf.Max(0f, lifetime + Random.Range(-variance, variance));

    private void Update()
    {
        remaining -= Time.deltaTime;
        if (remaining > 0f) return;

        if (replacementPrefab != null)
            Instantiate(replacementPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
