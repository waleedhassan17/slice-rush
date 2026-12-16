using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Tests.Shared;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SliceRush.Tests.EditMode
{
    public sealed class ObjectPoolTests
    {
        private GameObject _prefabObject;
        private PoolTestItem _prefab;
        private Transform _parent;
        private ObjectPool<PoolTestItem> _pool;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Parent").transform;
            _prefabObject = new GameObject("Item");
            _prefab = _prefabObject.AddComponent<PoolTestItem>();
            _prefabObject.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            _pool?.Dispose();
            _pool = null;
            Object.DestroyImmediate(_prefabObject);
            Object.DestroyImmediate(_parent.gameObject);
        }

        [Test]
        public void PrewarmMakesInactiveObjectsUnderTheParent()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 4, 10);

            Assert.That(_pool.TotalCount, Is.EqualTo(4));
            Assert.That(_pool.FreeCount, Is.EqualTo(4));
            Assert.That(_pool.ActiveCount, Is.Zero);
            Assert.That(_parent.childCount, Is.EqualTo(4));
            foreach (Transform child in _parent)
            {
                Assert.That(child.gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void PrewarmIsLimitedToTheMaximum()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 50, 6);
            Assert.That(_pool.TotalCount, Is.EqualTo(6));
        }

        [Test]
        public void GetActivatesAndReleaseDeactivates()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 2, 5);

            PoolTestItem item = _pool.Get();
            Assert.That(item.gameObject.activeSelf, Is.True);
            Assert.That(_pool.ActiveCount, Is.EqualTo(1));
            Assert.That(_pool.FreeCount, Is.EqualTo(1));

            Assert.That(_pool.Release(item), Is.True);
            Assert.That(item.gameObject.activeSelf, Is.False);
            Assert.That(_pool.ActiveCount, Is.Zero);
            Assert.That(_pool.FreeCount, Is.EqualTo(2));
        }

        [Test]
        public void AReleasedObjectIsReused()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 5);

            PoolTestItem first = _pool.Get();
            _pool.Release(first);

            Assert.That(_pool.Get(), Is.SameAs(first));
            Assert.That(_pool.TotalCount, Is.EqualTo(1));
            Assert.That(_pool.GrowCount, Is.Zero);
        }

        [Test]
        public void HooksAreCalledOncePerUseInOrder()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 5);

            PoolTestItem item = _pool.Get();
            Assert.That(item.Gets, Is.EqualTo(1));
            Assert.That(item.Releases, Is.Zero);

            _pool.Release(item);
            Assert.That(item.LastHook, Is.EqualTo("release"));
            _pool.Get();

            Assert.That(item.Gets, Is.EqualTo(2));
            Assert.That(item.Releases, Is.EqualTo(1));
            Assert.That(item.LastHook, Is.EqualTo("get"));
        }

        [Test]
        public void OnGetRunsAfterActivationAndOnReleaseBeforeDeactivation()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 5);
            PoolTestItem item = _pool.Get();
            _pool.Release(item);

            Assert.That(item.ActiveDuringGet, Is.True);
            Assert.That(item.ActiveDuringRelease, Is.True);
            Assert.That(item.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void RunningOutGrowsThePoolAndWarnsOnlyOnce()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 10);

            _pool.Get();
            LogAssert.Expect(LogType.Warning, new Regex(@"\[Core\] Pool 'Item' ran out of objects"));
            _pool.Get();
            _pool.Get();
            _pool.Get();

            Assert.That(_pool.TotalCount, Is.EqualTo(4));
            Assert.That(_pool.GrowCount, Is.EqualTo(3));
            Assert.That(_pool.ActiveCount, Is.EqualTo(4));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AtTheMaximumGetReturnsNullAndLogsOneError()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 2, 2);
            _pool.Get();
            _pool.Get();

            LogAssert.Expect(LogType.Error, new Regex(@"\[Core\] Pool 'Item' is at its maximum of 2"));
            Assert.That(_pool.Get(), Is.Null);
            Assert.That(_pool.Get(), Is.Null);

            Assert.That(_pool.TotalCount, Is.EqualTo(2));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ReleasingTwiceLogsAnErrorAndChangesNothing()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 2, 5);
            PoolTestItem item = _pool.Get();
            _pool.Release(item);

            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape($"'{item.name}' was released twice")));
            Assert.That(_pool.Release(item), Is.False);

            Assert.That(_pool.FreeCount, Is.EqualTo(2));
            Assert.That(_pool.ActiveCount, Is.Zero);
            Assert.That(item.Releases, Is.EqualTo(1), "The hook must not run a second time.");

            // The pool must still hand out two different objects, not the same one twice.
            PoolTestItem a = _pool.Get();
            PoolTestItem b = _pool.Get();
            Assert.That(a, Is.Not.SameAs(b));
        }

        [Test]
        public void ReleasingSomethingFromAnotherPoolLogsAnError()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 5);
            using var stranger = new Stranger(_prefab);

            LogAssert.Expect(LogType.Error, new Regex("did not come from this pool"));
            Assert.That(_pool.Release(stranger.Item), Is.False);
            Assert.That(_pool.ActiveCount, Is.Zero);
        }

        [Test]
        public void ReleasingNullLogsAnError()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 5);

            LogAssert.Expect(LogType.Error, new Regex("Release was given null"));
            Assert.That(_pool.Release(null), Is.False);
        }

        [Test]
        public void TheActiveListHoldsExactlyTheObjectsInUse()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 4, 4);
            var taken = new List<PoolTestItem> { _pool.Get(), _pool.Get(), _pool.Get(), _pool.Get() };

            _pool.Release(taken[1]);
            taken.RemoveAt(1);

            Assert.That(_pool.Active.Count, Is.EqualTo(3));
            for (int i = 0; i < _pool.Active.Count; i++)
            {
                Assert.That(taken, Does.Contain(_pool.Active[i]));
            }

            // Releasing the one that was moved into the gap must also keep the list right.
            _pool.Release(taken[2]);
            taken.RemoveAt(2);
            Assert.That(_pool.Active.Count, Is.EqualTo(2));
            for (int i = 0; i < _pool.Active.Count; i++)
            {
                Assert.That(taken, Does.Contain(_pool.Active[i]));
            }
        }

        [Test]
        public void ReleasingWhileLoopingBackwardsVisitsEveryObject()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 6, 6);
            for (int i = 0; i < 6; i++)
            {
                _pool.Get();
            }

            int visited = 0;
            for (int i = _pool.Active.Count - 1; i >= 0; i--)
            {
                _pool.Release(_pool.Active[i]);
                visited++;
            }

            Assert.That(visited, Is.EqualTo(6));
            Assert.That(_pool.ActiveCount, Is.Zero);
        }

        [Test]
        public void ReleaseAllReturnsEverything()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 3, 5);
            var taken = new[] { _pool.Get(), _pool.Get(), _pool.Get() };

            _pool.ReleaseAll();

            Assert.That(_pool.ActiveCount, Is.Zero);
            Assert.That(_pool.FreeCount, Is.EqualTo(3));
            foreach (PoolTestItem item in taken)
            {
                Assert.That(item.Releases, Is.EqualTo(1));
            }
        }

        [Test]
        public void ADestroyedFreeObjectIsReplaced()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 1, 5);
            Object.DestroyImmediate(_parent.GetChild(0).gameObject);

            PoolTestItem item = _pool.Get();

            Assert.That(item != null, Is.True);
            Assert.That(_pool.TotalCount, Is.EqualTo(1));
            Assert.That(_pool.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void ADestroyedActiveObjectLeavesTheActiveList()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 2, 5);
            PoolTestItem item = _pool.Get();
            Object.DestroyImmediate(item.gameObject);

            Assert.That(_pool.Release(item), Is.True);

            Assert.That(_pool.ActiveCount, Is.Zero);
            Assert.That(_pool.TotalCount, Is.EqualTo(1));
        }

        [Test]
        public void ConstructorRejectsBadArguments()
        {
            Assert.Throws<System.ArgumentNullException>(() => new ObjectPool<PoolTestItem>(null, _parent, 1, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ObjectPool<PoolTestItem>(_prefab, _parent, 0, 0));
        }

        [Test]
        public void GetAndReleaseAllocateNothing()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 8, 8);

            // The first use of each object runs its Awake, which is allowed to allocate.
            CycleThePool();
            CycleThePool();

            Assert.That(CycleThePool, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void DisposeDestroysEveryObject()
        {
            _pool = new ObjectPool<PoolTestItem>(_prefab, _parent, 3, 5);
            _pool.Get();

            _pool.Dispose();

            Assert.That(_parent.childCount, Is.Zero);
            Assert.That(_pool.TotalCount, Is.Zero);
            Assert.Throws<System.ObjectDisposedException>(() => _pool.Get());
        }

        private void CycleThePool()
        {
            PoolTestItem a = _pool.Get();
            PoolTestItem b = _pool.Get();
            _pool.Release(a);
            _pool.Release(b);
        }

        // An object made by a different pool.
        private sealed class Stranger : System.IDisposable
        {
            private readonly ObjectPool<PoolTestItem> _pool;

            public Stranger(PoolTestItem prefab)
            {
                _pool = new ObjectPool<PoolTestItem>(prefab, null, 1, 1, "Other");
                Item = _pool.Get();
            }

            public PoolTestItem Item { get; }

            public void Dispose() => _pool.Dispose();
        }
    }
}
