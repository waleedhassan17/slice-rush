using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SliceRush.EditorTools
{
    /// <summary>Applies the project, player, quality and rendering settings. Safe to run again.</summary>
    internal static class ProjectConfigurator
    {
        // "Waleed Games" is a placeholder until the store listing exists.
        private const string CompanyName = "Waleed Games";
        private const string ProductName = "Slice Rush";
        private const string PackageId = "com.wgames.slicerush";
        private const int MinimumAndroidApi = 26;

        private const string MobilePipelinePath = "Assets/Settings/Mobile_RPAsset.asset";
        private const string QualityLevelName = "Mobile";

        // Values of the activeInputHandler setting: 0 = old, 1 = new Input System, 2 = both.
        private const int NewInputSystem = 1;

        // Smooths fruit edges at little cost on the tile-based GPUs phones use.
        private const int MsaaSamples = 2;

        /// <summary>Applies every setting.</summary>
        public static void Apply()
        {
            ConfigurePlayer();
            ConfigureInput();
            ConfigurePipeline();
            ConfigureQuality();
            Debug.Log("[Setup] Project settings applied.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinimumAndroidApi;

            // Auto means the newest API level installed with the Editor.
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        }

        private static void ConfigureInput()
        {
            SerializedObject player = OpenProjectSettings("PlayerSettings");
            SerializedProperty handler = Find(player, "activeInputHandler");
            if (handler.intValue != NewInputSystem)
            {
                handler.intValue = NewInputSystem;
                player.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning("[Setup] Switched to the new Input System. Restart the Editor to activate it.");
            }
        }

        // Starts from the template's mobile pipeline and turns off what a game of flat-lit fruit in
        // front of a backdrop doesn't use.
        internal static void ConfigurePipeline()
        {
            RenderPipelineAsset pipeline = LoadPipeline();
            var serialized = new SerializedObject(pipeline);
            Find(serialized, "m_RenderScale").floatValue = 1f;
            Find(serialized, "m_MSAA").intValue = MsaaSamples;
            Find(serialized, "m_SupportsHDR").boolValue = false;
            Find(serialized, "m_RequireDepthTexture").boolValue = false;
            Find(serialized, "m_RequireOpaqueTexture").boolValue = false;
            Find(serialized, "m_MainLightShadowsSupported").boolValue = false;
            Find(serialized, "m_AdditionalLightsRenderingMode").intValue = 0;
            Find(serialized, "m_SupportsLightCookies").boolValue = false;
            Find(serialized, "m_UseSRPBatcher").boolValue = true;
            Find(serialized, "m_VolumeProfile").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        // Keeps one quality level, so the Editor shows exactly what the phone will render.
        private static void ConfigureQuality()
        {
            SerializedObject quality = OpenProjectSettings("QualitySettings");
            SerializedProperty levels = Find(quality, "m_QualitySettings");
            for (int i = levels.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                if (level.FindPropertyRelative("name").stringValue != QualityLevelName)
                {
                    levels.DeleteArrayElementAtIndex(i);
                    continue;
                }

                // Application.targetFrameRate is ignored while vSync is on.
                level.FindPropertyRelative("vSyncCount").intValue = 0;

                // URP copies the pipeline's value here whenever the Editor runs with graphics. Writing the
                // same value keeps the file from changing by itself.
                level.FindPropertyRelative("antiAliasing").intValue = MsaaSamples;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = LoadPipeline();
            }

            if (levels.arraySize != 1)
            {
                throw new InvalidOperationException($"Quality level '{QualityLevelName}' was not found.");
            }

            Find(quality, "m_CurrentQuality").intValue = 0;
            SerializedProperty defaults = Find(quality, "m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++)
            {
                defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 0;
            }

            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RenderPipelineAsset LoadPipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MobilePipelinePath);
            return pipeline != null
                ? pipeline
                : throw new InvalidOperationException($"No render pipeline asset at {MobilePipelinePath}.");
        }

        private static SerializedObject OpenProjectSettings(string name)
        {
            Object settings = Unsupported.GetSerializedAssetInterfaceSingleton(name);
            return new SerializedObject(settings);
        }

        // Fails loudly if a Unity update renames a setting, instead of silently skipping it.
        private static SerializedProperty Find(SerializedObject target, string property)
        {
            return target.FindProperty(property)
                ?? throw new InvalidOperationException($"{target.targetObject.name} has no setting '{property}'.");
        }
    }
}
