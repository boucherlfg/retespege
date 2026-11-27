using CrashKonijn.Agent.Runtime;
using CrashKonijn.Goap.Runtime;
using UnityEngine;

/// <summary>
/// Reusable: connects an AgentBehaviour to its GoapActionProvider and assigns the GOAP agent type
/// (by id) from the scene's GoapBehaviour. Put this on any GOAP-driven entity.
/// </summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(AgentBehaviour), typeof(GoapActionProvider))]
public class GoapAgentSetup : MonoBehaviour
{
    [SerializeField] private string agentTypeId = "Player";

    private void Awake()
    {
        var goap = FindAnyObjectByType<GoapBehaviour>();
        if (goap == null)
        {
            Debug.LogError("No GoapBehaviour in the scene.", this);
            return;
        }

        var provider = GetComponent<GoapActionProvider>();
        provider.AgentType = goap.GetAgentType(agentTypeId);
        GetComponent<AgentBehaviour>().ActionProvider = provider;
    }
}
