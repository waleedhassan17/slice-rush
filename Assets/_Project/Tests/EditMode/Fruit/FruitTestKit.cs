using System.Collections.Generic;
using SliceRush.Data;
using UnityEditor;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    /// <summary>Makes fruit data and catalogs for tests, and destroys them again.</summary>
    internal sealed class FruitTestKit
    {
        private readonly List<Object> _made = new List<Object>();
        private Mesh _mesh;
        private Material _material;

        /// <summary>Makes a fruit that passes every check. <paramref name="change"/> may then spoil one thing.</summary>
        public FruitData Fruit(string id, float weight = 1f, System.Action<SerializedObject> change = null)
        {
            var data = Track(ScriptableObject.CreateInstance<FruitData>());
            data.name = id;
            var serialized = new SerializedObject(data);
            serialized.FindProperty("_id").stringValue = id;
            serialized.FindProperty("_displayName").stringValue = id;
            serialized.FindProperty("_wholeMesh").objectReferenceValue = SharedMesh();
            serialized.FindProperty("_leftHalfMesh").objectReferenceValue = SharedMesh();
            serialized.FindProperty("_rightHalfMesh").objectReferenceValue = SharedMesh();
            serialized.FindProperty("_skinMaterial").objectReferenceValue = SharedMaterial();
            serialized.FindProperty("_fleshMaterial").objectReferenceValue = SharedMaterial();
            serialized.FindProperty("_spawnWeight").floatValue = weight;
            change?.Invoke(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return data;
        }

        /// <summary>Makes a catalog of these fruit, which may include null.</summary>
        public FruitCatalog Catalog(params FruitData[] fruits)
        {
            var catalog = Track(ScriptableObject.CreateInstance<FruitCatalog>());
            var serialized = new SerializedObject(catalog);
            SerializedProperty list = serialized.FindProperty("_fruits");
            list.arraySize = fruits.Length;
            for (int i = 0; i < fruits.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = fruits[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        /// <summary>Destroys everything made.</summary>
        public void Dispose()
        {
            foreach (Object item in _made)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }

            _made.Clear();
        }

        private Mesh SharedMesh()
        {
            if (_mesh == null)
            {
                _mesh = Track(new Mesh { name = "TestMesh" });
            }

            return _mesh;
        }

        private Material SharedMaterial()
        {
            if (_material == null)
            {
                _material = Track(new Material(Shader.Find("Sprites/Default")) { name = "TestMaterial" });
            }

            return _material;
        }

        private T Track<T>(T item) where T : Object
        {
            _made.Add(item);
            return item;
        }
    }
}
