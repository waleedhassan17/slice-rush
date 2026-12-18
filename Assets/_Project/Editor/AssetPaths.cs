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
        public const string LaunchSettings = Root + "ScriptableObjects/LaunchSettings.asset";
        public const string TemporarySpawnerSettings = Root + "ScriptableObjects/TemporarySpawnerSettings.asset";
        public const string PoolConfig = Root + "ScriptableObjects/PoolConfig.asset";
        public const string FruitMaterial = Root + "Art/Materials/FruitPlaceholder.mat";
        public const string FruitMarkerMaterial = Root + "Art/Materials/FruitMarker.mat";
        public const string FruitPrefab = Root + "Prefabs/Fruit.prefab";
        public const string SliceSettings = Root + "ScriptableObjects/SliceSettings.asset";
        public const string JuiceShader = Root + "Art/Shaders/Juice.shader";
        public const string JuiceMaterial = Root + "Art/Materials/Juice.mat";
        public const string JuiceDotTexture = Root + "Art/Textures/JuiceDot.png";
        public const string FleshPlaceholderMaterial = Root + "Art/Materials/FruitFleshPlaceholder.mat";
        public const string MeshFolder = Root + "Art/Meshes";
        public const string PlaceholderName = "PlaceholderFruit";
        public const string PlaceholderLeftMesh = MeshFolder + "/PlaceholderFruit_Left.asset";
        public const string PlaceholderRightMesh = MeshFolder + "/PlaceholderFruit_Right.asset";
        public const string FruitArt = Root + "Art/Fruits";
        public const string FruitDataFolder = Root + "ScriptableObjects/Fruits";
        public const string FruitCatalog = Root + "ScriptableObjects/FruitCatalog.asset";
        public const string SplatterMaterial = Root + "Art/Materials/Splatter.mat";
        public const string SplatterPrefab = Root + "Prefabs/Splatter.prefab";
        public const string SplatterPictureFormat = FruitArt + "/Textures/Splatter_{0}.png";
        public const string FruitHalfPrefab = Root + "Prefabs/FruitHalf.prefab";
        public const string JuiceBurstPrefab = Root + "Prefabs/JuiceBurst.prefab";
        public const string BombFolder = Root + "Art/Bomb";
        public const string BombMesh = BombFolder + "/SeedPodBomb.asset";
        public const string BombSkinTexture = BombFolder + "/SeedPodBomb_Skin.png";
        public const string BombSkinMaterial = BombFolder + "/SeedPodBomb_Skin.mat";
        public const string BombCoreSprite = BombFolder + "/SeedPodBomb_Core.png";
        public const string BombData = Root + "ScriptableObjects/Bomb.asset";
        public const string BombPrefab = Root + "Prefabs/Bomb.prefab";
        public const string SurvivalRules = Root + "ScriptableObjects/SurvivalRules.asset";
        public const string SurvivalArtFolder = Root + "Art/Survival";
        public const string PuddleSprite = SurvivalArtFolder + "/MissPuddle.png";
        public const string RingSprite = SurvivalArtFolder + "/ShockwaveRing.png";
        public const string MissPuddlePrefab = Root + "Prefabs/MissPuddle.prefab";
        public const string ExplosionBurstPrefab = Root + "Prefabs/ExplosionBurst.prefab";
        public const string UiArtFolder = Root + "Art/UI";
        public const string LeafSprite = UiArtFolder + "/FreshnessLeaf.png";
        public const string BadgeSprite = UiArtFolder + "/NewBestBadge.png";
        public const string PanelSprite = UiArtFolder + "/RoundedPanel.png";
        public const string UiPrefabFolder = Root + "Prefabs/UI";
        public const string MainMenuPrefab = UiPrefabFolder + "/MainMenu.prefab";
        public const string HudPrefab = UiPrefabFolder + "/Hud.prefab";
        public const string GameOverPrefab = UiPrefabFolder + "/GameOver.prefab";
        public const string DebugOverlayPrefab = UiPrefabFolder + "/DebugOverlay.prefab";
    }
}
