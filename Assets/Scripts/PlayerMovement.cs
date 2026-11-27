using Pathfinding;
using UnityEngine;

/// <summary>
/// Click-to-move player using the A* Pathfinding Project.
/// Right-click sets the destination; AIPath (with a Seeker) does the pathing and movement.
/// </summary>
[RequireComponent(typeof(Seeker), typeof(AIPath))]
public class PlayerMovement : MonoBehaviour
{

    private AIPath ai;
    private PlayerControls controls;

    private void Awake()
    {
        ai = GetComponent<AIPath>();

    }

    private void OnEnable()
    {
        controls = ServiceManager.Instance.Get<PlayerControls>();
        controls.OnLeftDown += MoveToMouse;
    }

    private void OnDisable()
    {
        if (controls != null) controls.OnLeftDown -= MoveToMouse;
    }

    private void MoveToMouse()
    {
        ai.destination = controls.WorldPosition;
        ai.SearchPath();
    }

    public void MoveTo(Vector2 worldPosition)
    {
        ai.destination = worldPosition;
        ai.SearchPath();
    }

    public bool HasArrived => ai.reachedEndOfPath;
}
