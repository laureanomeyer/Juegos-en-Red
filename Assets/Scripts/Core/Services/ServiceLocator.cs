using System;
using System.Collections.Generic;
using UnityEngine;

public static class ServiceLocator
{
    private static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

    public static void Register<T>(T service) where T : class
    {
        if (service == null) throw new ArgumentNullException(nameof(service));

        if (services.TryGetValue(typeof(T), out var current) && IsAlive(current) && !ReferenceEquals(current, service))
            Debug.LogWarning($"[ServiceLocator] Se reemplaza el servicio {typeof(T).Name}.");

        services[typeof(T)] = service;
    }

    public static void Unregister<T>(T service) where T : class
    {
        if (services.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, service))
            services.Remove(typeof(T));
    }

    public static bool TryGet<T>(out T service) where T : class
    {
        if (services.TryGetValue(typeof(T), out var found) && IsAlive(found))
        {
            service = (T)found;
            return true;
        }

        service = null;
        return false;
    }

    public static T Get<T>() where T : class
    {
        if (TryGet(out T service)) return service;

        Debug.LogError($"[ServiceLocator] No hay ningún servicio registrado para {typeof(T).Name}.");
        return null;
    }

    private static bool IsAlive(object o) => o is UnityEngine.Object unityObj ? unityObj != null : o != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        services.Clear();
    }
}
