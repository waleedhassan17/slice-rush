using System.Collections.Generic;
using System.IO;
using SliceRush.Data;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes the fruit catalog, or adds fruit to the one that exists. Anything already in it stays, in its place,
    /// so a fruit added or reordered by hand is kept.
    /// </summary>
    internal static class FruitCatalogBuilder
    {
        /// <summary>Puts the fruit in the catalog at the path, making the catalog if needed. Returns it.</summary>
        public static FruitCatalog Build(string catalogPath, IReadOnlyList<FruitData> fruits)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(catalogPath));
            var catalog = AssetDatabase.LoadAssetAtPath<FruitCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<FruitCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
                Debug.Log($"[Setup] Created {catalogPath}");
            }

            var serialized = new SerializedObject(catalog);
            SerializedProperty list = serialized.FindProperty("_fruits");
            var present = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            foreach (FruitData fruit in fruits)
            {
                if (present.Add(fruit))
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fruit;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }
    }
}
