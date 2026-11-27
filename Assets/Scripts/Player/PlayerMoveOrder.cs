using CrashKonijn.Goap.Runtime;
using UnityEngine;

/// <summary>
/// Holds the player's pending order and turns clicks into GOAP goals. Left-click priority:
/// an item (<see cref="PickUpItemGoal"/>), then a tree (<see cref="CutTreeGoal"/>), then the ground
/// (<see cref="MoveToClickGoal"/>). GOAP sensors read this component; the actions clear the order when done.
/// Only one order is active at a time.
/// </summary>
public class PlayerMoveOrder : MonoBehaviour
{
    private GoapActionProvider provider;
    private PlayerControls controls;

    public bool HasOrder { get; private set; }
    public Vector2 Position { get; private set; }

    public bool HasChopOrder => ChopTree != null;
    public Harvestable ChopTree { get; private set; }

    public bool HasPickupOrder => PickupItem != null;
    public DroppedItem PickupItem { get; private set; }

    private void Awake()
    {
        provider = GetComponent<GoapActionProvider>();
    }

    private void OnEnable()
    {
        controls = ServiceManager.Instance.Get<PlayerControls>();
        controls.OnLeftDown += OnClick;
    }

    private void OnDisable()
    {
        if (controls != null) controls.OnLeftDown -= OnClick;
    }

    private void OnClick()
    {
        var position = controls.WorldPosition;

        var item = DroppedItem.FindAt(position);
        if (item != null)
        {
            IssuePickup(item);
            return;
        }

        var tree = Harvestable.FindAt(position);
        if (tree != null)
            IssueChop(tree);
        else
            Issue(position);
    }

    public void Issue(Vector2 worldPosition)
    {
        ClearAll();
        Position = worldPosition;
        HasOrder = true;
        Replan<MoveToClickGoal>();
    }

    public void IssueChop(Harvestable tree)
    {
        ClearAll();
        ChopTree = tree;
        Replan<CutTreeGoal>();
    }

    public void IssuePickup(DroppedItem item)
    {
        ClearAll();
        PickupItem = item;
        Replan<PickUpItemGoal>();
    }

    private void Replan<TGoal>() where TGoal : CrashKonijn.Goap.Core.IGoal
    {
        // RequestGoal is a no-op when the same goal is already requested, so always force a re-plan
        // to pick up the new order (works after arriving and while already moving).
        provider.RequestGoal<TGoal>(false);
        provider.ResolveAction();
    }

    private void ClearAll()
    {
        HasOrder = false;
        ChopTree = null;
        PickupItem = null;
    }

    public void Clear() => HasOrder = false;
    public void ClearChop() => ChopTree = null;
    public void ClearPickup() => PickupItem = null;
}
