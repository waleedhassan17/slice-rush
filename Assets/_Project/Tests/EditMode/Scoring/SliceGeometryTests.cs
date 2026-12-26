using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class SliceGeometryTests
    {
        [Test]
        public void ALineThroughTheCentreIsZeroAway()
        {
            Assert.That(SliceGeometry.CenterOffset(new Vector2(-0.5f, 0f), new Vector2(0.5f, 0f)), Is.EqualTo(0f).Within(1e-6f));
        }

        [Test]
        public void AParallelChordIsItsOwnDistanceAway()
        {
            float offset = SliceGeometry.CenterOffset(new Vector2(-0.4f, 0.1f), new Vector2(0.4f, 0.1f));

            Assert.That(offset, Is.EqualTo(0.1f).Within(1e-6f));
        }

        [Test]
        public void ADiagonalChordIsMeasuredAcross()
        {
            // The line y = x + 1 passes 1 / sqrt(2) from the origin.
            float offset = SliceGeometry.CenterOffset(new Vector2(-2f, -1f), new Vector2(2f, 3f));

            Assert.That(offset, Is.EqualTo(1f / Mathf.Sqrt(2f)).Within(1e-5f));
        }

        [Test]
        public void ASwipeThatStopsShortIsMeasuredToItsNearestPointNotTheLineThroughIt()
        {
            // The line through these points would pass through the centre, but the swipe never reaches it.
            float offset = SliceGeometry.CenterOffset(new Vector2(0.4f, 0f), new Vector2(0.2f, 0f));

            Assert.That(offset, Is.EqualTo(0.2f).Within(1e-6f));
        }

        [Test]
        public void APathOfNoLengthIsTheDistanceToItsPoint()
        {
            Assert.That(SliceGeometry.CenterOffset(new Vector2(0.3f, 0.4f), new Vector2(0.3f, 0.4f)), Is.EqualTo(0.5f).Within(1e-6f));
        }

        [Test]
        public void TheOrderOfTheTwoPointsDoesNotMatter()
        {
            var a = new Vector2(-0.4f, 0.12f);
            var b = new Vector2(0.4f, 0.12f);

            Assert.That(SliceGeometry.CenterOffset(a, b), Is.EqualTo(SliceGeometry.CenterOffset(b, a)).Within(1e-7f));
        }

        [Test]
        public void ASliceResultKeepsTheOffsetAndSaysWhenItIsUnknown()
        {
            SliceResult known = SliceResult.Create(Vector2.zero, Vector2.right, Vector2.right, 1, 0d, 0.07f);
            SliceResult unknown = SliceResult.Create(Vector2.zero, Vector2.right, Vector2.right, 1, 0d);

            Assert.That(known.HasCenterOffset, Is.True);
            Assert.That(known.CenterOffset, Is.EqualTo(0.07f));
            Assert.That(unknown.HasCenterOffset, Is.False);
            Assert.That(unknown.CenterOffset, Is.EqualTo(-1f));
            Assert.That(default(SliceResult).HasCenterOffset, Is.False, "A result nobody filled in does not claim a perfect cut.");
        }
    }
}
