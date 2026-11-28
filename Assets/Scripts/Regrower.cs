using UnityEngine;

/// <summary>
/// Put on a remnant (e.g. a stump). If nobody hits it for <see cref="regrowTime"/> seconds, it replaces
/// itself with <see cref="regrowPrefab"/> (e.g. a tree). Independent of whatever spawned it.
/// </summary>
public class Regrower : MonoBehaviour
{
    [Tooltip("Seconds the remnant must be left untouched before it regrows.")]
    [SerializeField] private float regrowTime = 30f;
    [Tooltip("Random ± seconds added to the regrow time, picked each time it is enabled.")]
    [SerializeField, Min(0f)] private float variance = 5f;
    [Tooltip("Spawned in this object's place when it regrows.")]
    [SerializeField] private GameObject regrowPrefab;

    private Harvestable harvestable;
    private float untouchedTime;
    private float requiredTime;

    private void Awake() => harvestable = GetComponent<Harvestable>();

    private void OnEnable()
    {
        requiredTime = Mathf.Max(0f, regrowTime + Random.Range(-variance, variance));
        if (harvestable != null) harvestable.OnHit += ResetTimer;
    }

    private void OnDisable()
    {
        if (harvestable != null) harvestable.OnHit -= ResetTimer;
    }

    private void ResetTimer() => untouchedTime = 0f;

    private void Update()
    {
        untouchedTime += Time.deltaTime;
        if (untouchedTime < requiredTime) return;

        if (regrowPrefab != null)
            Instantiate(regrowPrefab, transform.position, transform.rotation);
        Destroy(gameObject);
    }
}
