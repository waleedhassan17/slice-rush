using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using SliceRush.Services;
using SliceRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// The user interface in the Game scene with a game manager and a save file in a temporary folder: which panel is
    /// up, what the score does, what the game over screen shows, and the whole loop from the menu back to the menu.
    /// </summary>
    public sealed class UiFlowTests
    {
        private GameSceneDriver _g;
        private string _folder;
        private JsonFileSaveService _save;
        private GameObject _managerObject;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "slicerush-ui-" + Guid.NewGuid().ToString("N"));
            _save = new JsonFileSaveService(_folder, new SaveMigrator());
            _save.Load();
            ServiceLocator.Register<ISaveService>(_save);

            _managerObject = new GameObject("TestGameManager");
            _managerObject.AddComponent<GameManager>();
            GameManager.Instance.TryTransition(GameState.Menu);

            _g = new GameSceneDriver();
            yield return _g.Load();
            _g.ShowUi();
            yield return _g.Frame();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _g.Dispose();
            if (GameManager.Instance != null)
            {
                UnityEngine.Object.Destroy(GameManager.Instance.gameObject);
            }

            ServiceLocator.Clear();
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }

            // The next test makes its own game manager. This one must be gone first, or the new one destroys itself.
            yield return null;
        }

        private int PanelsUp()
        {
            return new[] { _g.Menu.gameObject, _g.Hud.gameObject, _g.GameOver.gameObject, _g.Pause.gameObject }.Count(panel => panel.activeInHierarchy);
        }

        private void AssertOnly(UiPanel panel)
        {
            Assert.That(_g.Router.Current, Is.EqualTo(panel));
            Assert.That(PanelsUp(), Is.EqualTo(panel == UiPanel.None ? 0 : 1), "Exactly one panel is up.");
            Assert.That(_g.Menu.gameObject.activeSelf, Is.EqualTo(panel == UiPanel.MainMenu));
            Assert.That(_g.Hud.gameObject.activeSelf, Is.EqualTo(panel == UiPanel.Hud));
            Assert.That(_g.GameOver.gameObject.activeSelf, Is.EqualTo(panel == UiPanel.GameOver));
            Assert.That(_g.Pause.gameObject.activeSelf, Is.EqualTo(panel == UiPanel.Pause));
        }

        // Two apples cut by one swipe, well away from the buttons in the corners.
        // The swipe passes a little above the apples' centres: still well inside an apple, but not a Clean Cut, so each
        // apple is worth exactly its base point and these tests of the screens do not depend on the scoring depth.
        private IEnumerator CutTwoApples(float y = 1f)
        {
            _g.LaunchStationary(new Vector2(-2f, y));
            _g.LaunchStationary(new Vector2(2f, y));
            _g.SwipeThrough(new Vector2(0f, y + 0.3f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();
        }

        // Two apples at y = 1 and a swipe through the middle at the given height. The play area is then given two
        // seconds to clear itself: halves and juice leave on their own, as in the game, and uncut fruit are taken away.
        private IEnumerator Round(float swipeY)
        {
            _g.LaunchStationary(new Vector2(-2f, 1f));
            _g.LaunchStationary(new Vector2(2f, 1f));
            _g.SwipeThrough(new Vector2(0f, swipeY), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();
            _g.Spawner.ClearAll();
            for (int f = 0; f < 120; f++)
            {
                yield return _g.Frame();
            }
        }

        [UnityTest]
        public IEnumerator TheFullLoopMenuPlayTenFruitBombGameOverRetryAndBack()
        {
            // Menu.
            AssertOnly(UiPanel.MainMenu);
            Assert.That(_g.Menu.ShownBest, Is.Zero, "No best score yet.");
            Assert.That(_g.Menu.PlayButton.interactable, Is.True);

            // Play.
            _g.Menu.Play();
            yield return _g.Frame();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            AssertOnly(UiPanel.Hud);
            Assert.That(_g.Hud.ShownScore, Is.Zero);
            _g.Spawner.StopSpawning();

            // Slice ten fruit with real swipes.
            for (int round = 0; round < 5; round++)
            {
                yield return CutTwoApples();
                yield return _g.Seconds(0.15f);
            }

            Assert.That(_g.Run.FruitsSliced, Is.EqualTo(10));
            Assert.That(_g.Score.Total, Is.EqualTo(10), "Ten apples, one point each.");
            Assert.That(_g.Hud.ShownScore, Is.EqualTo(10), "The HUD shows the score.");

            // A bomb that ends it: Freshness 100 -> 32, so the bomb's 45 is fatal.
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Medium);
            var bombAt = new Vector2(0f, 1f);
            _g.LaunchBomb(bombAt);
            _g.SwipeThrough(bombAt, Vector2.right, 2f, 0.1);
            yield return _g.PlayScript();
            float deadline = Time.time + 8f;
            while (_g.Run.State != RunState.Ended && Time.time < deadline)
            {
                yield return _g.Frame();
            }

            // Game over.
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.GameOver));
            yield return _g.Frame();
            AssertOnly(UiPanel.GameOver);
            Assert.That(_g.GameOver.Result.Score, Is.EqualTo(10), "The game over screen has the right score.");
            Assert.That(_g.GameOver.Result.Cause, Is.EqualTo(RunEndCause.Bomb));
            Assert.That(_g.GameOver.Result.IsNewBest, Is.True, "The first score is the best so far.");
            Assert.That(_save.Current.GetBestScore(GameMode.Survival), Is.EqualTo(10), "The best score is in the save file.");

            yield return _g.Seconds(1.5f);
            Assert.That(_g.GameOver.CountFinished, Is.True);
            Assert.That(_g.GameOver.ShownScore, Is.EqualTo(10), "The score counted up to the final score.");
            Assert.That(_g.GameOver.BadgeVisible, Is.True, "NEW BEST.");
            Assert.That(_g.GameOver.RetryButton.interactable, Is.True);
            Assert.That(_g.GameOver.CardAlpha, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(_g.GameOver.CardScale, Is.EqualTo(1f).Within(1e-3f));
            string text = string.Join("|", _g.GameOver.GetComponentsInChildren<TMP_Text>(true).Select(label => label.text));
            Assert.That(text, Does.Contain("Fruit sliced  10"));

            // Retry: everything is back to a fresh run.
            _g.GameOver.Retry();
            yield return _g.Frame();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            AssertOnly(UiPanel.Hud);
            Assert.That(_g.Score.Total, Is.Zero, "Retry resets the score.");
            Assert.That(_g.Hud.ShownScore, Is.Zero);
            Assert.That(_g.Freshness.Value, Is.EqualTo(100f), "Retry refills Freshness.");
            Assert.That(_g.Freshness.DisplayedNumber, Is.EqualTo(100));
            Assert.That(_g.Run.FruitsSliced, Is.Zero);
            Assert.That(_g.Pools.TotalActive, Is.LessThanOrEqualTo(1), "The play area is empty (the spawner may have launched one).");
            Assert.That(_g.Hud.ShownBest, Is.EqualTo(10));

            // A worse run is not a new best.
            _g.Spawner.StopSpawning();
            _g.Run.EndRun(RunEndCause.Quit);
            yield return _g.Frame();
            AssertOnly(UiPanel.GameOver);
            Assert.That(_g.GameOver.Result.Score, Is.Zero);
            Assert.That(_g.GameOver.Result.IsNewBest, Is.False);
            Assert.That(_g.GameOver.Result.Best, Is.EqualTo(10));
            yield return _g.Seconds(1.2f);
            Assert.That(_g.GameOver.BadgeVisible, Is.False);

            // Menu.
            _g.GameOver.ReturnToMenu();
            yield return _g.Frame();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Menu));
            AssertOnly(UiPanel.MainMenu);
            Assert.That(_g.Menu.ShownBest, Is.EqualTo(10), "The menu shows the best score.");
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));
        }

        [UnityTest]
        public IEnumerator ExactlyOnePanelIsUpInEveryState()
        {
            AssertOnly(UiPanel.MainMenu);

            _g.Run.StartRun();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            AssertOnly(UiPanel.Hud);

            _g.Run.Pause();
            yield return _g.Frame();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Paused));
            AssertOnly(UiPanel.Pause);

            _g.Run.Resume();
            yield return _g.Frame();
            AssertOnly(UiPanel.Hud);

            _g.Run.EndRun(RunEndCause.Quit);
            yield return _g.Frame();
            AssertOnly(UiPanel.GameOver);

            _g.GameOver.ReturnToMenu();
            yield return _g.Frame();
            AssertOnly(UiPanel.MainMenu);
        }

        [UnityTest]
        public IEnumerator TheBackButtonDoesWhatTheScreenAsksFor()
        {
            bool quit = false;
            _g.Router.QuitRequested += () => quit = true;

            Assert.That(_g.Router.HandleBack(), Is.EqualTo(BackAction.QuitApp));
            Assert.That(quit, Is.True, "Back in the menu leaves the app.");

            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            Assert.That(_g.Router.HandleBack(), Is.EqualTo(BackAction.Pause), "Back during play pauses: it never loses a run.");
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Paused));
            yield return _g.Frame();
            AssertOnly(UiPanel.Pause);

            Assert.That(_g.Router.HandleBack(), Is.EqualTo(BackAction.Resume));
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            yield return _g.Frame();
            AssertOnly(UiPanel.Hud);

            _g.Run.EndRun(RunEndCause.Quit);
            yield return _g.Frame();
            Assert.That(_g.Router.HandleBack(), Is.EqualTo(BackAction.ReturnToMenu));
            yield return _g.Frame();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Menu));
            AssertOnly(UiPanel.MainMenu);
        }

        [UnityTest]
        public IEnumerator NothingCountsOutsideARun()
        {
            // In the menu a cut fruit is worth nothing.
            yield return CutTwoApples();
            Assert.That(_g.Run.FruitsSliced, Is.Zero);
            Assert.That(_g.Score.Total, Is.Zero, "No score in the menu.");

            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            yield return CutTwoApples();
            Assert.That(_g.Score.Total, Is.EqualTo(2));

            _g.Run.EndRun(RunEndCause.Quit);
            yield return _g.Frame();
            yield return CutTwoApples();
            Assert.That(_g.Score.Total, Is.EqualTo(2), "No score after the run is over.");
            Assert.That(_g.GameOver.Result.Score, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TheScorePunchesAndSettles()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            Assert.That(_g.Hud.ScoreScale, Is.EqualTo(1f));

            yield return CutTwoApples();
            float biggest = 1f;
            for (int frame = 0; frame < 6; frame++)
            {
                biggest = Mathf.Max(biggest, _g.Hud.ScoreScale);
                yield return _g.Frame();
            }

            Assert.That(biggest, Is.GreaterThan(1.05f), "The score swells when it grows.");

            yield return _g.Seconds(0.6f);
            Assert.That(_g.Hud.ScoreScale, Is.EqualTo(1f).Within(1e-3f), "And settles back to its size.");
        }

        [UnityTest]
        public IEnumerator TheLeafWiltsAsFreshnessDrainsAndStandsUpAgain()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            Assert.That(_g.Leaf.FillFraction, Is.EqualTo(1f));
            Assert.That(_g.Leaf.DroopDegrees, Is.Zero.Within(1e-3f));
            Color fresh = _g.Leaf.LeafColor;

            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            yield return _g.Frame();
            Assert.That(_g.Leaf.FillFraction, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(_g.Leaf.DroopDegrees, Is.GreaterThan(10f), "It leans.");
            Assert.That(_g.Leaf.LeafColor, Is.Not.EqualTo(fresh), "It dries.");
            Assert.That(_g.Leaf.Number, Is.EqualTo(50));

            _g.Run.StartRun();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            Assert.That(_g.Leaf.FillFraction, Is.EqualTo(1f));
            Assert.That(_g.Leaf.DroopDegrees, Is.Zero.Within(1e-3f), "A new run starts with a full, upright leaf.");
            Assert.That(_g.Leaf.Scale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator AGameOverWithoutANewBestShowsTheBestInstead()
        {
            _save.Current.SetBestScore(GameMode.Survival, 50);
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            yield return CutTwoApples();
            _g.Run.EndRun(RunEndCause.Quit);
            yield return _g.Frame();

            Assert.That(_g.GameOver.Result.Score, Is.EqualTo(2));
            Assert.That(_g.GameOver.Result.IsNewBest, Is.False);
            yield return _g.Seconds(1.5f);
            Assert.That(_g.GameOver.BadgeVisible, Is.False);
            string text = string.Join("|", _g.GameOver.GetComponentsInChildren<TMP_Text>(true).Select(label => label.text));
            Assert.That(text, Does.Contain("BEST 50"));
            Assert.That(_save.Current.GetBestScore(GameMode.Survival), Is.EqualTo(50));
        }

        [UnityTest]
        public IEnumerator ScoringTheHudAndTheRouterAllocateNothingWhileTheTextsAreHidden()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();

            // TextMeshPro makes a little garbage each time a text changes (a Known issue in PROGRESS.md). That is once per
            // score change, not per frame, and it is not the code under test, so the texts are hidden here.
            foreach (TMP_Text label in _g.Hud.GetComponentsInChildren<TMP_Text>(true))
            {
                label.gameObject.SetActive(false);
            }

            // Warm up with the same rounds that are measured: the first cuts make the event channels, the tween pool and
            // grow the pool of halves to what two cuts at a time need.
            for (int i = 0; i < 6; i++)
            {
                yield return Round(1f);
            }

            // The test's own coroutines make a little garbage, so the same rounds are run twice: once with swipes that
            // cut nothing, and once with swipes that score. Scoring may not add a single allocation to the first.
            var baseline = new AllocationMeter();
            var scoring = new AllocationMeter();
            var probes = new GameObject("Probes");
            AllocationProbeStart first = probes.AddComponent<AllocationProbeStart>();
            AllocationProbeEnd last = probes.AddComponent<AllocationProbeEnd>();
            int scoreBefore = _g.Score.Total;
            int fruitBefore = _g.Score.Breakdown.Fruit;
            int halves = _g.Detector.Halves.GrowCount;
            int juice = _g.Juice.Pool.GrowCount;

            foreach (bool cut in new[] { false, true })
            {
                AllocationMeter meter = cut ? scoring : baseline;
                first.Meter = meter;
                last.Meter = meter;
                for (int round = 0; round < 4; round++)
                {
                    // The swipe passes through the fruit at y = 1, or well below them.
                    yield return Round(cut ? 1f : -2f);
                }
            }

            first.Meter = null;
            last.Meter = null;
            UnityEngine.Object.Destroy(probes);

            Assert.That(_g.Detector.Halves.GrowCount, Is.EqualTo(halves), "The halves' pool had to make more halves while cutting.");
            Assert.That(_g.Juice.Pool.GrowCount, Is.EqualTo(juice), "The juice pool had to make more bursts while cutting.");
            Assert.That(scoring.Measurements, Is.GreaterThan(150));
            Assert.That(
                _g.Score.Breakdown.Fruit - fruitBefore, Is.EqualTo(8),
                "The score did change while it was measured: eight apples, with Clean Cuts, PERFECT EDGEs and the streak.");
            Assert.That(_g.Score.Total - scoreBefore, Is.GreaterThan(8), "The depth bonuses paid on top of the base points.");
            Assert.That(
                scoring.Allocations, Is.LessThanOrEqualTo(baseline.Allocations),
                "Scoring, the score punch and the router allocate nothing: only the test's own coroutines do.");
        }

        [UnityTest]
        public IEnumerator TheStreakGaugeShowsTheMultiplierAndHowCloseTheNextStepIs()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            Assert.That(_g.Gauge.Visible, Is.True, "Survival has a streak, so the gauge is up.");
            Assert.That(_g.Gauge.Label, Is.EqualTo("x1"));
            Assert.That(_g.Gauge.Step, Is.Zero);

            _g.Score.Streak.Advance(7.5f);
            yield return _g.Frame();
            Assert.That(_g.Gauge.FillFraction, Is.EqualTo(0.5f).Within(0.02f), "Halfway to x1.5.");

            _g.Score.Streak.Advance(7.5f);
            yield return _g.Frame();
            Assert.That(_g.Gauge.Label, Is.EqualTo("x1.5"));
            Assert.That(_g.Gauge.Step, Is.EqualTo(1));
            Assert.That(_g.Gauge.FillFraction, Is.Zero.Within(0.02f), "The next step is a full 15 seconds away again.");
            Color first = _g.Gauge.FillColor;

            _g.Score.Streak.Advance(45f);
            yield return _g.Frame();
            Assert.That(_g.Gauge.Label, Is.EqualTo("x2.5"));
            Assert.That(_g.Gauge.FillFraction, Is.EqualTo(1f), "At the top the leaf stays full.");
            Assert.That(_g.Gauge.FillColor, Is.Not.EqualTo(first), "And it has gone from green to gold.");

            _g.Score.Streak.Penalise(StreakChangeReason.Miss);
            yield return _g.Frame();
            Assert.That(_g.Gauge.Label, Is.EqualTo("x2"), "A miss drops one step.");

            _g.Score.Streak.SetEnabled(false);
            yield return _g.Frame();
            Assert.That(_g.Gauge.Visible, Is.False, "A mode with no streak shows no gauge.");
            _g.Score.Streak.SetEnabled(true);
            yield return _g.Frame();
            Assert.That(_g.Gauge.Visible, Is.True, "And it comes back.");
        }

        [UnityTest]
        public IEnumerator TheGameOverCardShowsWhereTheScoreCameFromAndItAddsUp()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();

            // Three apples through their centres in one swipe: 3 base, 3 Clean Cuts and a PERFECT EDGE (9 + 15), a chain of 3 (+3).
            _g.LaunchStationary(new Vector2(-1.6f, 1f));
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.LaunchStationary(new Vector2(1.6f, 1f));
            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();
            yield return _g.Seconds(0.5f);

            // Then one apple at x1.5, cut off the centre: 1 base, and 1 more from the multiplier.
            _g.Score.Streak.Advance(15f);
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.Swipe(new Vector2(-1.2f, 1.3f), new Vector2(1.2f, 1.3f), 0.15);
            yield return _g.PlayScript();

            _g.Run.EndRun(RunEndCause.Quit);
            yield return _g.Frame();
            AssertOnly(UiPanel.GameOver);

            RunResult result = _g.GameOver.Result;
            Assert.That(result.Score, Is.EqualTo(32));
            Assert.That(
                (result.Breakdown.Fruit, result.Breakdown.Chains, result.Breakdown.CleanCuts, result.Breakdown.MultiplierBonus),
                Is.EqualTo((4, 3, 24, 1)));

            yield return _g.Seconds(1.5f);
            string[] labels = _g.GameOver.BreakdownLabels.Split('\n');
            string[] values = _g.GameOver.BreakdownValues.Split('\n');
            Assert.That(labels, Is.EqualTo(new[] { "Fruit", "Slice chains", "Clean cuts", "Streak bonus" }));
            Assert.That(values, Is.EqualTo(new[] { "4", "3", "24", "1" }));
            int sum = 0;
            foreach (string value in values)
            {
                sum += int.Parse(value);
            }

            Assert.That(sum, Is.EqualTo(result.Score), "The four lines on the card add up to the score on the card.");
            Assert.That(_g.GameOver.ShownScore, Is.EqualTo(32));
        }

        [UnityTest]
        public IEnumerator PausingFreezesTheFruitTheClockAndTheBladeAndResumingCarriesOn()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            Fruit fruit = _g.LaunchFruit(new Vector2(-3f, -1f), new Vector2(0f, 6f), 9f, "apple");
            _g.Score.Streak.Advance(7.5f);
            yield return _g.Seconds(0.1f);
            float seconds = _g.Run.RunSeconds;

            _g.Hud.PausePressed();
            yield return _g.Frame();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Paused));
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Paused));
            AssertOnly(UiPanel.Pause);
            Assert.That(_g.Clock.Scale, Is.Zero, "Gameplay time stands still.");

            // A swipe across the fruit while paused cuts nothing, and half a second of frames moves nothing.
            Vector3 where = fruit.transform.position;
            float progress = _g.Score.Streak.Progress;
            _g.Swipe(new Vector2(where.x - 1.5f, where.y), new Vector2(where.x + 1.5f, where.y), 0.15);
            yield return _g.Seconds(0.6f);
            Assert.That(fruit.transform.position, Is.EqualTo(where), "The fruit hangs where it was.");
            Assert.That(fruit.State, Is.EqualTo(FruitState.Flying));
            Assert.That(_g.Run.FruitsSliced, Is.Zero, "The blade is off.");
            Assert.That(_g.Run.RunSeconds, Is.EqualTo(seconds).Within(1e-4f), "Paused time is not run time.");
            Assert.That(_g.Score.Streak.Progress, Is.EqualTo(progress).Within(1e-4f), "And it does not count towards the streak.");

            _g.Pause.Resume();
            yield return _g.Frame();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            AssertOnly(UiPanel.Hud);
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f), "Gameplay goes on at the speed it had.");

            yield return _g.Seconds(0.2f);
            Assert.That(fruit.transform.position, Is.Not.EqualTo(where), "The fruit moves again.");
            Assert.That(_g.Run.RunSeconds, Is.GreaterThan(seconds));
        }

        [UnityTest]
        public IEnumerator TheMenuButtonOnThePauseScreenEndsTheRunAsAQuitAndLeavesNothingFrozen()
        {
            _g.Menu.Play();
            _g.Spawner.StopSpawning();
            yield return _g.Frame();
            _g.Hud.PausePressed();
            yield return _g.Frame();
            AssertOnly(UiPanel.Pause);

            _g.Pause.ReturnToMenu();
            yield return _g.Frame();
            AssertOnly(UiPanel.MainMenu);
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Menu));
            Assert.That(_g.Run.LastResult.Cause, Is.EqualTo(RunEndCause.Quit));
            Assert.That(_g.Clock.Scale, Is.EqualTo(1f), "Time runs again for the next run.");
            Assert.That(_g.Blade.enabled, Is.True, "So does the blade.");

            _g.Menu.Play();
            yield return _g.Frame();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running), "A new run starts normally after leaving from a pause.");
        }

        [UnityTest]
        public IEnumerator TheDebugOverlayStartsHiddenAndTogglesWithoutKeepingWatchWhenOff()
        {
            Assert.That(_g.Debug.IsVisible, Is.False);
            _g.Debug.Toggle();
            Assert.That(_g.Debug.IsVisible, Is.True);
            yield return _g.Seconds(0.5f);
            Assert.That(_g.Debug.Counter.FrameCount, Is.GreaterThan(10), "While it is up it measures frames.");
            Assert.That(_g.Debug.Counter.Fps, Is.EqualTo(60f).Within(1f), "Frames come every 1/60 s under the test's fixed rate.");

            _g.Debug.Toggle();
            Assert.That(_g.Debug.IsVisible, Is.False);
            int frames = _g.Debug.Counter.FrameCount;
            yield return _g.Seconds(0.2f);
            Assert.That(_g.Debug.Counter.FrameCount, Is.EqualTo(frames), "Hidden, it measures nothing.");
        }
    }
}

