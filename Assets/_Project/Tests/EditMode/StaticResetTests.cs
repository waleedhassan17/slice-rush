using System.Collections;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Services;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;

namespace SliceRush.Tests.EditMode
{
    /// <summary>
    /// Unity 6.7 keeps static values when Play mode starts. These checks make sure nothing is
    /// carried over from one Play session to the next.
    /// </summary>
    public sealed class StaticResetTests
    {
        private struct Ping
        {
        }

        private int _calls;

        [UnityTest]
        public IEnumerator EnteringPlayModeClearsSubscribersAndServices()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EventBus.Subscribe<Ping>(Count);
            ServiceLocator.Register<IAudioService>(new NullAudioService());
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(1), "The subscription should work before Play mode.");

            yield return new EnterPlayMode(false);

            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(1), "An old subscriber was still called.");
            Assert.That(ServiceLocator.TryGet(out IAudioService _), Is.False, "An old service was still registered.");

            // A channel that was emptied must still accept new subscribers.
            EventBus.Subscribe<Ping>(Count);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(2));
            EventBus.Unsubscribe<Ping>(Count);

            yield return new ExitPlayMode();
        }

        private void Count(Ping ping) => _calls++;
    }
}
