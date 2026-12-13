using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class CameraBoundsMathTests
    {
        private const float FieldOfView = 40f;
        private const float Distance = 10f;
        private const float Tolerance = 0.001f;

        // 2 * 10 * tan(20 degrees)
        private const float ExpectedHeight = 7.2794f;

        [TestCase(16f, 9f, 12.9412f)]
        [TestCase(19.5f, 9f, 15.7720f)]
        [TestCase(20f, 9f, 16.1765f)]
        public void VisibleRectMatchesTheScreenShape(float width, float height, float expectedWidth)
        {
            Rect rect = CameraBoundsMath.VisibleRect(FieldOfView, width / height, Distance, Vector2.zero);

            Assert.That(rect.height, Is.EqualTo(ExpectedHeight).Within(Tolerance));
            Assert.That(rect.width, Is.EqualTo(expectedWidth).Within(Tolerance));
            Assert.That(rect.center.x, Is.Zero.Within(Tolerance));
            Assert.That(rect.center.y, Is.Zero.Within(Tolerance));
        }

        [Test]
        public void VisibleRectFollowsTheCamera()
        {
            Rect rect = CameraBoundsMath.VisibleRect(FieldOfView, 2f, Distance, new Vector2(3f, -1f));
            Assert.That(rect.center.x, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(rect.center.y, Is.EqualTo(-1f).Within(Tolerance));
        }

        [Test]
        public void FullSafeAreaChangesNothing()
        {
            var visible = new Rect(-8f, -4f, 16f, 8f);
            Rect safe = CameraBoundsMath.SafeRect(visible, new Rect(0f, 0f, 2000f, 1000f), new Vector2(2000f, 1000f));
            AssertEdges(safe, -8f, -4f, 8f, 4f);
        }

        [Test]
        public void NotchAndHomeBarShrinkTheRightEdges()
        {
            // 100 px notch on the left and a 50 px bar at the bottom of a 2000 x 1000 screen.
            var visible = new Rect(-8f, -4f, 16f, 8f);
            Rect safe = CameraBoundsMath.SafeRect(visible, new Rect(100f, 50f, 1900f, 950f), new Vector2(2000f, 1000f));
            AssertEdges(safe, -7.2f, -3.6f, 8f, 4f);
        }

        [Test]
        public void ScreenWithNoSizeReturnsTheVisibleRect()
        {
            var visible = new Rect(-8f, -4f, 16f, 8f);
            Assert.That(CameraBoundsMath.SafeRect(visible, Rect.zero, Vector2.zero), Is.EqualTo(visible));
        }

        private static void AssertEdges(Rect rect, float left, float bottom, float right, float top)
        {
            Assert.That(rect.xMin, Is.EqualTo(left).Within(Tolerance), "left");
            Assert.That(rect.yMin, Is.EqualTo(bottom).Within(Tolerance), "bottom");
            Assert.That(rect.xMax, Is.EqualTo(right).Within(Tolerance), "right");
            Assert.That(rect.yMax, Is.EqualTo(top).Within(Tolerance), "top");
        }
    }
}
