using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Builds the Android APK from the command line:
    /// <c>Unity -batchmode -projectPath . -buildTarget Android -executeMethod SliceRush.EditorTools.BuildScript.BuildAndroid -quit</c>
    /// (<c>tools/build-android.sh</c> does this). The version code is the number of git tags. A release build is signed
    /// with the keystore named by environment variables; <c>-sliceDevelopment</c> makes a development build that may use
    /// the debug key. The process exits with 0 only if the build succeeded.
    /// </summary>
    public static class BuildScript
    {
        private const int ExitOk = 0;
        private const int ExitFailed = 1;

        /// <summary>Builds the APK. Exits the Editor with a code in batch mode.</summary>
        public static void BuildAndroid()
        {
            int code = ExitFailed;
            try
            {
                code = Build(BuildArguments.Parse(Environment.GetCommandLineArgs())) ? ExitOk : ExitFailed;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Build] " + exception.Message);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
        }

        private static bool Build(BuildArguments arguments)
        {
            if (!BuildSigning.TryResolve(Environment.GetEnvironmentVariable, arguments.Development, out BuildSigning signing, out string problem))
            {
                throw new InvalidOperationException(problem);
            }

            string project = Directory.GetParent(Application.dataPath).FullName;
            int versionCode = BuildVersion.FromGit(project, out string warning);
            if (warning != null)
            {
                Debug.LogWarning("[Build] " + warning);
            }

            string[] scenes = EnabledScenes();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No scene is enabled in Build Settings. Run Slice Rush > Setup > Day 1.");
            }

            string folder = Path.IsPathRooted(arguments.Output) ? arguments.Output : Path.Combine(project, arguments.Output);
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, $"SliceRush-{PlayerSettings.bundleVersion}-{versionCode}.apk");

            // The signing and the version code are applied for this build only and put back afterwards, so a build
            // leaves nothing in ProjectSettings.
            int oldCode = PlayerSettings.Android.bundleVersionCode;
            bool oldCustom = PlayerSettings.Android.useCustomKeystore;
            string oldKeystore = PlayerSettings.Android.keystoreName;
            string oldAlias = PlayerSettings.Android.keyaliasName;
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
                EditorUserBuildSettings.buildAppBundle = false;
                ApplySigning(signing);

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = file,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = arguments.Development ? BuildOptions.Development : BuildOptions.None
                };

                Debug.Log($"[Build] Android {(arguments.Development ? "development" : "release")} build, version {PlayerSettings.bundleVersion} ({versionCode}), "
                    + $"{(signing.UseKeystore ? "signed with the keystore from the environment" : "signed with the debug key")}.");
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                Debug.Log($"[Build] {summary.result}: {summary.outputPath}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s, "
                    + $"{summary.totalErrors} errors, {summary.totalWarnings} warnings.");
                return summary.result == BuildResult.Succeeded && File.Exists(file);
            }
            finally
            {
                PlayerSettings.Android.bundleVersionCode = oldCode;
                PlayerSettings.Android.useCustomKeystore = oldCustom;
                RestoreKeystoreNames(oldKeystore, oldAlias);
                EditorUserBuildSettings.buildAppBundle = oldBundle;
            }
        }

        // The property setters turn an empty name into "{inproject}: ", which would show up as a change in ProjectSettings
        // after every build. Writing the serialized fields puts back exactly what was there.
        private static void RestoreKeystoreNames(string keystore, string alias)
        {
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            SerializedProperty keystoreName = settings.FindProperty("AndroidKeystoreName");
            SerializedProperty aliasName = settings.FindProperty("AndroidKeyaliasName");
            if (keystoreName == null || aliasName == null)
            {
                throw new InvalidOperationException("The player settings have no keystore fields: a Unity update must have renamed them.");
            }

            keystoreName.stringValue = keystore ?? string.Empty;
            aliasName.stringValue = alias ?? string.Empty;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplySigning(BuildSigning signing)
        {
            if (!signing.UseKeystore)
            {
                PlayerSettings.Android.useCustomKeystore = false;
                return;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = signing.KeystorePath;
            PlayerSettings.Android.keystorePass = signing.KeystorePassword;
            PlayerSettings.Android.keyaliasName = signing.KeyAlias;
            PlayerSettings.Android.keyaliasPass = signing.KeyPassword;
        }

        private static string[] EnabledScenes()
        {
            var scenes = new System.Collections.Generic.List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }

            return scenes.ToArray();
        }
    }
}
