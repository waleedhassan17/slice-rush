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
    }
}
