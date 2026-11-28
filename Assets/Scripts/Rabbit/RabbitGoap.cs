using CrashKonijn.Agent.Core;
using CrashKonijn.Goap.Core;
using CrashKonijn.Goap.Runtime;
using UnityEngine;

// ---- World / target keys ----
public class RabbitHungry : WorldKeyBase { }
public class FoodAvailable : WorldKeyBase { }
public class PlantAvailable : WorldKeyBase { }
public class Wandered : WorldKeyBase { }
public class Escaped : WorldKeyBase { }

public class FoodTarget : TargetKeyBase { }
public class PlantTarget : TargetKeyBase { }
public class WanderTarget : TargetKeyBase { }
public class HomeTarget : TargetKeyBase { }

// ---- World sensors ----
public class RabbitHungrySensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override SenseValue Sense(IActionReceiver agent, IComponentReference references)
    {
        var brain = references.GetCachedComponent<RabbitBrain>();
        return new SenseValue(brain != null && brain.IsHungry);
    }
}

public class FoodAvailableSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override SenseValue Sense(IActionReceiver agent, IComponentReference references)
    {
        var brain = references.GetCachedComponent<RabbitBrain>();
        return new SenseValue(brain != null && brain.Food != null);
    }
}

public class PlantAvailableSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override SenseValue Sense(IActionReceiver agent, IComponentReference references)
    {
        var brain = references.GetCachedComponent<RabbitBrain>();
        return new SenseValue(brain != null && brain.Plant != null);
    }
}

/// <summary>Always false: escaping is only ever achieved by the flee action.</summary>
public class EscapedSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }
    public override SenseValue Sense(IActionReceiver agent, IComponentReference references) => new SenseValue(false);
}

/// <summary>Always false: wandering is never "done", so the wander goal can always be pursued.</summary>
public class WanderedSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }
    public override SenseValue Sense(IActionReceiver agent, IComponentReference references) => new SenseValue(false);
}

// ---- Target sensors ----
public class FoodTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var food = references.GetCachedComponent<RabbitBrain>()?.Food;
        return food == null ? null : RabbitTargets.At(existingTarget, food.Position);
    }
}

public class PlantTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var plant = references.GetCachedComponent<RabbitBrain>()?.Plant;
        return plant == null ? null : RabbitTargets.At(existingTarget, plant.Position);
    }
}

public class WanderTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var brain = references.GetCachedComponent<RabbitBrain>();
        return brain == null ? null : RabbitTargets.At(existingTarget, brain.WanderPoint);
    }
}

public class HomeTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var home = references.GetCachedComponent<RabbitBrain>()?.Home;
        return home == null ? null : RabbitTargets.At(existingTarget, home.position);
    }
}

static class RabbitTargets
{
    // Reuse the previous instance when possible to avoid allocations.
    public static ITarget At(ITarget existing, Vector2 position) =>
        existing is PositionTarget target ? target.SetPosition(position) : new PositionTarget(position);
}

// ---- Goals ----
/// <summary>"Not hungry".</summary>
public class EatGoal : GoalBase { }

/// <summary>Idle behaviour: walk somewhere nearby, rest, repeat.</summary>
public class WanderGoal : GoalBase { }

/// <summary>Run to the burrow and disappear.</summary>
public class FleeGoal : GoalBase { }

// ---- Actions ----
/// <summary>Walk to an edible item and eat it.</summary>
public class EatItemAction : GoapActionBase<EatItemAction.Data>
{
    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        // MoveBeforePerforming: only reached once next to the food.
        var item = DroppedItem.FindNearest(agent.transform.position, 0.8f, i => i.Edible);
        if (item != null)
        {
            agent.GetComponent<RabbitBrain>()?.Eat(item.Item.Nutrition);
            item.Consume();
        }

        agent.GetComponent<RabbitBrain>()?.Refresh();
        return ActionRunState.Completed;
    }

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
    }
}

/// <summary>
/// No food lying around: walk to a plant (berry bush, grass, grain...) and keep attacking it until it breaks
/// and drops its loot. It doesn't reduce hunger itself - it only makes food available, so the plan becomes
/// attack, then <see cref="EatItemAction"/>.
/// </summary>
public class AttackPlantAction : GoapActionBase<AttackPlantAction.Data>
{
    private const float HitInterval = 0.8f;

