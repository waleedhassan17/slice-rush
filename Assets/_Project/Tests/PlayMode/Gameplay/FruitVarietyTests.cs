using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Every kind of fruit in the real Game scene: each is launched, cut once and checked against its own data, and the
    /// spawner and the stains on the background are checked over many cuts. Real swipes are scripted through a fake
    /// touchscreen, and Time.captureFramerate makes every frame exactly 1/60 s.
    /// </summary>
    public sealed class FruitVarietyTests
    {
        private const int FramesPerSecond = 60;
        private const double FrameLength = 1d / FramesPerSecond;
        private const double TouchInterval = 1d / 120d;
        private const float Epsilon = 1e-3f;
        private const float DropGravity = 14f;

        private static readonly string[] EightFruit =
            { "apple", "orange", "lemon", "lime", "watermelon", "kiwi", "plum", "peach" };

        private readonly List<FruitSliced> _sliced = new List<FruitSliced>();
        private readonly List<FruitLaunched> _launched = new List<FruitLaunched>();
        private FakePointerSource _source;
        private Blade _blade;
        private SliceDetector _detector;
        private TemporarySpawner _spawner;
        private GameplayClock _clock;
        private JuiceSystem _juice;
        private SplatterSystem _splatters;
        private SliceSettings _settings;
        private double _scriptTime;
        private int _pointerId;
        private int _nextSpawnId = 9000;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.captureFramerate = FramesPerSecond;
            SceneManager.LoadScene("Game");
            yield return null;

            _blade = Object.FindAnyObjectByType<Blade>();
            _detector = Object.FindAnyObjectByType<SliceDetector>();
            _spawner = Object.FindAnyObjectByType<TemporarySpawner>();
            _clock = Object.FindAnyObjectByType<GameplayClock>();
            _juice = Object.FindAnyObjectByType<JuiceSystem>();
            _splatters = Object.FindAnyObjectByType<SplatterSystem>();
            _settings = _detector.Kit.Settings;

            QuietScene.Apply();
            _spawner.StopSpawning();
            _spawner.ClearAll();
            _source = new FakePointerSource { Now = 1d };
            _scriptTime = 1.01;
            _blade.GetComponent<BladeInput>().UseSource(_source);
            _detector.Reseed(7);
            _splatters.Reseed(11);

            _sliced.Clear();
            _launched.Clear();
            EventBus.Subscribe<FruitSliced>(OnSliced);
            EventBus.Subscribe<FruitLaunched>(OnLaunched);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
            EventBus.Unsubscribe<FruitLaunched>(OnLaunched);
            if (_clock != null)
            {
                _clock.Scale = 1f;
            }
        }

        // ---- One of each ------------------------------------------------------------------------------------

        [Test]
        public void TheCatalogInTheSceneHasTheEightFruit()
        {
            Assert.That(_spawner.Catalog, Is.Not.Null);
            Assert.That(_spawner.Catalog.Fruits.Select(f => f.Id), Is.EquivalentTo(EightFruit));
        }

        [UnityTest]
        public IEnumerator AFruitShowsTheMeshAndSkinOfItsData([ValueSource(nameof(EightFruit))] string id)
        {
            FruitData data = _spawner.Catalog.Find(id);

            Fruit fruit = LaunchStill(data, new Vector2(0f, 1f));

            Assert.That(fruit.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(data.WholeMesh));
            Assert.That(fruit.GetComponentInChildren<MeshRenderer>().sharedMaterial, Is.SameAs(data.SkinMaterial));
            Assert.That(fruit.Radius, Is.EqualTo(data.Radius).Within(Epsilon));
            Assert.That(fruit.FruitId, Is.EqualTo(id));
            yield break;
        }

        [UnityTest]
        public IEnumerator EachKindIsCutOnceIntoItsOwnHalvesJuiceAndStain([ValueSource(nameof(EightFruit))] string id)
        {
            FruitData data = _spawner.Catalog.Find(id);
            var centre = new Vector2(0f, 1f);
            Fruit fruit = LaunchStill(data, centre);

            SwipeThrough(centre, Vector2.right, 2.5f, 0.12);
            yield return PlayScript();

            // Cut exactly once, and the whole fruit is gone.
            Assert.That(_sliced.Count, Is.EqualTo(1), $"{id} should be cut once.");
            Assert.That(_sliced[0].FruitId, Is.EqualTo(id));
            Assert.That(_spawner.Pool.ActiveCount, Is.Zero, "The whole fruit should have gone back to its pool.");
            Assert.That(fruit.State, Is.Not.EqualTo(FruitState.Flying));

            // The event carries what the data says.
            Assert.That(_sliced[0].JuiceColor, Is.EqualTo(data.JuiceColor));
            Assert.That(_sliced[0].JuiceAmount, Is.EqualTo(data.JuiceAmount));
            Assert.That(_sliced[0].Splatter, Is.SameAs(data.SplatterSprite));
            Assert.That(_sliced[0].Radius, Is.EqualTo(data.Radius).Within(Epsilon));

            // Two halves, the left and the right, each with its own mesh, the skin, and the flesh on its cut face.
            IReadOnlyList<FruitHalf> halves = _detector.Halves.Active;
            Assert.That(halves.Count, Is.EqualTo(2));
            FruitHalf left = halves.Single(h => h.IsLeft);
            FruitHalf right = halves.Single(h => !h.IsLeft);
            CheckHalf(left, data.LeftHalfMesh, data);
            CheckHalf(right, data.RightHalfMesh, data);

            // The burst is in the juice's colour.
            Assert.That(_juice.Pool.ActiveCount, Is.EqualTo(1));
            Assert.That(_juice.Pool.Active[0].Color, Is.EqualTo(data.JuiceColor));

            // One stain, with the fruit's picture, tinted with the juice.
            Assert.That(_splatters.ActiveCount, Is.EqualTo(1));
            Splatter stain = _splatters.Pool.Active[0];
            Assert.That(stain.Sprite, Is.SameAs(data.SplatterSprite));
            Assert.That(stain.Tint.r, Is.EqualTo(data.JuiceColor.r).Within(Epsilon));
            Assert.That(stain.Tint.g, Is.EqualTo(data.JuiceColor.g).Within(Epsilon));
            Assert.That(stain.Tint.b, Is.EqualTo(data.JuiceColor.b).Within(Epsilon));
        }

        [UnityTest]
        public IEnumerator AllEightCutInTurnLeaveEightStainsInTheirOwnColours()
        {
            for (int i = 0; i < EightFruit.Length; i++)
            {
                FruitData data = _spawner.Catalog.Find(EightFruit[i]);
                var centre = new Vector2(Mathf.Lerp(-5f, 5f, i / 7f), 1f);
                LaunchStill(data, centre);
                SwipeThrough(centre, Vector2.right, 2.5f, 0.12);
            }

            yield return PlayScript();

            Assert.That(_sliced.Select(s => s.FruitId), Is.EquivalentTo(EightFruit));
            Assert.That(_splatters.ActiveCount, Is.EqualTo(8));
            foreach (Splatter stain in _splatters.Pool.Active)
            {
                Assert.That(
                    _spawner.Catalog.Fruits.Any(f => f.SplatterSprite == stain.Sprite && Same(f.JuiceColor, stain.Tint)),
                    "Every stain should be one of the fruit's own.");
            }
        }

        // ---- Stains -----------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AStainIsBehindTheCutAndTurnedAlongTheSwipe()
        {
            FruitData data = _spawner.Catalog.Find("kiwi");
            var centre = new Vector2(-3f, 1.5f);
            LaunchStill(data, centre);

            // A swipe going up and to the right at 45 degrees.
            SwipeThrough(centre, new Vector2(1f, 1f).normalized, 2.5f, 0.12);
            yield return PlayScript();

            Splatter stain = _splatters.Pool.Active.Single();
            Camera view = Camera.main;
            Vector3 shownAt = view.WorldToViewportPoint(stain.transform.position);
            Vector3 cutAt = view.WorldToViewportPoint(new Vector3(_sliced[0].Position.x, _sliced[0].Position.y, 0f));
            Assert.That(shownAt.x, Is.EqualTo(cutAt.x).Within(0.01f), "The stain should look to be right behind the cut.");
            Assert.That(shownAt.y, Is.EqualTo(cutAt.y).Within(0.01f));
            Assert.That(stain.transform.position.z, Is.GreaterThan(5f), "It goes on the background, which is far behind the fruit.");
            Assert.That(Mathf.DeltaAngle(stain.transform.eulerAngles.z, 45f), Is.EqualTo(0f).Within(1f));
        }

        [UnityTest]
        public IEnumerator StainsFadeOverThreeSecondsAndThenGoBackToTheirPool()
        {
            FruitData data = _spawner.Catalog.Find("lime");
            var centre = new Vector2(0f, 1f);
            LaunchStill(data, centre);
            SwipeThrough(centre, Vector2.right, 2.5f, 0.12);
            yield return PlayScript();
            Splatter stain = _splatters.Pool.Active.Single();
            float startAlpha = _settings.SplatterStartAlpha;

            // Half way through its life it is half as solid.
            float halfWay = _settings.SplatterFadeSeconds * 0.5f;
            while (stain.Age < halfWay)
            {
                yield return null;
            }

            float expected = startAlpha * (1f - (stain.Age / _settings.SplatterFadeSeconds));
            Assert.That(stain.CurrentColor.a, Is.EqualTo(expected).Within(0.02f));
            Assert.That(stain.CurrentColor.a, Is.LessThan(startAlpha));

            yield return Frames(Mathf.CeilToInt((_settings.SplatterFadeSeconds + 0.5f) * FramesPerSecond));

            Assert.That(_splatters.ActiveCount, Is.Zero, "The stain should have faded away.");
            Assert.That(_splatters.Pool.FreeCount, Is.EqualTo(_splatters.Pool.Max));
        }

        [Test]
        public void TheStainCapIsTwentyFourAndTheOldestGoFirst()
        {
            FruitData data = _spawner.Catalog.Find("plum");
            Assert.That(_splatters.Cap, Is.EqualTo(24));

            // A hundred and thirty cuts in one frame would use up the juice bursts, which are not what is being tested.
            _juice.enabled = false;

            for (int i = 0; i < 130; i++)
            {
                Publish(data, new Vector2(Mathf.Lerp(-6f, 6f, (i % 13) / 12f), 1f));
                Assert.That(_splatters.ActiveCount, Is.LessThanOrEqualTo(24), $"After {i + 1} cuts there are too many stains.");
                Assert.That(_splatters.ActiveCount, Is.EqualTo(Mathf.Min(i + 1, 24)));
            }

            // The 24 that are left are the 24 newest, so the lowest order among them is 130 - 24 + 1 away from the first.
            int lowest = _splatters.Pool.Active.Min(s => s.Order);
            int highest = _splatters.Pool.Active.Max(s => s.Order);
            Assert.That(highest - lowest, Is.EqualTo(23), "The stains left should be the newest 24 in a row.");
            Assert.That(_splatters.Pool.GrowCount, Is.Zero, "The stain pool should never have to grow.");
        }

        [UnityTest]
        public IEnumerator ThirtyRealCutsInARowStayAtTheStainCap()
        {
            // Twelve cuts a second is far more than the game will ever see, and would use more juice bursts at once
            // than the pool is sized for. The bursts are not what is being tested here.
            _juice.enabled = false;
            for (int i = 0; i < 30; i++)
            {
                FruitData data = _spawner.Catalog.Find(EightFruit[i % EightFruit.Length]);
                var centre = new Vector2(Mathf.Lerp(-6f, 6f, (i * 5 % 13) / 12f), Mathf.Lerp(0f, 3f, (i * 3 % 7) / 6f));
                LaunchDropping(data, centre);
                SwipeThrough(centre, Vector2.right, 2.5f, 0.05);
                yield return Frames(5);
                Assert.That(_splatters.ActiveCount, Is.LessThanOrEqualTo(24));
            }

            yield return PlayScript();

            Assert.That(_sliced.Count, Is.EqualTo(30));
            Assert.That(_splatters.ActiveCount, Is.EqualTo(24), "Thirty cuts in two seconds leave the cap's worth of stains.");
            Assert.That(_splatters.Pool.GrowCount, Is.Zero);
        }

        // ---- The spawner ------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheSpawnerLaunchesEveryKindAndGivesEachItsOwnPhysics()
        {
            LaunchTuning tuning = _spawner.LaunchSettings.Tuning;
            bool sawADifferentSpeed = false;
            _clock.Scale = 4f;
            _spawner.Restart(1234);

            for (int frame = 0; frame < 20 * FramesPerSecond; frame++)
            {
                yield return null;
                IReadOnlyList<Launchable> active = _spawner.Active;
                for (int i = 0; i < active.Count; i++)
                {
                    var fruit = (Fruit)active[i];
                    Assert.That(fruit.Data, Is.Not.Null, "A launched fruit must have been set up from data.");
                    float speed = fruit.Data.LaunchSpeedMultiplier;
                    Assert.That(fruit.Gravity, Is.EqualTo(tuning.Gravity * speed * speed).Within(Epsilon));
                    Assert.That(fruit.Radius, Is.InRange(fruit.Data.Radius * fruit.Data.ScaleRange.x - Epsilon, fruit.Data.Radius * fruit.Data.ScaleRange.y + Epsilon));
                    sawADifferentSpeed |= !Mathf.Approximately(speed, 1f);
                }
            }

            _spawner.StopSpawning();
            Assert.That(_launched.Select(l => l.FruitId).Distinct().Count(), Is.EqualTo(8), "All eight kinds should have been launched.");
            Assert.That(sawADifferentSpeed, Is.True, "At least one kind has a speed other than 1, and should have been seen.");
        }

        [UnityTest]
        public IEnumerator TheSpawnerPicksInProportionToTheWeightsAndRepeatsWithASeed()
        {
            List<string> first = null;
            for (int run = 0; run < 2; run++)
            {
                _launched.Clear();
                _clock.Scale = 4f;
                _spawner.Restart(2024);
                yield return Frames(60 * FramesPerSecond);
                _spawner.StopSpawning();

                List<string> ids = _launched.Select(l => l.FruitId).ToList();
                if (first == null)
                {
                    first = ids;
                    CheckProportions(ids);
                }
                else
                {
                    CollectionAssert.AreEqual(first, ids, "The same seed should launch the same fruit in the same order.");
                }
            }
        }

        // ---- Helpers ----------------------------------------------------------------------------------------

        private void OnSliced(FruitSliced sliced)
        {
            _sliced.Add(sliced);
        }

        private void OnLaunched(FruitLaunched launched)
        {
            _launched.Add(launched);
        }

        private void CheckProportions(List<string> ids)
        {
            Assert.That(ids.Count, Is.GreaterThan(300), "There should be enough launches to measure.");
            Dictionary<string, int> counts = EightFruit.ToDictionary(id => id, id => ids.Count(x => x == id));
            double common = EightFruit.Where(id => id != "watermelon").Average(id => counts[id]);
            double expectedShare = 1d / 7.5d;
            foreach (string id in EightFruit.Where(id => id != "watermelon"))
            {
                Assert.That(counts[id] / (double)ids.Count, Is.EqualTo(expectedShare).Within(0.05), $"The share of {id}: {counts[id]} of {ids.Count}.");
            }

            Assert.That(counts["watermelon"] / common, Is.EqualTo(0.5).Within(0.2), $"The watermelon should come up half as often as the others: {counts["watermelon"]} against {common:0.0}.");
        }

        private void CheckHalf(FruitHalf half, Mesh expectedMesh, FruitData data)
        {
            Assert.That(half.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(expectedMesh), $"The wrong mesh on the {(half.IsLeft ? "left" : "right")} half.");
            Material[] materials = half.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            Assert.That(materials.Length, Is.EqualTo(expectedMesh.subMeshCount));
            for (int i = 0; i < materials.Length - 1; i++)
            {
                Assert.That(materials[i], Is.SameAs(data.SkinMaterial), "The skin goes on every submesh but the last.");
            }

            Assert.That(materials[materials.Length - 1], Is.SameAs(data.FleshMaterial), "The flesh goes on the cut face, the last submesh.");
        }

        private static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < Epsilon && Mathf.Abs(a.g - b.g) < Epsilon && Mathf.Abs(a.b - b.b) < Epsilon;
        }

        // Says a fruit of this kind was cut at a place, without a swipe, for the tests of the stain cap.
        private void Publish(FruitData data, Vector2 position)
        {
            EventBus.Publish(new FruitSliced(
                data.Id, ++_nextSpawnId, position, Vector2.right, 1, 0d, data.JuiceColor, data.JuiceAmount, data.Radius, data.SplatterSprite));
        }

        private Fruit LaunchStill(FruitData data, Vector2 position)
        {
            return Launch(data, position, 0f);
        }

        private Fruit LaunchDropping(FruitData data, Vector2 position)
        {
            return Launch(data, position, DropGravity);
        }

        private Fruit Launch(FruitData data, Vector2 position, float gravity)
        {
            Fruit fruit = _spawner.Pool.Get();
            fruit.Bind(_clock, Object.FindAnyObjectByType<CameraBounds>(), _spawner.Pool);
            fruit.Configure(data);
            fruit.Launch(position, Vector2.zero, gravity, 0f, 1f, _nextSpawnId++);
            return fruit;
        }

        private void SwipeThrough(Vector2 centre, Vector2 direction, float reach, double duration)
        {
            Swipe(centre - (direction * reach), centre + (direction * reach), duration);
        }

        private void Swipe(Vector2 from, Vector2 to, double duration)
        {
            _pointerId++;
            _scriptTime = System.Math.Max(_scriptTime, _source.Now + 0.02);
            int samples = (int)System.Math.Round(duration / TouchInterval);
            for (int i = 0; i <= samples; i++)
            {
                PointerPhase phase = i == 0 ? PointerPhase.Down : i == samples ? PointerPhase.Up : PointerPhase.Move;
                Vector3 world = Vector2.Lerp(from, to, i / (float)samples);
                _source.Add(_pointerId, phase, Camera.main.WorldToScreenPoint(world), _scriptTime);
                _scriptTime += TouchInterval;
            }

            _scriptTime += 0.016;
        }

        private IEnumerator PlayScript()
        {
            while (!_source.IsFinished)
            {
                yield return Frame();
            }

            yield return Frames(3);
        }

        private object Frame()
        {
            _source.Now += FrameLength;
            return null;
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return Frame();
            }
        }
    }
}
