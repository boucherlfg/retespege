using CrashKonijn.Agent.Core;
using CrashKonijn.Goap.Core;
using CrashKonijn.Goap.Runtime;
using UnityEngine;

// ---- World / target keys ----
public class HasMoveOrder : WorldKeyBase { }
public class ClickTarget : TargetKeyBase { }

// ---- Sensors: translate game state into GOAP state ----
public class HasMoveOrderSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override SenseValue Sense(IActionReceiver agent, IComponentReference references)
    {
        var order = references.GetCachedComponent<PlayerMoveOrder>();
        return new SenseValue(order != null && order.HasOrder);
    }
}

public class ClickTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var order = references.GetCachedComponent<PlayerMoveOrder>();
        if (order == null || !order.HasOrder)
            return null;

        // Reuse the previous instance when possible to avoid allocations.
        if (existingTarget is PositionTarget position)
            return position.SetPosition(order.Position);

        return new PositionTarget(order.Position);
    }
}

// ---- Goal: "there is no pending move order" ----
public class MoveToClickGoal : GoalBase { }

// ---- Action: walk to the clicked point, then consume the order ----
public class MoveToClickAction : GoapActionBase<MoveToClickAction.Data>
{
    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        // MoveBeforePerforming: we only get here once the agent is in range of the target.
        agent.GetComponent<PlayerMoveOrder>()?.Clear();
        return ActionRunState.Completed;
    }

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
    }
}

// ---- Cut tree ----
public class HasChopOrder : WorldKeyBase { }
public class TreeTarget : TargetKeyBase { }

public class HasChopOrderSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override SenseValue Sense(IActionReceiver agent, IComponentReference references)
    {
        var order = references.GetCachedComponent<PlayerMoveOrder>();
        return new SenseValue(order != null && order.HasChopOrder);
    }
}

public class TreeTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var order = references.GetCachedComponent<PlayerMoveOrder>();
        if (order == null || !order.HasChopOrder)
            return null;

        if (existingTarget is PositionTarget position)
            return position.SetPosition(order.ChopTree.Position);

        return new PositionTarget(order.ChopTree.Position);
    }
}

/// <summary>Goal: "there is no pending chop order".</summary>
public class CutTreeGoal : GoalBase { }

public class CutTreeAction : GoapActionBase<CutTreeAction.Data>
{
    private const float SwingInterval = 0.2f; // pause between swings (on top of the swing itself)

    public override void Start(IMonoAgent agent, Data data)
    {
        data.Cooldown = 0f;
    }

    // Called every frame once in range of the tree.
    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        var order = agent.GetComponent<PlayerMoveOrder>();
        var tree = order != null ? order.ChopTree : null;
        if (tree == null || tree.IsBroken)
            return ActionRunState.Completed;

        var attack = agent.GetComponent<AttackAnimation>();
        if (attack == null)
        {
            // No animation available: hit instantly on a timer.
            data.Cooldown -= Time.deltaTime;
            if (data.Cooldown <= 0f)
            {
                data.Cooldown = SwingInterval + 0.3f;
                tree.Hit(agent.transform.position);
            }
            return ActionRunState.Continue;
        }

        if (attack.IsPlaying)
            return ActionRunState.Continue;

        data.Cooldown -= Time.deltaTime;
        if (data.Cooldown > 0f)
            return ActionRunState.Continue;

        data.Cooldown = SwingInterval;
        var attackerPosition = (Vector2)agent.transform.position;
        void OnImpact()
        {
            attack.OnImpact -= OnImpact;
            if (tree != null) tree.Hit(attackerPosition);
        }
        attack.OnImpact += OnImpact;
        attack.PlayAt(tree.Position);
        return ActionRunState.Continue;
    }

    public override void Complete(IMonoAgent agent, Data data)
    {
        agent.GetComponent<PlayerMoveOrder>()?.ClearChop();
    }

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
        public float Cooldown { get; set; }
    }
}

