using System;
using UnityEngine;

[Serializable]
public abstract class TransformProvider : Provider<Transform>
{
}

[Serializable]
public class ConstantTransform : TransformProvider, IConstantProvider
{
    public Transform constant;
    protected override Transform ResolveInternal()
    {
        return constant;
    }
}