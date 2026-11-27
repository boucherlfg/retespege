using System;
using System.Collections.Generic;

public class ServiceManager : Singleton<ServiceManager>
{
    private List<object> _services = new();

    public T Get<T>(Func<T> generator = null) where T : new()
    {
        var service = _services.Find(x => x is T);
        if (service == null)
        {
            generator ??= () => new();
            service = generator();
            _services.Add(service);
        }
        return (T)service;
    }
}