// ---- Pick up item ----
public class HasPickupOrder : WorldKeyBase { }
public class ItemTarget : TargetKeyBase { }

public class HasPickupOrderSensor : LocalWorldSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override SenseValue Sense(IActionReceiver agent, IComponentReference references)
    {
        var order = references.GetCachedComponent<PlayerMoveOrder>();
        return new SenseValue(order != null && order.HasPickupOrder);
    }
}

public class ItemTargetSensor : LocalTargetSensorBase
{
    public override void Created() { }
    public override void Update() { }

    public override ITarget Sense(IActionReceiver agent, IComponentReference references, ITarget existingTarget)
    {
        var order = references.GetCachedComponent<PlayerMoveOrder>();
        if (order == null || !order.HasPickupOrder)
            return null;

        if (existingTarget is PositionTarget position)
            return position.SetPosition(order.PickupItem.Position);

        return new PositionTarget(order.PickupItem.Position);
    }
}

/// <summary>Goal: "there is no pending pickup order".</summary>
public class PickUpItemGoal : GoalBase { }

public class PickUpItemAction : GoapActionBase<PickUpItemAction.Data>
{
    public override IActionRunState Perform(IMonoAgent agent, Data data, IActionContext context)
    {
        // MoveBeforePerforming: only reached once in range of the item.
        var order = agent.GetComponent<PlayerMoveOrder>();
        var item = order != null ? order.PickupItem : null;
        if (item != null)
        {
            agent.GetComponent<Inventory>()?.Add(item.Item);
            item.Consume();
        }

        order?.ClearPickup();
        return ActionRunState.Completed;
    }

    public class Data : IActionData
    {
        public ITarget Target { get; set; }
    }
}

// ---- Capability: wires keys, sensors, goal and action together ----
public class PlayerCapabilityFactory : CapabilityFactoryBase
{
    public override ICapabilityConfig Create()
    {
        var builder = new CapabilityBuilder("PlayerCapability");

        builder.AddGoal<MoveToClickGoal>()
            .AddCondition<HasMoveOrder>(Comparison.SmallerThan, 1);

        builder.AddAction<MoveToClickAction>()
            .AddCondition<HasMoveOrder>(Comparison.GreaterThanOrEqual, 1)
            .AddEffect<HasMoveOrder>(EffectType.Decrease)
            .SetTarget<ClickTarget>()
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.3f);

        builder.AddWorldSensor<HasMoveOrderSensor>()
            .SetKey<HasMoveOrder>();

        builder.AddTargetSensor<ClickTargetSensor>()
            .SetTarget<ClickTarget>();

        builder.AddGoal<PickUpItemGoal>()
            .AddCondition<HasPickupOrder>(Comparison.SmallerThan, 1);

        builder.AddAction<PickUpItemAction>()
            .AddCondition<HasPickupOrder>(Comparison.GreaterThanOrEqual, 1)
            .AddEffect<HasPickupOrder>(EffectType.Decrease)
            .SetTarget<ItemTarget>()
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.4f);

        builder.AddWorldSensor<HasPickupOrderSensor>()
            .SetKey<HasPickupOrder>();

        builder.AddTargetSensor<ItemTargetSensor>()
            .SetTarget<ItemTarget>();

        builder.AddGoal<CutTreeGoal>()
            .AddCondition<HasChopOrder>(Comparison.SmallerThan, 1);

        builder.AddAction<CutTreeAction>()
            .AddCondition<HasChopOrder>(Comparison.GreaterThanOrEqual, 1)
            .AddEffect<HasChopOrder>(EffectType.Decrease)
            .SetTarget<TreeTarget>()
            .SetMoveMode(ActionMoveMode.MoveBeforePerforming)
            .SetStoppingDistance(0.9f);

        builder.AddWorldSensor<HasChopOrderSensor>()
            .SetKey<HasChopOrder>();

        builder.AddTargetSensor<TreeTargetSensor>()
            .SetTarget<TreeTarget>();

        return builder.Build();
    }
}
