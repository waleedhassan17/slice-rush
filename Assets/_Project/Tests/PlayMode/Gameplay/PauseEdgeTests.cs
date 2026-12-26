using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// The edges of the pause that a player meets on a phone: a pause in the middle of a swipe, a popup on screen when the
    /// pause comes, the app going to the background, and every odd order of Pause, Resume and Start.
    /// </summary>
    public sealed class PauseEdgeTests
    {
        private const float Spacing = 1.6f;
        private const float Reach = 4.5f;

        // How far above the apples' centres the swipe goes, so these tests are not about Clean Cuts.
        private const float OffCentre = 0.3f;

        private GameSceneDriver _g;
        private readonly List<ChainCompleted> _chains = new List<ChainCompleted>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _g = new GameSceneDriver();
            yield return _g.Load();
            _chains.Clear();
            EventBus.Subscribe<ChainCompleted>(OnChain);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<ChainCompleted>(OnChain);
            _g.Dispose();
        }

        private void OnChain(ChainCompleted chain)
        {
            _chains.Add(chain);
        }

        private void LineUp(int count, float y)
        {
            float first = -Spacing * (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                _g.LaunchStationary(new Vector2(first + (i * Spacing), y));
            }
        }

        private static void BackgroundTheApp(MonoBehaviour target, bool paused)
        {
            // What Unity does when the app goes to the background (true) or comes back (false).
            target.SendMessage("OnApplicationPause", paused, SendMessageOptions.RequireReceiver);
        }

        [UnityTest]
        public IEnumerator AChainThatIsOpenWhenThePauseComesIsClosedAfterTheResumeAndItsPopupIsShown()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            LineUp(3, 1f);

            // The finger goes through all three and then rests on the glass, so the swipe is still going when the game is paused.
            float y = 1f + OffCentre;
            _g.SwipePath(new Vector2(-Reach, y), (new Vector2(2.6f, y), 0.25), (new Vector2(2.6f, y), 1.5));
            for (int frame = 0; frame < 120 && _g.Run.FruitsSliced < 3; frame++)
            {
                yield return _g.Frame();
            }

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(3), "All three were cut before the pause.");
            Assert.That(_chains, Is.Empty, "The chain is still open: the swipe goes on and the cuts were a moment ago.");

            _g.Run.Pause();
            yield return _g.Seconds(1f);
            Assert.That(_chains, Is.Empty, "A paused game does not close a chain behind the pause card.");
            Assert.That(_g.Popups.ShownCount, Is.EqualTo(3), "Only the three cuts' points have been shown, no chain word yet.");

            _g.Run.Resume();
            bool shown = false;
            for (int frame = 0; frame < 10; frame++)
            {
                yield return _g.Frame();
                foreach (Popup popup in _g.Popups.Active)
                {
                    shown |= popup.Text == "SLICE CHAIN x3 +3";
                }
            }

            Assert.That(_chains, Has.Count.EqualTo(1), "It is reported once, after the resume.");
            Assert.That(_chains[0].Count, Is.EqualTo(3));
            Assert.That(shown, Is.True, "And its popup is shown, since the run is going again.");
        }

        [UnityTest]
        public IEnumerator PopupsWaitWhileThePauseIsUpAndCarryOnAfter()
        {
            _g.ShowEffects();
            _g.StartQuietRun();
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1f + OffCentre), new Vector2(1.2f, 1f + OffCentre), 0.1);
            yield return _g.PlayScript();

            Assert.That(_g.Popups.Active, Is.Not.Empty, "The cut's points are on screen.");
            Popup popup = _g.Popups.Active[0];
            float age = popup.Age;
            float rise = popup.CurrentRise;

            _g.Run.Pause();
            yield return _g.Seconds(0.6f);
            Assert.That(_g.Popups.Active, Does.Contain(popup), "It is not given back while the game is paused.");
            Assert.That(popup.Age, Is.EqualTo(age).Within(1e-5f), "It does not age.");
            Assert.That(popup.CurrentRise, Is.EqualTo(rise).Within(1e-5f), "And does not rise over the pause card.");

            _g.Run.Resume();
            yield return _g.Seconds(0.1f);
            Assert.That(popup.Age, Is.GreaterThan(age), "It carries on after the resume.");
        }

        [UnityTest]
        public IEnumerator TheAppGoingToTheBackgroundPausesARunThatIsGoingAndComingBackDoesNotResumeIt()
        {
            _g.StartQuietRun();
            yield return _g.Frame();

            BackgroundTheApp(_g.Run, true);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Paused));
            Assert.That(_g.Clock.Scale, Is.Zero, "Nothing moves while the player is away.");
            Assert.That(_g.Blade.enabled, Is.False);

            BackgroundTheApp(_g.Run, true);
            Assert.That(_g.Clock.Scale, Is.Zero, "Going to the background twice changes nothing.");

            BackgroundTheApp(_g.Run, false);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Paused), "Coming back leaves the pause card up: resuming is the player's choice.");

            _g.Run.Resume();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f), "A pause forced twice still gives back the speed it had.");
            Assert.That(_g.Blade.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator TheAppGoingToTheBackgroundDoesNothingWhenNoRunIsGoing()
        {
            // Idle: no run has started.
            BackgroundTheApp(_g.Run, true);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f));

            // Ended: the game over card is up.
            _g.StartQuietRun();
            yield return _g.Frame();
            _g.Run.EndRun(RunEndCause.Quit);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            BackgroundTheApp(_g.Run, true);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended), "A finished run is not turned into a paused one.");
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator PausingAndResumingTwiceInARowIsTheSameAsOnce()
        {
            _g.StartQuietRun();
            yield return _g.Frame();

            _g.Run.Pause();
            _g.Run.Pause();
            Assert.That(_g.Clock.Scale, Is.Zero);
            _g.Run.Resume();
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f), "The second Pause did not save the stopped speed as the one to come back to.");
            _g.Run.Resume();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator StartingANewRunWhilePausedLeavesNothingFrozen()
        {
            _g.StartQuietRun();
            yield return _g.Frame();
            _g.Run.Pause();
            yield return _g.Frame();

            _g.StartQuietRun();
            yield return _g.Frame();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f), "Time runs.");
            Assert.That(_g.Blade.enabled, Is.True, "So does the blade.");
        }

        [UnityTest]
        public IEnumerator ACutAfterAPauseAndResumeStillScores()
        {
            _g.StartQuietRun();
            yield return _g.Frame();
            _g.Run.Pause();
            yield return _g.Seconds(0.3f);
            _g.Run.Resume();
            yield return _g.Frame();

            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1f + OffCentre), new Vector2(1.2f, 1f + OffCentre), 0.1);
            yield return _g.PlayScript();

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(1));
            Assert.That(_g.Score.Total, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PausingWhileTheRunIsEndingOrEndedDoesNothing()
        {
            _g.StartQuietRun();
            yield return _g.Frame();
            _g.Run.EndRun(RunEndCause.Bomb);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending));

            _g.Run.Pause();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending), "The ending plays out; it cannot be paused.");

            _g.Run.Resume();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending), "And a resume with nothing paused changes nothing.");
        }
    }
}
