using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace SliceRush.Tests.PlayMode
{
    public sealed class BladeInputTests
    {
        private const int First = 1;
        private const int Second = 2;

        private readonly List<GameObject> _created = new List<GameObject>();
        private FakePointerSource _source;
        private BladeInput _input;

        [SetUp]
        public void SetUp()
        {
            Camera camera = Create("Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 40f;
            camera.transform.position = new Vector3(0f, 0f, -10f);

            _source = new FakePointerSource();
            _input = Create("Input").AddComponent<BladeInput>();
            _input.UseSource(_source);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _created.ForEach(Object.Destroy);
            _created.Clear();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EverySampleSinceTheLastFrameArrivesInOrder()
        {
            _source.Add(First, PointerPhase.Down, new Vector2(10f, 10f), 0.001);
            _source.Add(First, PointerPhase.Move, new Vector2(20f, 10f), 0.002);
            _source.Add(First, PointerPhase.Move, new Vector2(30f, 10f), 0.003);
            _source.Add(First, PointerPhase.Move, new Vector2(40f, 10f), 0.020);

            yield return FrameAt(0.010);
            Assert.That(_input.Samples.Select(sample => sample.Time), Is.EqualTo(new[] { 0.001, 0.002, 0.003 }));
            Assert.That(_input.IsTracking, Is.True);

            yield return FrameAt(0.030);
            Assert.That(_input.Samples.Select(sample => sample.Time), Is.EqualTo(new[] { 0.020 }));

            yield return FrameAt(0.040);
            Assert.That(_input.Samples, Is.Empty);
        }

        [UnityTest]
        public IEnumerator PixelsBecomePointsOnTheGameplayPlane()
        {
            var size = new Vector2(Screen.width, Screen.height);
            _source.Add(First, PointerPhase.Down, size * 0.5f, 0.001);
            _source.Add(First, PointerPhase.Move, new Vector2(size.x * 0.5f, size.y), 0.002);

            yield return FrameAt(0.010);

            Assert.That(_input.Samples[0].Position.magnitude, Is.LessThan(0.001f));
            Assert.That(_input.Samples[1].Position.y, Is.EqualTo(7.2794f * 0.5f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator ASecondFingerIsIgnoredUntilTheFirstLifts()
        {
            _source.Add(First, PointerPhase.Down, new Vector2(10f, 10f), 0.001);
            _source.Add(Second, PointerPhase.Down, new Vector2(200f, 10f), 0.002);
            _source.Add(Second, PointerPhase.Move, new Vector2(210f, 10f), 0.003);
            _source.Add(First, PointerPhase.Up, new Vector2(10f, 10f), 0.004);
            _source.Add(Second, PointerPhase.Move, new Vector2(220f, 10f), 0.005);

            yield return FrameAt(0.010);
            Assert.That(_input.Samples.Select(sample => sample.Time), Is.EqualTo(new[] { 0.001, 0.004 }));
            Assert.That(_input.IsTracking, Is.False);

            _source.Add(Second, PointerPhase.Up, new Vector2(220f, 10f), 0.011);
            _source.Add(Second, PointerPhase.Down, new Vector2(50f, 10f), 0.012);
            yield return FrameAt(0.020);
            Assert.That(_input.Samples.Select(sample => sample.Time), Is.EqualTo(new[] { 0.012 }));
        }

        [UnityTest]
        public IEnumerator ATouchThatStartsOnUiIsIgnoredEvenAfterItLeaves()
        {
            Create("EventSystem").AddComponent<EventSystem>();
            BlockingRaycaster ui = Create("Ui").AddComponent<BlockingRaycaster>();
            ui.BlockedArea = new Rect(0f, 0f, 100f, 100f);

            _source.Add(First, PointerPhase.Down, new Vector2(50f, 50f), 0.001);
            _source.Add(First, PointerPhase.Move, new Vector2(300f, 300f), 0.002);
            yield return FrameAt(0.010);
            Assert.That(_input.Samples, Is.Empty);

            _source.Add(First, PointerPhase.Up, new Vector2(300f, 300f), 0.011);
            _source.Add(First, PointerPhase.Down, new Vector2(300f, 300f), 0.012);
            _source.Add(First, PointerPhase.Move, new Vector2(50f, 50f), 0.013);
            yield return FrameAt(0.020);
            Assert.That(_input.Samples.Count, Is.EqualTo(2), "A swipe that starts outside may cross UI.");
        }

        [UnityTest]
        public IEnumerator LosingTheFingerStopsTracking()
        {
            _source.Add(First, PointerPhase.Down, new Vector2(10f, 10f), 0.001);
            yield return FrameAt(0.010);
            Assert.That(_input.IsTracking, Is.True);

            _source.LoseContact(First);
            yield return FrameAt(0.020);
            Assert.That(_input.IsTracking, Is.False);
        }

        [UnityTest]
        public IEnumerator DisablingStopsListeningEvenIfTheCameraIsGone()
        {
            _source.Add(First, PointerPhase.Down, new Vector2(10f, 10f), 0.001);
            yield return FrameAt(0.010);

            Object.DestroyImmediate(Camera.main.gameObject);
            _input.enabled = false;

            Assert.That(_source.IsEnabled, Is.False);
            Assert.That(_input.IsTracking, Is.False);
            Assert.That(_input.Samples, Is.Empty);
        }

        private IEnumerator FrameAt(double time)
        {
            _source.Now = time;
            yield return null;
        }

        private GameObject Create(string name)
        {
            var created = new GameObject(name);
            _created.Add(created);
            return created;
        }

        // Stands in for a button. Real UI needs a rendered canvas, which batch mode doesn't have.
        private sealed class BlockingRaycaster : BaseRaycaster
        {
            public Rect BlockedArea { get; set; }

            public override Camera eventCamera => null;

            public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
            {
                if (BlockedArea.Contains(eventData.position))
                {
                    resultAppendList.Add(new RaycastResult { gameObject = gameObject, module = this });
                }
            }
        }
    }
}
