using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Frigga.Examples
{
    public class FriggaEnemyPatrol : MonoBehaviour
    {
        private NavMeshAgent _agent;
        private bool _pickNewTarget = true;
    
        private void Awake()
        {
            // The NavMeshAgent component should be disabled by default as it will show warnings otherwise
            // due to the navmesh not existing when the prefab is instantiated
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _agent.updateUpAxis = false;
            _agent.updatePosition = true;
            _agent.enabled = false;
        }

        private void Update()
        {
            if (FriggaGameManager.IsNavMeshReady && !_agent.enabled)
            {
                _agent.enabled = true;
            }
        
            if (_agent.enabled && _agent.remainingDistance < 0.1 && _pickNewTarget)
            {
                StartCoroutine(PickNextPosition());
            }
        }

        private IEnumerator PickNextPosition()
        {
            _pickNewTarget = false;
            yield return new WaitForSeconds(1);
            var direction = Random.Range(2, 4) * Random.insideUnitSphere;
            _agent.SetDestination(transform.position + direction);
            _pickNewTarget = true;
        }
    }
}