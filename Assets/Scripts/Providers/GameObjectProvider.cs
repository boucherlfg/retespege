using System;
using UnityEngine;

[Serializable]
public abstract class GameObjectProvider : Provider<GameObject>
{
}

[Serializable]
public class ConstantGameObject : GameObjectProvider, IConstantProvider
{
    public GameObject constant;
    protected override GameObject ResolveInternal()
    {
        return constant;
    }
}
