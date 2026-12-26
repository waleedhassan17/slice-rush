using System.Collections;
using SliceRush.Data;
using SliceRush.Gameplay;
using SliceRush.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Loads the real Game scene for a test of Survival mode and drives it: a fake touchscreen for real swipes, and
    /// helpers that put a fruit or a bomb exactly where the test wants it. Time.captureFramerate makes every frame
    /// exactly 1/60 s, so seconds are whole numbers of frames. The scene comes up quiet: no run, nothing spawning.
    /// </summary>
    internal sealed class GameSceneDriver
    {
        public const int FramesPerSecond = 60;
        public const double FrameLength = 1d / FramesPerSecond;

        // A 120 Hz touchscreen.
        private const double TouchInterval = 1d / 120d;

        private double _scriptTime;
        private int _pointerId;
        private int _nextSpawnId = 9000;

        public RunController Run { get; private set; }

        public FreshnessPresenter Freshness { get; private set; }

        public BombBlastPlayer Blast { get; private set; }

        public BladeStun Stun { get; private set; }

        public BladeTrailRenderer Trail { get; private set; }

        public MissPuddleSystem Puddles { get; private set; }

        public SplatterSystem Splatters { get; private set; }

        public JuiceSystem Juice { get; private set; }

        public SepiaFade Sepia { get; private set; }

        public ScorePresenter Score { get; private set; }

        public UIRouter Router { get; private set; }

        public MainMenuPanel Menu { get; private set; }

        public HudView Hud { get; private set; }

        public GameOverPanel GameOver { get; private set; }

        public PausePanel Pause { get; private set; }

        public LeafMeter Leaf { get; private set; }

        public StreakGauge Gauge { get; private set; }

        public PopupSystem Popups { get; private set; }

        public CleanCutShineSystem Shine { get; private set; }

        public DebugOverlay Debug { get; private set; }

        /// <summary>
        /// True once <see cref="ShowUi"/> has been called. Until then the panels are hidden, so the game tests can swipe
        /// anywhere on the screen: a swipe that starts on a button is a press, not a cut.
        /// </summary>
        public bool UiOn { get; private set; }

        public CameraShake Shake { get; private set; }

        public ShockwaveRing Ring { get; private set; }

        public Blade Blade { get; private set; }

        public SliceDetector Detector { get; private set; }

        public TemporarySpawner Spawner { get; private set; }

        public GameplayClock Clock { get; private set; }

        public PoolRegistry Pools { get; private set; }

        public CameraBounds Bounds { get; private set; }

        public FakePointerSource Source { get; private set; }

        public SurvivalRules Rules { get; private set; }

        /// <summary>Loads the scene, waits for its first frame and quiets it.</summary>
        public IEnumerator Load()
        {
            Time.captureFramerate = FramesPerSecond;
            SceneManager.LoadScene("Game");
            yield return null;

            Run = Object.FindAnyObjectByType<RunController>();
            Freshness = Object.FindAnyObjectByType<FreshnessPresenter>();
            Blast = Object.FindAnyObjectByType<BombBlastPlayer>();
            Stun = Object.FindAnyObjectByType<BladeStun>();
            Trail = Object.FindAnyObjectByType<BladeTrailRenderer>(FindObjectsInactive.Include);
            Puddles = Object.FindAnyObjectByType<MissPuddleSystem>();
            Splatters = Object.FindAnyObjectByType<SplatterSystem>();
            Juice = Object.FindAnyObjectByType<JuiceSystem>();
            Sepia = Object.FindAnyObjectByType<SepiaFade>(FindObjectsInactive.Include);
            Score = Object.FindAnyObjectByType<ScorePresenter>();
            Router = Object.FindAnyObjectByType<UIRouter>();
            Menu = Object.FindAnyObjectByType<MainMenuPanel>(FindObjectsInactive.Include);
            Hud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            GameOver = Object.FindAnyObjectByType<GameOverPanel>(FindObjectsInactive.Include);
            Pause = Object.FindAnyObjectByType<PausePanel>(FindObjectsInactive.Include);
            Leaf = Object.FindAnyObjectByType<LeafMeter>(FindObjectsInactive.Include);
            Gauge = Object.FindAnyObjectByType<StreakGauge>(FindObjectsInactive.Include);
            Popups = Object.FindAnyObjectByType<PopupSystem>(FindObjectsInactive.Include);
            Shine = Object.FindAnyObjectByType<CleanCutShineSystem>(FindObjectsInactive.Include);
            Debug = Object.FindAnyObjectByType<DebugOverlay>(FindObjectsInactive.Include);
            Shake = Object.FindAnyObjectByType<CameraShake>();
            Ring = Object.FindAnyObjectByType<ShockwaveRing>(FindObjectsInactive.Include);
            Blade = Object.FindAnyObjectByType<Blade>();
            Detector = Object.FindAnyObjectByType<SliceDetector>();
            Spawner = Object.FindAnyObjectByType<TemporarySpawner>();
            Clock = Object.FindAnyObjectByType<GameplayClock>();
            Pools = Object.FindAnyObjectByType<PoolRegistry>();
            Bounds = Object.FindAnyObjectByType<CameraBounds>();
            Rules = Run.Rules;

            QuietScene.Apply();
            Spawner.StopSpawning();
            Spawner.ClearAll();

            Source = new FakePointerSource { Now = 1d };
            _scriptTime = 1.01;
            Blade.GetComponent<BladeInput>().UseSource(Source);
            Detector.Reseed(7);
            Splatters.Reseed(11);
        }

        /// <summary>
        /// Turns the popups and the glints on, for a test that is about them. The scene comes up with them off, so that the
        /// tests of other things are not changed by text that appears over a cut.
        /// </summary>
        public void ShowEffects()
        {
            Popups.enabled = true;
            Shine.enabled = true;
        }

        /// <summary>Lets the router show the panel for the state the game is in, as in the real game.</summary>
        public void ShowUi()
        {
            UiOn = true;
            Router.enabled = true;
            Router.Refresh();
        }

        /// <summary>Puts everything back for the next test.</summary>
        public void Dispose()
        {
            Time.captureFramerate = 0;
            if (Clock != null)
            {
                Clock.ResetEffects();
            }
        }

        /// <summary>Starts a run and stops the spawner, so only what the test launches is in play.</summary>
        public void StartQuietRun()
        {
            Run.StartRun();
            Spawner.StopSpawning();
            if (UiOn)
            {
                Router.Refresh();
            }
        }

        /// <summary>A fruit of the given kind, standing still. An apple is half a unit in radius.</summary>
        public Fruit LaunchStationary(Vector2 position, string id = "apple")
        {
            return LaunchFruit(position, Vector2.zero, 0f, id);
        }

        /// <summary>A fruit that goes down through the bottom of the screen, where it is missed.</summary>
        public Fruit LaunchToMiss(float x, string id)
        {
            var position = new Vector2(x, Bounds.Visible.yMin + 0.3f);
            return LaunchFruit(position, new Vector2(0f, -4f), 0f, id);
        }

        public Fruit LaunchFruit(Vector2 position, Vector2 velocity, float gravity, string id)
        {
            Fruit fruit = Spawner.Pool.Get();
            fruit.Bind(Clock, Bounds, Spawner.Pool);
            fruit.Configure(Spawner.Catalog.Find(id));
            fruit.Launch(position, velocity, gravity, 0f, 1f, _nextSpawnId++);
            return fruit;
        }

        public Bomb LaunchBomb(Vector2 position)
        {
            return LaunchBomb(position, Vector2.zero, 0f, 0f);
        }

        public Bomb LaunchBomb(Vector2 position, Vector2 velocity, float gravity, float spin)
        {
            Bomb bomb = Spawner.BombPool.Get();
            bomb.Bind(Clock, Bounds, Spawner.BombPool);
            bomb.Configure(Spawner.BombData);
            bomb.Launch(position, velocity, gravity, spin, 1f, _nextSpawnId++);
            return bomb;
        }

        /// <summary>A straight swipe through a point, half the reach each side of it.</summary>
        public void SwipeThrough(Vector2 centre, Vector2 direction, float reach, double duration)
        {
            Swipe(centre - (direction * reach), centre + (direction * reach), duration);
        }

        /// <summary>A straight swipe from one world point to another, starting no sooner than now.</summary>
        public void Swipe(Vector2 from, Vector2 to, double duration)
        {
            _pointerId++;
            _scriptTime = System.Math.Max(_scriptTime, Source.Now + 0.02);
            int samples = (int)System.Math.Round(duration / TouchInterval);
            for (int i = 0; i <= samples; i++)
            {
                PointerPhase phase = i == 0 ? PointerPhase.Down : i == samples ? PointerPhase.Up : PointerPhase.Move;
                Vector3 world = Vector2.Lerp(from, to, i / (float)samples);
                Source.Add(_pointerId, phase, Camera.main.WorldToScreenPoint(world), _scriptTime);
                _scriptTime += TouchInterval;
            }

            // A short pause, so the next swipe is a new touch.
            _scriptTime += 0.016;
        }

        /// <summary>
        /// One touch that goes through several points: from the start to each point in turn, taking the given time to get to it.
        /// A leg that ends where it began is a pause with the finger down.
        /// </summary>
        public void SwipePath(Vector2 start, params (Vector2 to, double seconds)[] legs)
        {
            _pointerId++;
            _scriptTime = System.Math.Max(_scriptTime, Source.Now + 0.02);
            Source.Add(_pointerId, PointerPhase.Down, Camera.main.WorldToScreenPoint(start), _scriptTime);
            _scriptTime += TouchInterval;
            Vector2 from = start;
            for (int leg = 0; leg < legs.Length; leg++)
            {
                int samples = System.Math.Max(1, (int)System.Math.Round(legs[leg].seconds / TouchInterval));
                for (int i = 1; i <= samples; i++)
                {
                    bool last = leg == legs.Length - 1 && i == samples;
                    Vector3 world = Vector2.Lerp(from, legs[leg].to, i / (float)samples);
                    Source.Add(_pointerId, last ? PointerPhase.Up : PointerPhase.Move, Camera.main.WorldToScreenPoint(world), _scriptTime);
                    _scriptTime += TouchInterval;
                }

                from = legs[leg].to;
            }

            _scriptTime += 0.016;
        }

        /// <summary>Plays the scripted touches, then a few frames more.</summary>
        public IEnumerator PlayScript()
        {
            while (!Source.IsFinished)
            {
                yield return Frame();
            }

            yield return Frames(3);
        }

        /// <summary>One frame of the blade's clock.</summary>
        public object Frame()
        {
            Source.Now += FrameLength;
            return null;
        }

        public IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return Frame();
            }
        }

        /// <summary>Plays the given number of seconds of frames.</summary>
        public IEnumerator Seconds(float seconds)
        {
            yield return Frames(Mathf.RoundToInt(seconds * FramesPerSecond));
        }

        /// <summary>The number of objects in the scene, active or not. A leak shows up as this growing.</summary>
        public int SceneObjectCount()
        {
            return Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include).Length;
        }
    }
}
