using System.Text.RegularExpressions;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using SliceRush.Tests.Shared;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.EditMode
{
    public sealed class PoolRegistryTests
    {
        private GameObject _prefabObject;
        private PoolTestItem _prefab;
        private GameObject _registryObject;
        private Transform _poolsRoot;
        private PoolRegistry _registry;
        private PoolConfig _config;

        [SetUp]
        public void SetUp()
        {
            _prefabObject = new GameObject("Item");
            _prefab = _prefabObject.AddComponent<PoolTestItem>();
            _prefabObject.SetActive(false);

            _poolsRoot = new GameObject("Pools").transform;
            _registryObject = new GameObject("Registry");
            _registry = _registryObject.AddComponent<PoolRegistry>();
            _config = ScriptableObject.CreateInstance<PoolConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_registryObject);
            Object.DestroyImmediate(_poolsRoot.gameObject);
            Object.DestroyImmediate(_prefabObject);
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void ConfigFindsAnEntryByPrefab()
        {
            SetEntries(new PoolEntry(_prefabObject, 3, 9));

            Assert.That(_config.TryGetEntry(_prefabObject, out PoolEntry entry), Is.True);
            Assert.That(entry.Prewarm, Is.EqualTo(3));
            Assert.That(entry.Max, Is.EqualTo(9));
            Assert.That(_config.TryGetEntry(new GameObject("Other"), out _), Is.False);
        }

        [Test]
        public void AnEntryNeverHasAMaximumBelowItsPrewarm()
        {
            var entry = new PoolEntry(_prefabObject, 10, 4);
            Assert.That(entry.Max, Is.EqualTo(10));

            Assert.That(new PoolEntry(_prefabObject, -5, 0).Max, Is.EqualTo(1));
            Assert.That(new PoolEntry(_prefabObject, -5, 0).Prewarm, Is.Zero);
        }

        [Test]
        public void ThePoolIsSizedFromTheConfig()
        {
            Wire(new PoolEntry(_prefabObject, 5, 7));

            ObjectPool<PoolTestItem> pool = _registry.GetPool(_prefab);

            Assert.That(pool.TotalCount, Is.EqualTo(5));
            Assert.That(pool.Max, Is.EqualTo(7));
        }

        [Test]
        public void AskingTwiceGivesTheSamePool()
        {
            Wire(new PoolEntry(_prefabObject, 2, 4));

            Assert.That(_registry.GetPool(_prefab), Is.SameAs(_registry.GetPool(_prefab)));
            Assert.That(_registry.PoolCount, Is.EqualTo(1));
        }

        [Test]
        public void PoolObjectsLiveUnderThePoolsRoot()
        {
            Wire(new PoolEntry(_prefabObject, 2, 4));

            _registry.GetPool(_prefab);

            Assert.That(_poolsRoot.childCount, Is.EqualTo(1));
            Transform container = _poolsRoot.GetChild(0);
            Assert.That(container.name, Is.EqualTo("Pool Item"));
            Assert.That(container.childCount, Is.EqualTo(2));
        }

        [Test]
        public void APrefabMissingFromTheConfigWarnsAndUsesTheFallback()
        {
            Wire();

            LogAssert.Expect(LogType.Warning, new Regex(@"'Item' is not in the PoolConfig"));
            ObjectPool<PoolTestItem> pool = _registry.GetPool(_prefab);

            Assert.That(pool.TotalCount, Is.GreaterThan(0));
            Assert.That(pool.Max, Is.GreaterThan(pool.TotalCount));
        }

        [Test]
        public void AskingForAnotherComponentTypeOfTheSamePrefabIsAnError()
        {
            Wire(new PoolEntry(_prefabObject, 1, 2));
            _registry.GetPool(_prefab);

            Assert.Throws<System.InvalidOperationException>(() => _registry.GetPool(_prefab.transform));
        }

        [Test]
        public void NullPrefabIsRejected()
        {
            Wire();
            Assert.Throws<System.ArgumentNullException>(() => _registry.GetPool<PoolTestItem>(null));
        }

        [Test]
        public void TotalActiveAndReleaseAllCoverEveryPool()
        {
            Wire(new PoolEntry(_prefabObject, 3, 3));
            ObjectPool<PoolTestItem> pool = _registry.GetPool(_prefab);
            pool.Get();
            pool.Get();

            Assert.That(_registry.TotalActive, Is.EqualTo(2));

            _registry.ReleaseAll();

            Assert.That(_registry.TotalActive, Is.Zero);
            Assert.That(pool.ActiveCount, Is.Zero);
        }

        private void Wire(params PoolEntry[] entries)
        {
            SetEntries(entries);
            var registry = new SerializedObject(_registry);
            registry.FindProperty("_config").objectReferenceValue = _config;
            registry.FindProperty("_poolsRoot").objectReferenceValue = _poolsRoot;
            registry.ApplyModifiedPropertiesWithoutUndo();
        }

        private void SetEntries(params PoolEntry[] entries)
        {
            var config = new SerializedObject(_config);
            SerializedProperty list = config.FindProperty("_entries");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_prefab").objectReferenceValue = entries[i].Prefab;
                element.FindPropertyRelative("_prewarm").intValue = entries[i].Prewarm;
                element.FindPropertyRelative("_max").intValue = entries[i].Max;
            }

            config.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
