using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SliceRush.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SliceRush.Tests.EditMode
{
    public sealed class GameManagerTests
    {
        // Written out again here on purpose, so an accidental edit of the real table fails a test.
        [NoAutoStaticsCleanup]
        private static readonly HashSet<(GameState, GameState)> Legal = new HashSet<(GameState, GameState)>
        {
            (GameState.Boot, GameState.Menu),
            (GameState.Menu, GameState.Playing),
            (GameState.Playing, GameState.Paused),
            (GameState.Playing, GameState.GameOver),
            (GameState.Paused, GameState.Playing),
            (GameState.Paused, GameState.Menu),
            (GameState.GameOver, GameState.Playing),
            (GameState.GameOver, GameState.Menu)
        };

        private GameManager _manager;

        private static IEnumerable<TestCaseData> AllPairs()
        {
            foreach (GameState from in Enum.GetValues(typeof(GameState)))
            {
                foreach (GameState to in Enum.GetValues(typeof(GameState)))
                {
                    yield return new TestCaseData(from, to);
                }
            }
        }

        [SetUp]
        public void SetUp()
        {
            _manager = new GameObject("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_manager.gameObject);
        }

        [Test]
        public void StartsInBoot()
        {
            Assert.That(_manager.State, Is.EqualTo(GameState.Boot));
        }

        [TestCaseSource(nameof(AllPairs))]
        public void OnlyLegalTransitionsAreAccepted(GameState from, GameState to)
        {
            DriveTo(from);
            var raised = new List<(GameState, GameState)>();
            _manager.OnStateChanged += (a, b) => raised.Add((a, b));

            if (Legal.Contains((from, to)))
            {
                Assert.That(_manager.TryTransition(to), Is.True);
                Assert.That(_manager.State, Is.EqualTo(to));
                Assert.That(raised, Is.EqualTo(new[] { (from, to) }));
            }
            else
            {
                LogAssert.Expect(LogType.Error, new Regex($"Illegal state transition {from} -> {to}"));
                Assert.That(_manager.TryTransition(to), Is.False);
                Assert.That(_manager.State, Is.EqualTo(from));
                Assert.That(raised, Is.Empty);
            }
        }

        [Test]
        public void RemovedListenerIsNotCalled()
        {
            int calls = 0;
            void Listener(GameState from, GameState to) => calls++;

            _manager.OnStateChanged += Listener;
            _manager.TryTransition(GameState.Menu);
            _manager.OnStateChanged -= Listener;
            _manager.TryTransition(GameState.Playing);

            Assert.That(calls, Is.EqualTo(1));
        }

        private void DriveTo(GameState target)
        {
            GameState[] path = target switch
            {
                GameState.Boot => Array.Empty<GameState>(),
                GameState.Menu => new[] { GameState.Menu },
                GameState.Playing => new[] { GameState.Menu, GameState.Playing },
                GameState.Paused => new[] { GameState.Menu, GameState.Playing, GameState.Paused },
                GameState.GameOver => new[] { GameState.Menu, GameState.Playing, GameState.GameOver },
                _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Add a path for the new state.")
            };

            foreach (GameState step in path)
            {
                Assert.That(_manager.TryTransition(step), Is.True, $"Could not reach {target}");
            }
        }
    }
}
