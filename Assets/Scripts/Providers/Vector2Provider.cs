
using System;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public abstract class Vector2Provider : Provider<Vector2> { }

[Serializable]
public class RandomAroundPoint : Vector2Provider
{
    [SerializeReference] public Vector2Provider center;
    public float radius;
    protected override Vector2 ResolveInternal()
    {
        var center = this.center.Resolve();
        return center + Random.insideUnitCircle * radius;
    }
}

[Serializable]
public class MousePosition : Vector2Provider
{
    protected override Vector2 ResolveInternal()
    {
        var controls = ServiceManager.Instance.Get<PlayerControls>();
        return controls.WorldPosition;
    }
}

[Serializable]
public class RandomInBox : Vector2Provider
{
    [SerializeReference] public RectangleProvider rect;

    protected override Vector2 ResolveInternal()
    {
        var rect = this.rect.Resolve();
        return new Vector2(Random.Range(rect.xMin, rect.xMax), Random.Range(rect.yMin, rect.yMax));
    }
}

[Serializable]
public class TransformPosition : Vector2Provider
{
    [SerializeReference] public TransformProvider transform;

    protected override Vector2 ResolveInternal()
    {

        return transform.Resolve().position;
    }
}

[Serializable]
public class ConstantVector2 : Vector2Provider, IConstantProvider
{
    public Vector2 constant;
    protected override Vector2 ResolveInternal()
    {
        return constant;
    }
}
