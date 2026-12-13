using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>Helpers for building objects that may already exist.</summary>
    internal static class GameObjectExtensions
    {
        /// <summary>Returns the component, adding it first if it is missing.</summary>
        public static T GetOrAdd<T>(this GameObject target) where T : Component
        {
            return target.TryGetComponent(out T component) ? component : target.AddComponent<T>();
        }
    }
}
