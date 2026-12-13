using System.Collections;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using SliceRush.Services;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    public sealed class BootTests
    {
        private const float TimeoutSeconds = 20f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (GameManager.Instance != null)
            {
                Object.Destroy(GameManager.Instance.gameObject);
            }

            ServiceLocator.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootLoadsTheGameSceneAndReachesMenu()
        {
            yield return BootAndWaitForMenu();

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Menu));
            Assert.That(Application.targetFrameRate, Is.EqualTo(60));
        }

        [UnityTest]
        public IEnumerator BootRegistersEveryService()
        {
            yield return BootAndWaitForMenu();

            Assert.That(ServiceLocator.TryGet(out ISaveService save), Is.True);
            Assert.That(save.Current, Is.Not.Null);
            Assert.That(ServiceLocator.TryGet(out IAudioService _), Is.True);
            Assert.That(ServiceLocator.TryGet(out IHapticsService _), Is.True);
        }

        [UnityTest]
        public IEnumerator GameSceneCameraReportsItsBounds()
        {
            yield return BootAndWaitForMenu();

            CameraBounds bounds = Camera.main.GetComponent<CameraBounds>();
            Assert.That(bounds.Visible.height, Is.EqualTo(7.2794f).Within(0.001f));
            Assert.That(bounds.Visible.width, Is.EqualTo(bounds.Visible.height * Camera.main.aspect).Within(0.001f));
            Assert.That(bounds.Safe.width, Is.LessThanOrEqualTo(bounds.Visible.width + 0.001f));
        }

        private static IEnumerator BootAndWaitForMenu()
        {
            SceneManager.LoadScene("Boot");
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (GameManager.Instance == null || GameManager.Instance.State != GameState.Menu)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The game never reached the Menu state.");
                yield return null;
            }
        }
    }
}
