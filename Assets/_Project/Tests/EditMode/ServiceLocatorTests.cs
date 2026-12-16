using System;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Services;

namespace SliceRush.Tests.EditMode
{
    public sealed class ServiceLocatorTests
    {
        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
        }

        [Test]
        public void RegisteredServiceIsFoundByItsInterface()
        {
            var audio = new NullAudioService();
            ServiceLocator.Register<IAudioService>(audio);
            Assert.That(ServiceLocator.Get<IAudioService>(), Is.SameAs(audio));
        }

        [Test]
        public void LaterRegistrationReplacesTheEarlierOne()
        {
            var second = new NullAudioService();
            ServiceLocator.Register<IAudioService>(new NullAudioService());
            ServiceLocator.Register<IAudioService>(second);
            Assert.That(ServiceLocator.Get<IAudioService>(), Is.SameAs(second));
        }

        [Test]
        public void MissingServiceThrowsOnGetAndReturnsFalseOnTryGet()
        {
            Assert.Throws<InvalidOperationException>(() => ServiceLocator.Get<IHapticsService>());
            Assert.That(ServiceLocator.TryGet(out IHapticsService service), Is.False);
            Assert.That(service, Is.Null);
        }

        [Test]
        public void NullServiceIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => ServiceLocator.Register<IAudioService>(null));
        }

        [Test]
        public void UnregisterRemovesTheServiceOnlyIfItIsTheRegisteredOne()
        {
            var first = new NullAudioService();
            var second = new NullAudioService();
            ServiceLocator.Register<IAudioService>(first);
            ServiceLocator.Register<IAudioService>(second);

            Assert.That(ServiceLocator.Unregister<IAudioService>(first), Is.False, "An old service must not remove its replacement.");
            Assert.That(ServiceLocator.Get<IAudioService>(), Is.SameAs(second));

            Assert.That(ServiceLocator.Unregister<IAudioService>(second), Is.True);
            Assert.That(ServiceLocator.TryGet(out IAudioService _), Is.False);
            Assert.That(ServiceLocator.Unregister<IAudioService>(second), Is.False);
        }
    }
}
