using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SliceRush.EditorTools
{
    /// <summary>Makes sure TextMeshPro's essential resources (default font, shaders, settings) are in the project.</summary>
    internal static class TextMeshProSetup
    {
        private const string TargetFolder = "Assets/TextMesh Pro/";
        private const string SettingsPath = TargetFolder + "Resources/TMP Settings.asset";
        private const string PackageFile = "Package Resources/TMP Essential Resources.unitypackage";

        /// <summary>
        /// Adds the essentials if they are missing. Unity's own import runs some time after the call
        /// and never finishes in a batch-mode run, so the files are unpacked directly.
        /// </summary>
        public static void ImportEssentials()
        {
            if (File.Exists(SettingsPath))
            {
                return;
            }

            string packageRoot = PackageInfo.FindForAssembly(typeof(TMP_Settings).Assembly).resolvedPath;
            UnityPackageExtractor.Extract(Path.Combine(packageRoot, PackageFile), TargetFolder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath) == null)
            {
                throw new FileNotFoundException("TextMeshPro essentials were not imported.", SettingsPath);
            }

            Debug.Log("[Setup] Added TextMeshPro essentials.");
        }
    }
}
