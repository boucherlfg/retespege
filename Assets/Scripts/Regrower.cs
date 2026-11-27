using UnityEngine;

/// <summary>
/// Put on a remnant (e.g. a stump). If nobody hits it for <see cref="regrowTime"/> seconds, it replaces
/// itself with <see cref="regrowPrefab"/> (e.g. a tree). Independent of whatever spawned it.
/// </summary>
public class Regrower : MonoBehaviour
{
    [Tooltip("Seconds the remnant must be left untouched before it regrows.")]
    [SerializeField] private float regrowTime = 30f;
    [Tooltip("Spawned in this object's place when it regrows.")]
    [SerializeField] private GameObject regrowPrefab;

    private Harvestable harvestable;
    private float untouchedTime;

    private void Awake() => harvestable = GetComponent<Harvestable>();

    private void OnEnable()
    {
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
        if (untouchedTime < regrowTime) return;

        if (regrowPrefab != null)
            Instantiate(regrowPrefab, transform.position, transform.rotation);
        Destroy(gameObject);
    }
}
