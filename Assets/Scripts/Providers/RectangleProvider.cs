using System;
using UnityEngine;

[Serializable]
public abstract class RectangleProvider : Provider<Rect>
{
    
}

[Serializable]
public class ConstantRect : RectangleProvider, IConstantProvider
{
    public Rect constant;
    protected override Rect ResolveInternal()
    {
        return constant;
    }
}