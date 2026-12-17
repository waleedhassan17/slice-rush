using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SliceRush.Data;
using UnityEditor;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// The fruit catalog's inspector: the usual list, and a Validate button that checks it and says what is wrong, or
    /// how likely each fruit is if nothing is.
    /// </summary>
    [CustomEditor(typeof(FruitCatalog))]
    public sealed class FruitCatalogEditor : Editor
    {
        private string _message;
        private bool _valid;

        /// <inheritdoc />
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Validate"))
            {
                _message = Describe((FruitCatalog)target, out _valid);
            }

            if (!string.IsNullOrEmpty(_message))
            {
                EditorGUILayout.HelpBox(_message, _valid ? MessageType.Info : MessageType.Error);
            }
        }

        /// <summary>
        /// Checks a catalog and writes what it found. A catalog with problems gets one line for each. A good one gets a
        /// line for each fruit with its chance of being launched.
        /// </summary>
        /// <param name="catalog">The catalog to check.</param>
        /// <param name="valid">Whether it has no problems.</param>
        public static string Describe(FruitCatalog catalog, out bool valid)
        {
            var problems = new List<string>();
            valid = catalog.Validate(problems);
            var text = new StringBuilder();
            if (!valid)
            {
                text.Append(problems.Count).Append(problems.Count == 1 ? " problem:" : " problems:");
                foreach (string problem in problems)
                {
                    text.Append('\n').Append("- ").Append(problem);
                }

                return text.ToString();
            }

            var picker = catalog.CreatePicker();
            text.Append("All ").Append(catalog.Count).Append(" fruit are fine. Chance of each launch:");
            for (int i = 0; i < picker.Count; i++)
            {
                text.Append('\n').Append("- ").Append(catalog.Fruits[i].Id).Append(": ")
                    .Append((picker.ProbabilityOf(i) * 100d).ToString("0.0", CultureInfo.InvariantCulture)).Append('%');
            }

            return text.ToString();
        }
    }
}
