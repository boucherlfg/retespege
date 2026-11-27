using JetBrains.Annotations;
using System;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public abstract class FloatProvider : Provider<float>
{

}

[Serializable]
public class RandomFloatInRange : FloatProvider
{
    public float min;
    public float max;

    protected override float ResolveInternal()
    {
        return Random.Range(min, max);
    }
}

[Serializable]
public class ConstantFloat : FloatProvider, IConstantProvider
{
    public float constant;
    protected override float ResolveInternal()
    {
        return constant;
    }
}


[Serializable]
public class Adder : FloatProvider
{
    [SerializeReference] public FloatProvider a;
    [SerializeReference] public FloatProvider b;
    protected override float ResolveInternal()
    {
        return a.Resolve() + b.Resolve();
    }
}

[Serializable]
public class Divider : FloatProvider
{
    [SerializeReference] public FloatProvider a;
    [SerializeReference] public FloatProvider b;
    protected override float ResolveInternal()
    {
        return a.Resolve() / b.Resolve();
    }
}
