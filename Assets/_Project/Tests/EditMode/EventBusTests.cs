using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SliceRush.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SliceRush.Tests.EditMode
{
    public sealed class EventBusTests
    {
        private struct Ping
        {
            public int Value;
        }

        private struct Other
        {
        }

        private struct NeverUsed
        {
        }

        private readonly List<string> _calls = new List<string>();
        private int _sum;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _calls.Clear();
            _sum = 0;
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        [Test]
        public void SubscriberReceivesTheEvent()
        {
            EventBus.Subscribe<Ping>(AddToSum);
            EventBus.Publish(new Ping { Value = 7 });
            Assert.That(_sum, Is.EqualTo(7));
        }

        [Test]
        public void EveryHandlerRunsInSubscriptionOrder()
        {
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Subscribe<Ping>(HandlerB);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "A", "B" }));
        }

        [Test]
        public void OtherEventTypesAreNotDelivered()
        {
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Publish(new Other());
            Assert.That(_calls, Is.Empty);
        }

        [Test]
        public void UnsubscribedHandlerIsNotCalled()
        {
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Subscribe<Ping>(HandlerB);
            EventBus.Unsubscribe<Ping>(HandlerA);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "B" }));
        }

        [Test]
        public void UnsubscribingAnUnknownHandlerDoesNothing()
        {
            Assert.DoesNotThrow(() => EventBus.Unsubscribe<Ping>(HandlerA));
        }

        [Test]
        public void SubscribingTwiceDeliversOnce()
        {
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void PublishingWithNoSubscribersIsSafe()
        {
            Assert.DoesNotThrow(() => EventBus.Publish(new NeverUsed()));
        }

        [Test]
        public void HandlerCanUnsubscribeItselfDuringDispatch()
        {
            void Once(Ping ping)
            {
                _calls.Add("once");
                EventBus.Unsubscribe<Ping>(Once);
            }

            EventBus.Subscribe<Ping>(Once);
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Publish(new Ping());
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "once", "A", "A" }));
        }

        [Test]
        public void HandlerRemovedByAnEarlierOneIsSkipped()
        {
            void RemovesA(Ping ping) => EventBus.Unsubscribe<Ping>(HandlerA);

            EventBus.Subscribe<Ping>(RemovesA);
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Subscribe<Ping>(HandlerB);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "B" }));
        }

        [Test]
        public void HandlerAddedDuringDispatchRunsFromTheNextPublish()
        {
            void AddsA(Ping ping) => EventBus.Subscribe<Ping>(HandlerA);

            EventBus.Subscribe<Ping>(AddsA);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.Empty);

            EventBus.Unsubscribe<Ping>(AddsA);
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void NestedPublishWithUnsubscribeDeliversEachEventOnce()
        {
            void Nests(Ping ping)
            {
                _calls.Add("nest" + ping.Value);
                if (ping.Value == 0)
                {
                    EventBus.Publish(new Ping { Value = 1 });
                    EventBus.Unsubscribe<Ping>(Nests);
                }
            }

            EventBus.Subscribe<Ping>(Nests);
            EventBus.Subscribe<Ping>(HandlerA);
            EventBus.Publish(new Ping());
            EventBus.Publish(new Ping { Value = 2 });
            Assert.That(_calls, Is.EqualTo(new[] { "nest0", "nest1", "A", "A", "A" }));
        }

        [Test]
        public void ThrowingHandlerDoesNotStopTheOthers()
        {
            void Throws(Ping ping) => throw new InvalidOperationException("broken handler");

            EventBus.Subscribe<Ping>(Throws);
            EventBus.Subscribe<Ping>(HandlerA);
            LogAssert.Expect(LogType.Exception, new Regex("broken handler"));
            EventBus.Publish(new Ping());
            Assert.That(_calls, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void MoreHandlersThanTheStartingCapacityAllRun()
        {
            const int handlerCount = 50;
            for (int i = 0; i < handlerCount; i++)
            {
                int amount = i;
                EventBus.Subscribe<Ping>(_ => _sum += amount);
            }

            EventBus.Publish(new Ping());
            Assert.That(_sum, Is.EqualTo(handlerCount * (handlerCount - 1) / 2));
        }

        [Test]
        public void PublishDoesNotAllocate()
        {
            EventBus.Subscribe<Ping>(AddToSum);
            EventBus.Publish(new Ping());
            Assert.That(() => EventBus.Publish(new Ping { Value = 1 }), Is.Not.AllocatingGCMemory());
        }

        private void AddToSum(Ping ping) => _sum += ping.Value;

        private void HandlerA(Ping ping) => _calls.Add("A");

        private void HandlerB(Ping ping) => _calls.Add("B");
    }
}
