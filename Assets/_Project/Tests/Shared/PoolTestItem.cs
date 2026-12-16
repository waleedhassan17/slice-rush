using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Tests.Shared
{
    /// <summary>
    /// A pooled object that records which hooks the pool called. Lives in its own assembly because
    /// EditMode test assemblies are editor-only, and an editor script can't be added to a GameObject.
    /// Its hooks allocate nothing, so it can be used to measure the pool.
    /// </summary>
    public sealed class PoolTestItem : MonoBehaviour, IPoolable
    {
        /// <summary>How many times the pool has called <see cref="OnGet"/>.</summary>
        public int Gets { get; private set; }

        /// <summary>How many times the pool has called <see cref="OnRelease"/>.</summary>
        public int Releases { get; private set; }

        /// <summary>Whether the object was active while <see cref="OnGet"/> ran.</summary>
        public bool ActiveDuringGet { get; private set; }

        /// <summary>Whether the object was active while <see cref="OnRelease"/> ran.</summary>
        public bool ActiveDuringRelease { get; private set; }

        /// <summary>"get" or "release", whichever hook ran last. Empty before any.</summary>
        public string LastHook { get; private set; } = string.Empty;

        public void OnGet()
        {
            Gets++;
            ActiveDuringGet = gameObject.activeSelf;
            LastHook = "get";
        }

        public void OnRelease()
        {
            Releases++;
            ActiveDuringRelease = gameObject.activeSelf;
            LastHook = "release";
        }
    }
}
