using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.EditorTools;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class PolygonTriangulatorTests
    {
        private static readonly Vector2[] Square =
        {
            new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
        };

        // An L: 3 square units, with an inward corner.
        private static readonly Vector2[] LShape =
        {
            new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 1), new Vector2(1, 1), new Vector2(1, 2), new Vector2(0, 2)
        };

        [Test]
        public void ASquareMakesTwoTrianglesThatFillIt()
        {
            var triangles = new List<int>();

            bool clean = PolygonTriangulator.Triangulate(Square, triangles);

            Assert.That(clean, Is.True);
            Assert.That(triangles.Count, Is.EqualTo(6));
            Assert.That(TotalArea(Square, triangles), Is.EqualTo(1f).Within(1e-5f));
            AssertAllAnticlockwise(Square, triangles);
        }

        [Test]
        public void ASquareRunningTheOtherWayRoundGivesTheSameFilling()
        {
            Vector2[] reversed = { Square[3], Square[2], Square[1], Square[0] };
            var triangles = new List<int>();

            bool clean = PolygonTriangulator.Triangulate(reversed, triangles);

            Assert.That(clean, Is.True);
            Assert.That(TotalArea(reversed, triangles), Is.EqualTo(1f).Within(1e-5f));
            AssertAllAnticlockwise(reversed, triangles);
        }

        [Test]
        public void AnOutlineThatCurvesInwardsIsFilledWithoutCoveringTheDent()
        {
            var triangles = new List<int>();

            bool clean = PolygonTriangulator.Triangulate(LShape, triangles);

            Assert.That(clean, Is.True);
            Assert.That(triangles.Count, Is.EqualTo(12), "A six sided outline needs four triangles.");
            Assert.That(TotalArea(LShape, triangles), Is.EqualTo(3f).Within(1e-5f), "Covering the dent would give 4.");
            AssertAllAnticlockwise(LShape, triangles);
        }

        [Test]
        public void AStarWithTenCornersIsFilledExactly()
        {
            var star = new Vector2[10];
            for (int i = 0; i < star.Length; i++)
            {
                float radius = i % 2 == 0 ? 1f : 0.4f;
                float angle = i * 36f * Mathf.Deg2Rad;
                star[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            var triangles = new List<int>();
            bool clean = PolygonTriangulator.Triangulate(star, triangles);

            Assert.That(clean, Is.True);
            Assert.That(triangles.Count / 3, Is.EqualTo(8));
            Assert.That(TotalArea(star, triangles), Is.EqualTo(Mathf.Abs(PolygonTriangulator.SignedArea(star))).Within(1e-4f));
            AssertAllAnticlockwise(star, triangles);
        }

        [Test]
        public void ACircleOfSixtyFourCornersMakesSixtyTwoTriangles()
        {
            var circle = new Vector2[64];
            for (int i = 0; i < circle.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / circle.Length;
                circle[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            var triangles = new List<int>();
            bool clean = PolygonTriangulator.Triangulate(circle, triangles);

            Assert.That(clean, Is.True);
            Assert.That(triangles.Count / 3, Is.EqualTo(62));
            Assert.That(TotalArea(circle, triangles), Is.EqualTo(PolygonTriangulator.SignedArea(circle)).Within(1e-4f));
        }

        [Test]
        public void FewerThanThreeCornersOrNoAreaGivesNothing()
        {
            var triangles = new List<int>();

            Assert.That(PolygonTriangulator.Triangulate(new[] { Vector2.zero, Vector2.one }, triangles), Is.False);
            Assert.That(PolygonTriangulator.Triangulate(new[] { Vector2.zero, Vector2.one, new Vector2(2, 2) }, triangles), Is.False);
            Assert.That(triangles, Is.Empty);
        }

        private static float TotalArea(Vector2[] polygon, List<int> triangles)
        {
            float total = 0f;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                total += Area(polygon[triangles[i]], polygon[triangles[i + 1]], polygon[triangles[i + 2]]);
            }

            return total;
        }

        private static void AssertAllAnticlockwise(Vector2[] polygon, List<int> triangles)
        {
            for (int i = 0; i < triangles.Count; i += 3)
            {
                float area = Area(polygon[triangles[i]], polygon[triangles[i + 1]], polygon[triangles[i + 2]]);
                Assert.That(area, Is.GreaterThan(0f), $"Triangle {i / 3} is clockwise or flat.");
            }
        }

        // Positive for anticlockwise.
        private static float Area(Vector2 a, Vector2 b, Vector2 c)
        {
            return (((b.x - a.x) * (c.y - a.y)) - ((b.y - a.y) * (c.x - a.x))) * 0.5f;
        }
    }
}
