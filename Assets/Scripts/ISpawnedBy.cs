using UnityEngine;

/// <summary>Implemented by components that want to know which spawner (e.g. burrow) created them.</summary>
public interface ISpawnedBy
{
    void OnSpawnedBy(Transform spawner);
}