    public override void Start(IMonoAgent agent, Data data) => data.Cooldown = 0f;

    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        var plant = agent.GetComponent<RabbitBrain>()?.Plant;
        if (plant == null || plant.IsBroken)
            return ActionRunState.Completed;

        data.Cooldown -= Time.deltaTime;
        if (data.Cooldown > 0f)
            return ActionRunState.Continue;

        data.Cooldown = HitInterval;
        agent.GetComponent<AttackAnimation>()?.Play((Vector2)plant.transform.position - (Vector2)agent.transform.position);
        return plant.Hit(agent.transform.position) ? ActionRunState.Completed : ActionRunState.Continue;
    }

    public override void Complete(IMonoAgent agent, Data data) => agent.GetComponent<RabbitBrain>()?.Refresh();

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
        public float Cooldown { get; set; }
    }
}

/// <summary>Run to the burrow, then disappear into it.</summary>
public class FleeAction : GoapActionBase<FleeAction.Data>
{
    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        // MoveBeforePerforming: only reached once at the burrow.
        agent.GetComponent<RabbitBrain>()?.Despawn();
        return ActionRunState.Completed;
    }

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
    }
}

/// <summary>Walk to a nearby point, rest a moment there.</summary>
public class WanderAction : GoapActionBase<WanderAction.Data>
{
    public override void Start(IMonoAgent agent, Data data) => data.Rest = Random.Range(1f, 4f);

    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        data.Rest -= Time.deltaTime;
        if (data.Rest > 0f)
            return ActionRunState.Continue;

        agent.GetComponent<RabbitBrain>()?.ClearWander();
        return ActionRunState.Completed;
    }

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
        public float Rest { get; set; }
    }
}

// ---- Capability ----
public class RabbitCapabilityFactory : CapabilityFactoryBase
{
    public override ICapabilityConfig Create()
    {
        var builder = new CapabilityBuilder("RabbitCapability");

        builder.AddGoal<EatGoal>()
            .AddCondition<RabbitHungry>(Comparison.SmallerThan, 1);

        builder.AddGoal<WanderGoal>()
            .AddCondition<Wandered>(Comparison.GreaterThanOrEqual, 1);

        builder.AddGoal<FleeGoal>()
            .AddCondition<Escaped>(Comparison.GreaterThanOrEqual, 1);

        builder.AddAction<FleeAction>()
            .AddEffect<Escaped>(EffectType.Increase)
            .SetTarget<HomeTarget>()
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.4f);

        builder.AddAction<EatItemAction>()
            .AddCondition<FoodAvailable>(Comparison.GreaterThanOrEqual, 1)
            .AddEffect<RabbitHungry>(EffectType.Decrease)
            .SetTarget<FoodTarget>()
            .SetBaseCost(1)
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.3f);

        builder.AddAction<AttackPlantAction>()
            .AddCondition<PlantAvailable>(Comparison.GreaterThanOrEqual, 1)
            .AddEffect<FoodAvailable>(EffectType.Increase)
            .SetTarget<PlantTarget>()
            .SetBaseCost(5)
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.6f);

        builder.AddAction<WanderAction>()
            .AddEffect<Wandered>(EffectType.Increase)
            .SetTarget<WanderTarget>()
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.3f);

        builder.AddWorldSensor<RabbitHungrySensor>().SetKey<RabbitHungry>();
        builder.AddWorldSensor<FoodAvailableSensor>().SetKey<FoodAvailable>();
        builder.AddWorldSensor<PlantAvailableSensor>().SetKey<PlantAvailable>();
        builder.AddWorldSensor<WanderedSensor>().SetKey<Wandered>();
        builder.AddWorldSensor<EscapedSensor>().SetKey<Escaped>();

        builder.AddTargetSensor<FoodTargetSensor>().SetTarget<FoodTarget>();
        builder.AddTargetSensor<PlantTargetSensor>().SetTarget<PlantTarget>();
        builder.AddTargetSensor<WanderTargetSensor>().SetTarget<WanderTarget>();
        builder.AddTargetSensor<HomeTargetSensor>().SetTarget<HomeTarget>();

        return builder.Build();
    }
}
