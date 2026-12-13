using SliceRush.Data;
using SliceRush.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SliceRush.Core
{
    /// <summary>
    /// The first script to run. Registers the services, loads the Game scene and then
    /// moves the GameManager to the Menu state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Bootstrapper : MonoBehaviour
    {
        [SerializeField] private GameConfig _config;

        private void Start()
        {
            ApplyFrameRate();
            RegisterServices();

            AsyncOperation load = SceneManager.LoadSceneAsync(_config.GameSceneName, LoadSceneMode.Single);
            if (load == null)
            {
                GameLog.Error(LogCategory.Core, $"Scene '{_config.GameSceneName}' is not in Build Settings.", this);
                return;
            }

            // Static on purpose: this object is destroyed with the Boot scene before the callback runs.
            load.completed += OnGameSceneLoaded;
        }

        private static void OnGameSceneLoaded(AsyncOperation load)
        {
            GameManager.Instance.TryTransition(GameState.Menu);
        }

        private static void RegisterServices()
        {
            var save = new JsonFileSaveService(Application.persistentDataPath, new SaveMigrator());
            save.Load();

            ServiceLocator.Register<ISaveService>(save);
            ServiceLocator.Register<IAudioService>(new NullAudioService());
            ServiceLocator.Register<IHapticsService>(new NullHapticsService());
        }

        private void ApplyFrameRate()
        {
            // targetFrameRate is ignored while vSync is on.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _config.TargetFrameRate;
        }
    }
}
