using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple service locator for dependency injection.
/// Allows swapping mock and real service implementations without code changes.
/// </summary>
public static class ServiceLocator
{
    private static Dictionary<System.Type, object> services = new Dictionary<System.Type, object>();

    /// <summary>
    /// Register a service instance.
    /// </summary>
    public static void Register<T>(T instance) where T : class
    {
        System.Type type = typeof(T);
        if (services.ContainsKey(type))
        {
            Debug.LogWarning($"Service {type.Name} already registered. Overwriting.");
            services[type] = instance;
        }
        else
        {
            services.Add(type, instance);
        }
        Debug.Log($"ServiceLocator: Registered {type.Name}");
    }

    /// <summary>
    /// Get a service instance by interface type.
    /// </summary>
    public static T Get<T>() where T : class
    {
        System.Type type = typeof(T);
        if (services.TryGetValue(type, out object service))
        {
            return service as T;
        }

        Debug.LogError($"ServiceLocator: No service registered for type {type.Name}");
        return null;
    }

    /// <summary>
    /// Check if a service is registered.
    /// </summary>
    public static bool IsRegistered<T>() where T : class
    {
        return services.ContainsKey(typeof(T));
    }

    /// <summary>
    /// Clear all registered services.
    /// </summary>
    public static void Clear()
    {
        services.Clear();
    }
}
