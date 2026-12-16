using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SliceRush.Core
{
    /// <summary>The part of a pool that doesn't depend on the type it holds.</summary>
    public interface IObjectPool
    {
        /// <summary>The pool's name, used in log messages.</summary>
        string Name { get; }

        /// <summary>How many objects are in use right now.</summary>
        int ActiveCount { get; }

        /// <summary>How many objects the pool has made, in use or not.</summary>
        int TotalCount { get; }

        /// <summary>Returns every object in use to the pool.</summary>
        void ReleaseAll();

        /// <summary>Destroys every object the pool made. The pool can't be used afterwards.</summary>
        void Dispose();
    }

    /// <summary>
    /// Reuses instances of a prefab so that nothing is created or destroyed while the game runs.
    /// Main thread only. Getting and releasing allocate nothing, except when the pool has to grow.
    /// </summary>
    /// <remarks>
    /// The pool is filled once, with <c>prewarm</c> instances. If it runs out it grows by one instance at a
    /// time, up to <c>max</c>, and warns once so the prewarm count can be raised. At <c>max</c>,
    /// <see cref="Get"/> returns null. Pooled objects stay under the parent they were created under.
    /// </remarks>
    /// <typeparam name="T">The component on the prefab's root. If it implements <see cref="IPoolable"/>,
    /// the pool calls its hooks.</typeparam>
    public sealed class ObjectPool<T> : IObjectPool where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly int _max;
        private readonly Stack<Entry> _free;
        private readonly List<T> _active;
        private readonly Dictionary<T, Entry> _entries;
        private bool _warnedAboutGrowing;
        private bool _warnedAboutMax;
        private bool _disposed;

        /// <summary>Creates the pool and makes its first instances.</summary>
        /// <param name="prefab">What to instantiate. It may be a prefab asset or an inactive scene object.</param>
        /// <param name="parent">Where the instances live. Can be null.</param>
        /// <param name="prewarm">How many instances to make now. Limited to <paramref name="max"/>.</param>
        /// <param name="max">The most instances the pool will ever make. At least 1.</param>
        /// <param name="name">Name for log messages. Defaults to the prefab's name.</param>
        public ObjectPool(T prefab, Transform parent, int prewarm, int max, string name = null)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            if (max < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "A pool must be able to hold at least one object.");
            }

            _prefab = prefab;
            _parent = parent;
            _max = max;
            Name = string.IsNullOrEmpty(name) ? prefab.name : name;

            // Everything is sized for the maximum, so none of it has to grow while playing.
            _free = new Stack<Entry>(max);
            _active = new List<T>(max);
            _entries = new Dictionary<T, Entry>(max, new ReferenceComparer());

            int count = Mathf.Clamp(prewarm, 0, max);
            for (int i = 0; i < count; i++)
            {
                _free.Push(CreateEntry());
            }
        }

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>The most instances the pool will make.</summary>
        public int Max => _max;

        /// <inheritdoc />
        public int ActiveCount => _active.Count;

        /// <inheritdoc />
        public int TotalCount => _entries.Count;

        /// <summary>How many instances are waiting to be reused.</summary>
        public int FreeCount => _free.Count;

        /// <summary>How many times the pool had to make an instance after its first filling.</summary>
        public int GrowCount { get; private set; }

        /// <summary>
        /// The objects in use, in no particular order. Read it with an index loop: a foreach allocates.
        /// Releasing an object moves the last one into its place, so loop backwards if you release as you go.
        /// </summary>
        public IReadOnlyList<T> Active => _active;

        /// <summary>
        /// Takes an object out of the pool, activates it and calls its <see cref="IPoolable.OnGet"/>.
        /// Returns null if the pool is at its maximum and every object is in use.
        /// </summary>
        public T Get()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(Name);
            }

            Entry entry = PopFree();
            if (entry == null)
            {
                if (_entries.Count >= _max)
                {
                    if (!_warnedAboutMax)
                    {
                        _warnedAboutMax = true;
                        GameLog.Error(
                            LogCategory.Core,
                            $"Pool '{Name}' is at its maximum of {_max} and every object is in use. Nothing was returned.");
                    }

                    return null;
                }

                if (!_warnedAboutGrowing)
                {
                    _warnedAboutGrowing = true;
                    GameLog.Warning(
                        LogCategory.Core,
                        $"Pool '{Name}' ran out of objects and made another. Raise its prewarm count above {_entries.Count}.");
                }

                GrowCount++;
                entry = CreateEntry();
            }

            entry.ActiveIndex = _active.Count;
            _active.Add(entry.Item);
            entry.Item.gameObject.SetActive(true);
            entry.Poolable?.OnGet();
            return entry.Item;
        }

        /// <summary>
        /// Calls the object's <see cref="IPoolable.OnRelease"/>, deactivates it and makes it available again.
        /// Returns false, and changes nothing, if the object is already in the pool or came from another pool.
        /// </summary>
        public bool Release(T item)
        {
            if (ReferenceEquals(item, null))
            {
                GameLog.Error(LogCategory.Core, $"Pool '{Name}': Release was given null.");
                return false;
            }

            if (IsDestroyed(item))
            {
                return ReleaseDestroyed(item);
            }

            if (!_entries.TryGetValue(item, out Entry entry))
            {
                GameLog.Error(LogCategory.Core, $"Pool '{Name}': '{item.name}' did not come from this pool, so it was not released.", item);
                return false;
            }

            if (entry.ActiveIndex < 0)
            {
                GameLog.Error(
                    LogCategory.Core,
                    $"Pool '{Name}': '{item.name}' was released twice. The second release was ignored.",
                    item);
                return false;
            }

            RemoveFromActive(entry);
            entry.Poolable?.OnRelease();
            item.gameObject.SetActive(false);
            _free.Push(entry);
            return true;
        }

        /// <inheritdoc />
        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Release(_active[i]);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (KeyValuePair<T, Entry> pair in _entries)
            {
                DestroyItem(pair.Key);
            }

            _entries.Clear();
            _free.Clear();
            _active.Clear();
        }

        private Entry CreateEntry()
        {
            T item = Object.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(false);
            item.name = $"{Name} {_entries.Count + 1}";

            var entry = new Entry { Item = item, Poolable = item as IPoolable };
            _entries.Add(item, entry);
            return entry;
        }

        // Skips objects that were destroyed from outside, for example by unloading a scene.
        private Entry PopFree()
        {
            while (_free.Count > 0)
            {
                Entry entry = _free.Pop();
                if (!IsDestroyed(entry.Item))
                {
                    return entry;
                }

                _entries.Remove(entry.Item);
            }

            return null;
        }

        // A destroyed object can't be reused, but it must not stay in the active list.
        private bool ReleaseDestroyed(T item)
        {
            if (!_entries.TryGetValue(item, out Entry entry))
            {
                return false;
            }

            if (entry.ActiveIndex >= 0)
            {
                RemoveFromActive(entry);
            }

            _entries.Remove(item);
            return true;
        }

        // Moves the last active object into the freed place, so removing is O(1).
        private void RemoveFromActive(Entry entry)
        {
            int last = _active.Count - 1;
            int index = entry.ActiveIndex;
            if (index != last)
            {
                T moved = _active[last];
                _active[index] = moved;
                _entries[moved].ActiveIndex = index;
            }

            _active.RemoveAt(last);
            entry.ActiveIndex = -1;
        }

        // The cast picks Unity's comparison, which is true for an object that was destroyed.
        private static bool IsDestroyed(T item) => (Object)item == null;

        private static void DestroyItem(T item)
        {
            if (IsDestroyed(item))
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(item.gameObject);
            }
            else
            {
                Object.DestroyImmediate(item.gameObject);
            }
        }

        private sealed class Entry
        {
            public T Item;
            public IPoolable Poolable;
            public int ActiveIndex = -1;
        }

        // Unity objects compare by native identity, which is slower and treats a destroyed object as null.
        // The pool only needs to know which managed object it was given.
        private sealed class ReferenceComparer : IEqualityComparer<T>
        {
            public bool Equals(T x, T y) => ReferenceEquals(x, y);

            public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
        }
    }
}
