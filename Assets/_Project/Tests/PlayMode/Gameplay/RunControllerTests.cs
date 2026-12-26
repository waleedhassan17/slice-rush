using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// The life of a run in the real Game scene: start, play, reset and end, over and over, with nothing left behind and
    /// the scene never loaded again.
    /// </summary>
    public sealed class RunControllerTests
    {
        private const int Resets = 20;

        private GameSceneDriver _g;
        private readonly List<RunEnded> _ended = new List<RunEnded>();
        private readonly List<RunStarted> _started = new List<RunStarted>();
        private readonly List<RunReset> _resets = new List<RunReset>();
        private readonly List<FruitLaunched> _launched = new List<FruitLaunched>();
        private int _swipeId;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _g = new GameSceneDriver();
            yield return _g.Load();
            _ended.Clear();
            _started.Clear();
            _resets.Clear();
            _launched.Clear();
            _swipeId = 1000;
            EventBus.Subscribe<RunEnded>(OnEnded);
            EventBus.Subscribe<RunStarted>(OnStarted);
            EventBus.Subscribe<RunReset>(OnReset);
            EventBus.Subscribe<FruitLaunched>(OnLaunched);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EventBus.Unsubscribe<RunEnded>(OnEnded);
            EventBus.Unsubscribe<RunStarted>(OnStarted);
            EventBus.Unsubscribe<RunReset>(OnReset);
            EventBus.Unsubscribe<FruitLaunched>(OnLaunched);
            _g.Dispose();
            if (GameManager.Instance != null)
            {
                Object.Destroy(GameManager.Instance.gameObject);
            }

            ServiceLocator.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayingTwentySecondsAndResettingTwentyTimesLeavesNothingBehindAndNothingDrifts()
        {
            var marker = new GameObject("Marker");
            Scene scene = SceneManager.GetActiveScene();
            Camera camera = Camera.main;
            _g.Spawner.UseBombRules(new BombSpawnRules(0.25f, 5f, 30f));

            int settledObjects = -1;
            int settledPooled = -1;
            bool leftoverSeen = false;
            int bombsCut = 0;

            for (int run = 1; run <= Resets; run++)
            {
                _g.Detector.Reseed(7);
                _g.Splatters.Reseed(11);
                _g.Run.StartRun();
                Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
                _g.Clock.Scale = 4f;

                // Twenty seconds of play at four times speed. Blasts freeze the clock, so count the run's own seconds.
                int frames = 0;
                while (_g.Run.RunSeconds < 20f)
                {
                    yield return _g.Frame();
                    _g.Freshness.ResetFreshness();
                    bombsCut += BotCut();
                    Assert.That(++frames, Is.LessThan(1500), $"Run {run} never reached twenty seconds.");
                }

                Assert.That(_g.Run.RunSeconds, Is.GreaterThanOrEqualTo(20f), $"Run {run} played twenty seconds.");
                Assert.That(_g.Run.FruitsSliced, Is.GreaterThan(0), $"Run {run} cut fruit.");
                Assert.That(_g.Run.FruitsMissed, Is.GreaterThan(0), $"Run {run} missed fruit.");
                leftoverSeen |= _g.Pools.TotalActive > 0;

                _g.Run.ResetRun();

                Assert.That(_g.Pools.TotalActive, Is.Zero, $"Run {run}: pooled objects still active.");
                Assert.That(_g.Splatters.ActiveCount, Is.Zero, $"Run {run}: splatters left.");
                Assert.That(_g.Puddles.ActiveCount, Is.Zero, $"Run {run}: puddles left.");
                Assert.That(_g.Juice.Pool.ActiveCount, Is.Zero, $"Run {run}: juice left.");
                Assert.That(_g.Blast.Explosions.ActiveCount, Is.Zero, $"Run {run}: explosions left.");
                Assert.That(_g.Detector.Halves.ActiveCount, Is.Zero, $"Run {run}: halves left.");
                Assert.That(_g.Freshness.Value, Is.EqualTo(100f), $"Run {run}: Freshness not full.");
                Assert.That(_g.Freshness.DisplayedNumber, Is.EqualTo(100));
                Assert.That(_g.Freshness.BarScale, Is.EqualTo(1f));
                Assert.That(_g.Freshness.MusicDarkness, Is.Zero);
                Assert.That(_g.Clock.Scale, Is.EqualTo(1f), $"Run {run}: the gameplay time scale is not 1.");
                Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f), $"Run {run}: slow motion or a freeze is left.");
                Assert.That(_g.Stun.IsStunned, Is.False);
                Assert.That(_g.Shake.IsShaking, Is.False);
                Assert.That(_g.Ring.IsPlaying, Is.False);
                Assert.That(_g.Sepia.Alpha, Is.Zero);
                Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Idle));
                Assert.That(_g.Spawner.IsSpawning, Is.False);
                Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));
                Assert.That(_g.Run.RunSeconds, Is.Zero);
                Assert.That(_g.Run.FruitsSliced + _g.Run.FruitsMissed + _g.Run.BombsHit, Is.Zero);

                // The trail picks its colour in LateUpdate, so it is checked a frame on.
                yield return _g.Frame();
                yield return _g.Frame();
                Assert.That(_g.Trail.IsGrey, Is.False, $"Run {run}: the trail is still grey.");

                // Pools settle in the first runs, then neither the scene nor the pools may grow.
                int objects = _g.SceneObjectCount();
                int pooled = _g.Pools.TotalObjects;
                if (run == 5)
                {
                    settledObjects = objects;
                    settledPooled = pooled;
                }
                else if (run > 5)
                {
                    Assert.That(objects, Is.EqualTo(settledObjects), $"Run {run}: the scene's object count drifted.");
                    Assert.That(pooled, Is.EqualTo(settledPooled), $"Run {run}: a pool grew.");
                }
            }

            Assert.That(leftoverSeen, Is.True, "The runs really had things in play when they were reset.");
            Assert.That(bombsCut, Is.GreaterThan(0), "The runs included bombs going off.");
            Assert.That(_resets.Count, Is.GreaterThanOrEqualTo(Resets * 2), "RunReset is published for each reset, including those inside StartRun.");
            Assert.That(SceneManager.GetActiveScene().handle, Is.EqualTo(scene.handle), "The scene was never loaded again.");
            Assert.That(marker != null, Is.True, "An object made in the scene survived every reset.");
            Assert.That(Camera.main, Is.SameAs(camera));
            Object.Destroy(marker);
        }

        [UnityTest]
        public IEnumerator StartingARunInTheMiddleOfOneStartsOver()
        {
            _g.Run.StartRun();
            yield return _g.Seconds(3f);
            _g.LaunchStationary(new Vector2(0f, 1f));
            Assert.That(_g.Pools.TotalActive, Is.GreaterThan(0));

            _g.Run.StartRun();

            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(_g.Run.RunSeconds, Is.Zero);
            Assert.That(_g.Pools.TotalActive, Is.Zero, "Everything from the old run went back.");
            Assert.That(_started, Has.Count.EqualTo(2), "Each start is announced.");
        }

        [UnityTest]
        public IEnumerator ResettingInTheMiddleOfABlastStopsItForGood()
        {
            _g.StartQuietRun();
            var centre = new Vector2(0f, 1f);
            _g.LaunchBomb(centre);
            _g.SwipeThrough(centre, Vector2.right, 2f, 0.1);
            while (_g.Run.BombsHit == 0)
            {
                yield return _g.Frame();
            }

            yield return _g.Frames(3);
            Assert.That(_g.Blast.IsBusy, Is.True);
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(0f));

            _g.Run.ResetRun();

            Assert.That(_g.Blast.IsBusy, Is.False);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Idle));
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f));
            Assert.That(_g.Shake.IsShaking, Is.False);
            Assert.That(_g.Ring.IsPlaying, Is.False);
            Assert.That(_g.Stun.IsStunned, Is.False);
            Assert.That(_g.Blast.Explosions.ActiveCount, Is.Zero);

            yield return _g.Seconds(2f);
            Assert.That(_g.Blast.Phase, Is.EqualTo(BlastPhase.Idle), "Nothing carries on after a reset.");
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f));
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));
            Assert.That(_ended, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ResettingDuringTheGameOverThenStartingAgainGivesAFreshRun()
        {
            _g.StartQuietRun();
            for (int i = 0; i < 4; i++)
            {
                _g.Freshness.Meter.DrainMiss(FruitSize.Large);
            }

            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ending));
            yield return _g.Seconds(0.4f);
            Assert.That(_g.Sepia.Alpha, Is.GreaterThan(0f));

            _g.Run.ResetRun();
            Assert.That(_g.Sepia.Alpha, Is.Zero);
            Assert.That(_g.Stun.IsStunned, Is.False);
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f));
            Assert.That(_g.Freshness.Value, Is.EqualTo(100f));

            yield return _g.Seconds(2f);
            Assert.That(_ended, Is.Empty, "A game over that was reset never finishes.");
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Idle));

            _g.Run.StartRun();
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(_g.Spawner.IsSpawning, Is.True);
            yield return _g.Seconds(3f);
            Assert.That(_launched.Count, Is.GreaterThan(0), "The new run launches fruit.");
            Assert.That(_g.Run.RunSeconds, Is.GreaterThan(2.5f));
        }

        [UnityTest]
        public IEnumerator AFinishedRunCanBeStartedAgainWithEverythingBackToNormal()
        {
            _g.StartQuietRun();
            for (int i = 0; i < 4; i++)
            {
                _g.LaunchToMiss(-2f + i, "watermelon");
                yield return _g.Seconds(0.4f);
            }

            yield return _g.Seconds(1.2f);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            Assert.That(_g.Clock.EffectiveScale, Is.Zero);
            Assert.That(_g.Stun.IsStunned, Is.True);
            Assert.That(_g.Sepia.Alpha, Is.GreaterThan(0.5f));
            RunResult first = _g.Run.LastResult;
            Assert.That(first.FruitsMissed, Is.EqualTo(4));

            _g.Run.StartRun();

            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));
            Assert.That(_g.Clock.EffectiveScale, Is.EqualTo(1f));
            Assert.That(_g.Stun.IsStunned, Is.False);
            Assert.That(_g.Sepia.Alpha, Is.Zero);
            Assert.That(_g.Freshness.Value, Is.EqualTo(100f));
            Assert.That(_g.Run.FruitsMissed, Is.Zero);
            Assert.That(_g.Spawner.IsSpawning, Is.True);
            Assert.That(_started, Has.Count.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator EndingARunByQuittingFinishesAtOnceAndOnlyOnce()
        {
            _g.Run.EndRun(RunEndCause.Quit);
            Assert.That(_ended, Is.Empty, "Ending a run that isn't going does nothing.");

            _g.StartQuietRun();
            yield return _g.Seconds(1f);
            _g.Run.EndRun(RunEndCause.Quit);

            Assert.That(_g.Run.State, Is.EqualTo(RunState.Ended));
            Assert.That(_ended, Has.Count.EqualTo(1));
            Assert.That(_ended[0].Result.Cause, Is.EqualTo(RunEndCause.Quit));
            Assert.That(_g.Spawner.IsSpawning, Is.False);

            _g.Run.EndRun(RunEndCause.Quit);
            _g.Run.EndRun(RunEndCause.FreshnessEmpty);
            Assert.That(_ended, Has.Count.EqualTo(1), "A run ends once.");
        }

        [UnityTest]
        public IEnumerator TheResultCountsWhatHappened()
        {
            _g.StartQuietRun();

            // Three cut in one swipe.
            _g.LaunchStationary(new Vector2(-2.5f, 1f));
            _g.LaunchStationary(new Vector2(0f, 1f));
            _g.LaunchStationary(new Vector2(2.5f, 1f));
            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 4.5f, 0.2);
            yield return _g.PlayScript();

            // Two missed.
            _g.LaunchToMiss(-3f, "lime");
            _g.LaunchToMiss(3f, "kiwi");
            yield return _g.Seconds(1f);

            // One bomb.
            _g.LaunchBomb(new Vector2(0f, 1f));
            _g.SwipeThrough(new Vector2(0f, 1f), Vector2.right, 2f, 0.1);
            yield return _g.PlayScript();
            yield return _g.Seconds(1.5f);
            Assert.That(_g.Run.State, Is.EqualTo(RunState.Running));

            _g.Run.EndRun(RunEndCause.Quit);

            RunResult result = _ended[0].Result;
            Assert.That(result.FruitsSliced, Is.EqualTo(3));
            Assert.That(result.FruitsMissed, Is.EqualTo(2));
            Assert.That(result.BombsHit, Is.EqualTo(1));
            Assert.That(result.Cause, Is.EqualTo(RunEndCause.Quit));
            Assert.That(result.Mode, Is.EqualTo(GameMode.Survival));
            Assert.That(result.Breakdown.Fruit, Is.EqualTo(3), "Three apples, one base point each.");
            Assert.That(result.Breakdown.Chains, Is.EqualTo(3), "Three in one swipe is a Slice Chain: +3.");
            Assert.That(result.Breakdown.Sum, Is.EqualTo(result.Score), "The parts add up to the score.");
            Assert.That(result.DurationSeconds, Is.EqualTo(_g.Run.RunSeconds).Within(1e-4f));
            Assert.That(result.DurationSeconds, Is.GreaterThan(2f), "Gameplay seconds: the freezes are not counted.");
            Assert.That(_g.Run.LastResult.FruitsSliced, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator TheGameManagerFollowsTheRunFromMenuToPlayingAndGameOver()
        {
            Time.captureFramerate = 60;
            SceneManager.LoadScene("Boot");
            int frames = 0;
            while (GameManager.Instance == null || GameManager.Instance.State != GameState.Menu)
            {
                yield return null;
                Assert.That(++frames, Is.LessThan(2000), "The game never reached the Menu state.");
            }

            var run = Object.FindAnyObjectByType<RunController>();
            Assert.That(run, Is.Not.Null);
            yield return FramesAfterBoot(30);
            Assert.That(run.State, Is.EqualTo(RunState.Idle), "The menu waits for the player: nothing starts by itself.");
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Menu));

            run.StartRun();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            Assert.That(run.State, Is.EqualTo(RunState.Running));

            run.EndRun(RunEndCause.Quit);
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.GameOver));

            run.StartRun();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Playing));
            Assert.That(run.State, Is.EqualTo(RunState.Running));

            run.EndRun(RunEndCause.Quit);
            run.ReturnToMenu();
            Assert.That(GameManager.Instance.State, Is.EqualTo(GameState.Menu));
            Assert.That(run.State, Is.EqualTo(RunState.Idle));
        }

        private static IEnumerator FramesAfterBoot(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        // The bot cuts every other fruit once it is up on the screen, and the first bomb it sees. Returns the bombs cut.
        private int BotCut()
        {
            int bombs = 0;
            IReadOnlyList<Fruit> fruit = _g.Spawner.Pool.Active;
            for (int i = fruit.Count - 1; i >= 0; i--)
            {
                Fruit f = fruit[i];
                if (f.State == FruitState.Flying && f.SpawnId % 2 == 0 && f.Position.y > 0.5f)
                {
                    f.Slice(SliceResult.Create(f.Position - Vector2.right, f.Position + Vector2.right, Vector2.right, ++_swipeId, _g.Source.Now), _g.Detector.Kit);
                }
            }

            IReadOnlyList<Bomb> bombList = _g.Spawner.BombPool.Active;
            for (int i = bombList.Count - 1; i >= 0; i--)
            {
                Bomb b = bombList[i];
                if (b.State == FruitState.Flying && b.Position.y > 0.5f && !_g.Blast.IsBusy)
                {
                    if (b.TryCut(SliceResult.Create(b.Position - Vector2.right, b.Position + Vector2.right, Vector2.right, ++_swipeId, _g.Source.Now), _g.Detector.Kit))
                    {
                        bombs++;
                    }
                }
            }

            return bombs;
        }

        private void OnEnded(RunEnded ended)
        {
            _ended.Add(ended);
        }

        private void OnStarted(RunStarted started)
        {
            _started.Add(started);
        }

        private void OnReset(RunReset reset)
        {
            _resets.Add(reset);
        }

        private void OnLaunched(FruitLaunched launched)
        {
            _launched.Add(launched);
        }
    }
}
