using System;
using UnityEngine;

public interface IProvider
{
    void InvalidateCache();
}

public interface IConstantProvider : IProvider
{
}

[Serializable]
public abstract class Provider<T> : IProvider
{
    public bool isCached;
    protected object cachedValue;

    public void InvalidateCache() => cachedValue = null;
    public T Resolve()
    {
        if (!isCached)
            return ResolveInternal();

        if (cachedValue == null)
            cachedValue = ResolveInternal();

        return (T)cachedValue;
    }
    protected abstract T ResolveInternal();
}
