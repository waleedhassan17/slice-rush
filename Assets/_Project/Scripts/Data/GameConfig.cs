using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>Settings the game needs before anything else runs.</summary>
    [CreateAssetMenu(menuName = "Slice Rush/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Tooltip("Frames per second the game asks the device for.")]
        [SerializeField, Min(30)] private int _targetFrameRate = 60;

        [Tooltip("Scene loaded once the services are ready. Must be in Build Settings.")]
        [SerializeField] private string _gameSceneName = "Game";

        /// <summary>Frames per second the game asks the device for.</summary>
        public int TargetFrameRate => _targetFrameRate;

        /// <summary>Name of the scene loaded after Boot.</summary>
        public string GameSceneName => _gameSceneName;
    }
}