namespace SliceRush.Tests.PlayMode
{
    /// <summary>The real start-up: Boot loads the game, and the first thing on screen is the main menu.</summary>
    public sealed class UiBootTests
    {
        private const float TimeoutSeconds = 20f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            if (GameManager.Instance != null)
            {
                UnityEngine.Object.Destroy(GameManager.Instance.gameObject);
            }

            ServiceLocator.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BootEndsInTheMainMenuWithPlayReady()
        {
            Time.captureFramerate = 60;
            UnityEngine.SceneManagement.SceneManager.LoadScene("Boot");
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (GameManager.Instance == null || GameManager.Instance.State != GameState.Menu)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "The game never reached the Menu state.");
                yield return null;
            }

            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }

            var router = UnityEngine.Object.FindAnyObjectByType<UIRouter>();
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuPanel>(FindObjectsInactive.Include);
            var hud = UnityEngine.Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var gameOver = UnityEngine.Object.FindAnyObjectByType<GameOverPanel>(FindObjectsInactive.Include);
            Assert.That(router.Current, Is.EqualTo(UiPanel.MainMenu));
            Assert.That(menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(hud.gameObject.activeInHierarchy, Is.False);
            Assert.That(gameOver.gameObject.activeInHierarchy, Is.False);
            Assert.That(menu.PlayButton.interactable, Is.True);
            Assert.That(UnityEngine.Object.FindAnyObjectByType<RunController>().State, Is.EqualTo(RunState.Idle), "Nothing starts until Play is pressed.");
            Assert.That(UnityEngine.EventSystems.EventSystem.current, Is.Not.Null, "The buttons can be pressed.");

            menu.Play();
            yield return null;
            yield return null;
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            Assert.That(router.Current, Is.EqualTo(UiPanel.Hud));
            Assert.That(menu.gameObject.activeInHierarchy, Is.False);
        }
    }
}
