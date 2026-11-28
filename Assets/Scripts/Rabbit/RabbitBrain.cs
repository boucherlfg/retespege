using CrashKonijn.Goap.Runtime;
using UnityEngine;

/// <summary>
/// Holds a rabbit's hunger and what it can currently see (food, plants to attack, a place to wander to).
/// GOAP sensors read this component; the brain also picks which goal the rabbit pursues:
/// hungry and something to eat or attack nearby = <see cref="EatGoal"/>, otherwise <see cref="WanderGoal"/>.
/// </summary>
[RequireComponent(typeof(GoapActionProvider))]
public class RabbitBrain : MonoBehaviour, ISpawnedBy
{
    [Header("Hunger")]
    [SerializeField, Min(1f)] private float maxHunger = 100f;
    [Tooltip("Above this the rabbit looks for food.")]
    [SerializeField, Min(0f)] private float hungryAt = 50f;
    [SerializeField, Min(0f)] private float hungerPerSecond = 0.5f;

    [Header("Senses")]
    [Tooltip("How far it can see food and plants.")]
    [SerializeField, Min(0f)] private float searchRadius = 8f;

    [Header("Fleeing")]
    [Tooltip("Runs to its burrow and disappears when any non-rabbit creature comes this close.")]
    [SerializeField, Min(0f)] private float fleeRadius = 5f;
    [Tooltip("Movement speed while fleeing.")]
    [SerializeField, Min(0f)] private float fleeSpeed = 3.5f;

    [Header("Wandering")]
    [SerializeField, Min(0f)] private float minWanderDistance = 0.5f;
    [SerializeField, Min(0f)] private float maxWanderDistance = 3f;
    [Tooltip("Gives up on a wander point it can't reach after this many seconds.")]
    [SerializeField, Min(1f)] private float wanderTimeout = 12f;

    private const float SenseInterval = 0.4f;

    private GoapActionProvider provider;
    private TerrainGenerator terrain;
    private float hunger;
    private float senseTimer;
    private float wanderAge;
    private bool hasWanderPoint;
    private Vector2 wanderPoint;
    private DroppedItem food;
    private Harvestable plant;
    private System.Type requestedGoal;
    private Transform home;
    private bool fleeing;

    public bool IsHungry => hunger >= hungryAt;
    public Vector2 WanderPoint => hasWanderPoint ? wanderPoint : PickWanderPoint();

    /// <summary>Nearest edible item lying around, or null.</summary>
    public DroppedItem Food
    {
        get
        {
            if (food == null) food = DroppedItem.FindNearest(transform.position, searchRadius, IsFood);
            return food;
        }
    }

    /// <summary>Nearest plant that would drop something edible when broken, or null.</summary>
    public Harvestable Plant
    {
        get
        {
            if (plant == null || plant.IsBroken) plant = Harvestable.FindNearest(transform.position, searchRadius, DropsFood);
            return plant;
        }
    }

    private static bool IsFood(ItemData item) => item.Edible;

    private static bool DropsFood(Harvestable harvestable) =>
        harvestable.Forageable && harvestable.Loot != null && harvestable.Loot.Table != null && harvestable.Loot.Table.CanDrop(IsFood);

    private void Awake()
    {
        provider = GetComponent<GoapActionProvider>();
        hunger = Random.Range(0f, hungryAt);
        senseTimer = Random.Range(0f, SenseInterval); // spread the work of many rabbits over time
    }

    public float Hunger => hunger;

    /// <summary>The burrow this rabbit came from, or null if it has none (or it was destroyed).</summary>
    public Transform Home => home;
    public bool IsFleeing => fleeing;

    public void OnSpawnedBy(Transform spawner) => home = spawner;

    /// <summary>Called when the rabbit reaches its burrow: it disappears.</summary>
    public void Despawn() => Destroy(gameObject);

    /// <summary>Debug text: current goal, plan and requested goal.</summary>
    public string Describe()
    {
        var plan = provider.CurrentPlan;
        var action = provider.Receiver?.ActionState?.Action;
        return $"requested={requestedGoal?.Name ?? "none"} goal={plan?.Goal?.GetType().Name ?? "none"} action={action?.GetType().Name ?? "none"} agentType={(provider.AgentType != null ? "set" : "NULL")}";
    }

    public void SetHunger(float value) => hunger = Mathf.Clamp(value, 0f, maxHunger);

    public void Eat(float nutrition) => hunger = Mathf.Max(0f, hunger - nutrition);

    public void ClearWander() => hasWanderPoint = false;

    /// <summary>Forget what was seen so the next query looks again (call after the world changed, e.g. a plant broke).</summary>
    public void Refresh()
    {
        food = null;
        plant = null;
    }

    private void Update()
    {
        hunger = Mathf.Min(maxHunger, hunger + hungerPerSecond * Time.deltaTime);
        if (hasWanderPoint)
        {
            wanderAge += Time.deltaTime;
            if (wanderAge > wanderTimeout) hasWanderPoint = false;
        }

        senseTimer -= Time.deltaTime;
        if (senseTimer > 0f) return;
        senseTimer = SenseInterval;

        Refresh();
        ChooseGoal();
    }

    private void ChooseGoal()
    {
        if (fleeing)
        {
            if (home == null) Despawn(); // burrow is gone, nowhere to run to
            return;
        }

        if (home != null && Creature.AnyWithin(transform.position, fleeRadius, gameObject))
        {
            fleeing = true;
            var mover = GetComponent<Pathfinding.AIPath>();
            if (mover != null) mover.maxSpeed = fleeSpeed;
            Request<FleeGoal>();
            return;
        }

        var wantsToEat = IsHungry && (Food != null || Plant != null);
        if (wantsToEat) Request<EatGoal>();
        else Request<WanderGoal>();
    }

    private void Request<TGoal>() where TGoal : CrashKonijn.Goap.Core.IGoal
    {
        if (requestedGoal == typeof(TGoal)) return;
        requestedGoal = typeof(TGoal);
        provider.RequestGoal<TGoal>(true);
    }

    private Vector2 PickWanderPoint()
    {
        if (terrain == null) terrain = FindFirstObjectByType<TerrainGenerator>();

        var point = (Vector2)transform.position;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            point = (Vector2)transform.position + Random.insideUnitCircle.normalized * Random.Range(minWanderDistance, Mathf.Max(minWanderDistance, maxWanderDistance));
            var type = terrain != null ? terrain.TypeAtWorld(point) : null;
            if (type == null || !type.Collidable) break;
        }

        wanderPoint = point;
        hasWanderPoint = true;
        wanderAge = 0f;
        return point;
    }
}
