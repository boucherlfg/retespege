using System;

public struct GenericEvent
{
    private event Action _event;

    public void Subscribe(Action action) => _event += action;
    public void Unsubscribe(Action action) => _event -= action;
    public readonly void Invoke() => _event?.Invoke();
}

public struct GenericEvent<T>
{
    private event Action<T> _event;
    public void Subscribe(Action<T> action) => _event += action;
    public void Unsubscribe(Action<T> action) => _event -= action;
    public readonly void Invoke(T value) => _event?.Invoke(value);
}