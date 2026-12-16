using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace SliceRush.Core
{
    /// <summary>
    /// Finds the game's services by interface. The Bootstrapper registers them before any
    /// gameplay code runs. Look a service up once and keep the reference; don't call Get every frame.
    /// </summary>
    public static partial class ServiceLocator
    {
        [AutoStaticsCleanup]
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        /// <summary>Registers a service under its interface, replacing any earlier one.</summary>
        public static void Register<TService>(TService service) where TService : class
        {
            Services[typeof(TService)] = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <summary>
        /// Removes a service, but only if it is the one registered. A service that was already replaced
        /// stays. Returns whether anything was removed. Call it when a scene object that registered
        /// itself is destroyed.
        /// </summary>
        public static bool Unregister<TService>(TService service) where TService : class
        {
            return Services.TryGetValue(typeof(TService), out object found)
                && ReferenceEquals(found, service)
                && Services.Remove(typeof(TService));
        }

        /// <summary>Returns a service, or throws if it was never registered.</summary>
        public static TService Get<TService>() where TService : class
        {
            if (TryGet(out TService service))
            {
                return service;
            }

            throw new InvalidOperationException(
                $"No {typeof(TService).Name} is registered. Start the game from the Boot scene.");
        }

        /// <summary>Looks a service up without throwing.</summary>
        public static bool TryGet<TService>(out TService service) where TService : class
        {
            if (Services.TryGetValue(typeof(TService), out object found))
            {
                service = (TService)found;
                return true;
            }

            service = null;
            return false;
        }

        /// <summary>Removes every service.</summary>
        public static void Clear()
        {
            Services.Clear();
        }
    }
}
