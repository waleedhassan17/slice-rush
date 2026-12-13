using System.Runtime.InteropServices;
using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SliceRush.Tests.EditMode
{
    public sealed class BladeRibbonTests
    {
        private const float Lifetime = 0.2f;
        private const float MaxWidth = 0.4f;
        private const float MinWidth = 0.05f;
        private const double Interval = 0.01;

        private BladePointBuffer _points;
        private BladeRibbon _ribbon;
        private Gradient _gradient;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _points = new BladePointBuffer();
            _ribbon = new BladeRibbon();
            _gradient = new Gradient();
            _now = 10d;
        }

        [Test]
        public void TheTrailTapersFromTheFingerToTheTail()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 10);
            Build();

            // Row 0 is the rounded tip, and row 1 is at the finger.
            Assert.That(WidthOfRow(1), Is.EqualTo(MaxWidth).Within(0.001f));
            Assert.That(WidthOfRow(RowCount - 1), Is.EqualTo(MinWidth).Within(0.001f));
            for (int row = 2; row < RowCount; row++)
            {
                Assert.That(WidthOfRow(row), Is.LessThan(WidthOfRow(row - 1)), $"Row {row}");
            }
        }

        [Test]
        public void TheTrailFadesFromTheFingerToNothingAtTheTail()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 10);
            Build();

            Assert.That(AlphaOfRow(1), Is.EqualTo(255));
            Assert.That(AlphaOfRow(RowCount - 1), Is.Zero);
            for (int row = 2; row < RowCount; row++)
            {
                Assert.That(AlphaOfRow(row), Is.LessThanOrEqualTo(AlphaOfRow(row - 1)), $"Row {row}");
            }
        }

        [Test]
        public void UvsRunAlongAndAcrossTheTrail()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 5);
            Build();

            float pieces = 4 * BladeRibbon.PiecesPerPoint;
            for (int row = 1; row < RowCount; row++)
            {
                Vector3 left = _ribbon.Vertices[row * 2].Uv;
                Vector3 right = _ribbon.Vertices[(row * 2) + 1].Uv;
                Assert.That(left.x, Is.EqualTo((row - 1) / pieces).Within(0.001f), $"Row {row}");
                Assert.That(new[] { left.y, right.y }, Is.EqualTo(new[] { 0f, 1f }));
                Assert.That(left.z, Is.Zero);
            }

            Assert.That(_ribbon.Vertices[0].Uv.z, Is.EqualTo(1f), "The rounded tip.");
        }

        [Test]
        public void NoTriangleJoinsTwoSwipes()
        {
            AddSwipe(1, new Vector2(-5f, 0f), Vector2.right, 5);
            AddSwipe(2, new Vector2(5f, 3f), Vector2.right, 5);
            Build();

            Assert.That(_ribbon.IndexCount, Is.EqualTo(2 * IndicesPerStrip(points: 5)));
            for (int i = 0; i < _ribbon.IndexCount; i += 3)
            {
                float a = _ribbon.Vertices[_ribbon.Indices[i]].Position.x;
                float b = _ribbon.Vertices[_ribbon.Indices[i + 1]].Position.x;
                float c = _ribbon.Vertices[_ribbon.Indices[i + 2]].Position.x;
                Assert.That(Mathf.Max(a, b, c) - Mathf.Min(a, b, c), Is.LessThan(2f), $"Triangle {i / 3}");
            }
        }

        [Test]
        public void ATapDrawsNothing()
        {
            _points.Add(new BladePoint(Vector2.zero, _now, 1));
            Build();
            Assert.That(_ribbon.IndexCount, Is.Zero);
        }

        [Test]
        public void TheWholeTrailDisappearsAfterItsLifetime()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 10);
            _now += Lifetime + 0.001;
            Build();
            Assert.That(_ribbon.IndexCount, Is.Zero);
        }

        [Test]
        public void TheTailShrinksSmoothlyBetweenPoints()
        {
            // One point every 0.1 s, one unit apart, so the 0.2 s trail is always two units long.
            for (int i = 0; i <= 5; i++)
            {
                _points.Add(new BladePoint(new Vector2(i, 0f), _now + (i * 0.1), 1));
            }

            _now += 0.5;
            Build();
            Assert.That(TailX(), Is.EqualTo(3f).Within(0.001f));

            _now += 0.05;
            Build();
            Assert.That(TailX(), Is.EqualTo(3.5f).Within(0.001f));
        }

        [Test]
        public void TurningStraightBackGivesValidGeometry()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 5);
            AddSwipe(1, new Vector2(3f, 0f), Vector2.left, 4);
            Build();

            for (int i = 0; i < _ribbon.VertexCount; i++)
            {
                Vector3 position = _ribbon.Vertices[i].Position;
                Assert.That(float.IsNaN(position.x + position.y + position.z), Is.False, $"Vertex {i}");
            }

            for (int row = 1; row < RowCount; row++)
            {
                Assert.That(WidthOfRow(row), Is.GreaterThan(MinWidth * 0.9f), $"Row {row}");
            }
        }

        [Test]
        public void TheTrailCurvesThroughItsPoints()
        {
            // A fast quarter turn with only four points, as a slow touchscreen would give.
            const float Radius = 4f;
            for (int i = 0; i < 4; i++)
            {
                _now += Interval;
                float angle = i * 30f * Mathf.Deg2Rad;
                _points.Add(new BladePoint(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius, _now, 1));
            }

            Build();

            for (int row = 1; row < RowCount; row++)
            {
                // Straight lines between the points would cut inside the circle by 0.14.
                Vector3 centre = (_ribbon.Vertices[row * 2].Position + _ribbon.Vertices[(row * 2) + 1].Position) * 0.5f;
                Assert.That(centre.magnitude, Is.EqualTo(Radius).Within(0.04f), $"Row {row}");
            }
        }

        [Test]
        public void AFingerThatStopsDoesNotCrumpleTheTip()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 10);
            Vector2[] tremble = { new Vector2(0.004f, 0.003f), new Vector2(0.001f, -0.004f), new Vector2(0.005f, 0.002f) };
            foreach (Vector2 offset in tremble)
            {
                _now += Interval;
                _points.Add(new BladePoint(new Vector2(9f, 0f) + offset, _now, 1));
            }

            Build();

            for (int row = 0; row < RowCount; row++)
            {
                // The swipe goes right, so the first vertex of each row must stay above the second.
                Vector3 across = _ribbon.Vertices[row * 2].Position - _ribbon.Vertices[(row * 2) + 1].Position;
                Assert.That(across.normalized.y, Is.GreaterThan(0.9f), $"Row {row} is twisted.");
            }
        }

        [Test]
        public void ATremblingFingerDrawsNothing()
        {
            for (int i = 0; i < 12; i++)
            {
                _now += Interval;
                _points.Add(new BladePoint(new Vector2(0.003f * (i % 2), 0.002f * (i % 3)), _now, 1));
            }

            Build();
            Assert.That(_ribbon.IndexCount, Is.Zero);
        }

        [Test]
        public void AFullBufferFitsTheBuffers()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, BladePointBuffer.Capacity);
            _ribbon.Build(_points, _now, 10f, MaxWidth, MinWidth, _gradient);
            Assert.That(_ribbon.IndexCount, Is.EqualTo(IndicesPerStrip(BladePointBuffer.Capacity)));
            Assert.That(_ribbon.IndexCount, Is.LessThanOrEqualTo(BladeRibbon.MaxIndices));
        }

        [Test]
        public void TheBusiestTrailFitsTheBuffers()
        {
            // Sixteen swipes of two points each: the most rows a full buffer can produce.
            for (int swipe = 1; swipe <= 16; swipe++)
            {
                AddSwipe(swipe, new Vector2(swipe, 0f), Vector2.up, 2);
            }

            _now = _points[BladePointBuffer.Capacity - 1].Time + Lifetime + 0.0001;
            Assert.That(Build, Throws.Nothing);
            Assert.That(_ribbon.VertexCount, Is.LessThanOrEqualTo(BladeRibbon.MaxVertices));
            Assert.That(_ribbon.IndexCount, Is.EqualTo(16 * IndicesPerStrip(points: 2)));
        }

        [Test]
        public void TheVertexLayoutMatchesTheStruct()
        {
            int size = 0;
            foreach (VertexAttributeDescriptor attribute in BladeRibbonVertex.Layout)
            {
                size += attribute.dimension * (attribute.format == VertexAttributeFormat.UNorm8 ? 1 : 4);
            }

            Assert.That(size, Is.EqualTo(Marshal.SizeOf<BladeRibbonVertex>()));
        }

        [Test]
        public void BuildingDoesNotAllocate()
        {
            AddSwipe(1, Vector2.zero, Vector2.right, 10);
            AddSwipe(2, Vector2.zero, Vector2.up, 10);
            Build();
            Assert.That(() => Build(), Is.Not.AllocatingGCMemory());
        }

        private int RowCount => _ribbon.VertexCount / 2;

        // Two triangles for every piece between points, and two for the rounded tip.
        private static int IndicesPerStrip(int points)
        {
            return (((points - 1) * BladeRibbon.PiecesPerPoint) + 1) * 6;
        }

        // Adds points one unit apart, and leaves the clock at the last one.
        private void AddSwipe(int swipeId, Vector2 start, Vector2 direction, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _now += Interval;
                _points.Add(new BladePoint(start + (direction * i), _now, swipeId));
            }
        }

        private void Build()
        {
            _ribbon.Build(_points, _now, Lifetime, MaxWidth, MinWidth, _gradient);
        }

        private float WidthOfRow(int row)
        {
            return Vector3.Distance(_ribbon.Vertices[row * 2].Position, _ribbon.Vertices[(row * 2) + 1].Position);
        }

        private int AlphaOfRow(int row)
        {
            return _ribbon.Vertices[row * 2].Color.a;
        }

        private float TailX()
        {
            return _ribbon.Vertices[_ribbon.VertexCount - 1].Position.x;
        }
    }
}
