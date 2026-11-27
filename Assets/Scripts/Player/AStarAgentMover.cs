using CrashKonijn.Agent.Core;
using CrashKonijn.Agent.Runtime;
using Pathfinding;
using UnityEngine;

/// <summary>
/// Reusable: moves a GOAP agent toward its current action target using A* (AIPath).
/// GOAP does not move agents itself; it raises events, and this component reacts to them.
/// </summary>
[RequireComponent(typeof(AgentBehaviour), typeof(Seeker), typeof(AIPath))]
public class AStarAgentMover : MonoBehaviour
{
    private AgentBehaviour agent;
    private AIPath ai;
    private Vector3 lastDestination = new(float.NaN, float.NaN, float.NaN);

    private void Awake()
    {
        agent = GetComponent<AgentBehaviour>();
        ai = GetComponent<AIPath>();
    }

    private void OnEnable()
    {
        agent.Events.OnMove += OnMove;
        agent.Events.OnTargetInRange += OnTargetInRange;
        agent.Events.OnTargetLost += OnTargetLost;
    }

    private void OnDisable()
    {
        agent.Events.OnMove -= OnMove;
        agent.Events.OnTargetInRange -= OnTargetInRange;
        agent.Events.OnTargetLost -= OnTargetLost;
    }

    // Raised every update while the agent still needs to move toward the target.
    private void OnMove(ITarget target)
    {
        var destination = target.Position;
        ai.isStopped = false;

        // Only re-path when the target actually changed.
        if (float.IsNaN(lastDestination.x) || (destination - lastDestination).sqrMagnitude > 0.0001f)
        {
            lastDestination = destination;
            ai.destination = destination;
            ai.SearchPath();
        }
    }

    private void OnTargetInRange(ITarget target) => Stop();
    private void OnTargetLost() => Stop();

    private void Stop()
    {
        ai.isStopped = true;
        lastDestination = new Vector3(float.NaN, float.NaN, float.NaN);
    }
}
