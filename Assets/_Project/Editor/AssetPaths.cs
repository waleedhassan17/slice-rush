namespace SliceRush.EditorTools
{
    /// <summary>Where the setup scripts keep the assets they create.</summary>
    internal static class AssetPaths
    {
        public const string Root = "Assets/_Project/";
        public const string BootScene = Root + "Scenes/Boot.unity";
        public const string GameScene = Root + "Scenes/Game.unity";
        public const string GameConfig = Root + "ScriptableObjects/GameConfig.asset";
        public const string BackgroundMaterial = Root + "Art/Materials/Background.mat";
        public const string BladeSettings = Root + "ScriptableObjects/BladeSettings.asset";
        public const string BladeShader = Root + "Art/Shaders/BladeTrail.shader";
        public const string BladeMaterial = Root + "Art/Materials/BladeTrail.mat";
        public const string BladePrefab = Root + "Prefabs/Blade.prefab";
    }
}
