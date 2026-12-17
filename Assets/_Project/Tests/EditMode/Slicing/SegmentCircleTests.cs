using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    public sealed class SegmentCircleTests
    {
        private const double Tolerance = 1e-9;

        [Test]
        public void ASegmentThroughTheMiddleEntersAndLeaves()
        {
            SegmentCircleHit hit = SegmentCircle.Test(-2, 0, 2, 0, 1);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.StartsInside, Is.False);
            Assert.That(hit.EndsInside, Is.False);
            Assert.That(hit.EntryT, Is.EqualTo(0.25).Within(Tolerance));
            Assert.That(hit.ExitT, Is.EqualTo(0.75).Within(Tolerance));
        }

        [Test]
        public void ASegmentThroughAChordOffCentreEntersAndLeavesAtTheChord()
        {
            // At height 0.6 a circle of radius 1 is 0.8 either side of the middle.
            SegmentCircleHit hit = SegmentCircle.Test(-2, 0.6, 2, 0.6, 1);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.EntryT, Is.EqualTo((2d - 0.8) / 4d).Within(Tolerance));
            Assert.That(hit.ExitT, Is.EqualTo((2d + 0.8) / 4d).Within(Tolerance));
        }

        [Test]
        public void ATangentTouchIsAMiss()
        {
            SegmentCircleHit hit = SegmentCircle.Test(-2, 1, 2, 1, 1);

            Assert.That(hit.Intersects, Is.False);
        }

        [Test]
        public void AnInchOverTheTangentIsAHit()
        {
            Assert.That(SegmentCircle.Test(-2, 0.9999, 2, 0.9999, 1).Intersects, Is.True);
            Assert.That(SegmentCircle.Test(-2, 1.0001, 2, 1.0001, 1).Intersects, Is.False);
        }

        [Test]
        public void ASegmentThatStartsInsideEntersAtItsStart()
        {
            SegmentCircleHit hit = SegmentCircle.Test(0, 0, 3, 0, 1);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.StartsInside, Is.True);
            Assert.That(hit.EndsInside, Is.False);
            Assert.That(hit.EntryT, Is.Zero);
            Assert.That(hit.ExitT, Is.EqualTo(1d / 3d).Within(Tolerance));
        }

        [Test]
        public void ASegmentThatEndsInsideLeavesAtItsEnd()
        {
            SegmentCircleHit hit = SegmentCircle.Test(-3, 0, 0, 0, 1);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.StartsInside, Is.False);
            Assert.That(hit.EndsInside, Is.True);
            Assert.That(hit.EntryT, Is.EqualTo(2d / 3d).Within(Tolerance));
            Assert.That(hit.ExitT, Is.EqualTo(1d));
        }

        [Test]
        public void ASegmentEntirelyInsideStartsAndEndsInside()
        {
            SegmentCircleHit hit = SegmentCircle.Test(-0.3, 0.1, 0.3, -0.1, 1);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.StartsInside, Is.True);
            Assert.That(hit.EndsInside, Is.True);
            Assert.That(hit.EntryT, Is.Zero);
            Assert.That(hit.ExitT, Is.EqualTo(1d));
        }

        [Test]
        public void AZeroLengthSegmentNeverHitsButSaysWhetherItIsInside()
        {
            SegmentCircleHit inside = SegmentCircle.Test(0.2, 0.2, 0.2, 0.2, 1);
            SegmentCircleHit outside = SegmentCircle.Test(2, 2, 2, 2, 1);

            Assert.That(inside.Intersects, Is.False);
            Assert.That(inside.StartsInside && inside.EndsInside, Is.True);
            Assert.That(outside.Intersects, Is.False);
            Assert.That(outside.StartsInside || outside.EndsInside, Is.False);
        }

        [Test]
        public void AVeryLongSegmentIsStillExact()
        {
            const double Reach = 1e6;
            double chord = System.Math.Sqrt(0.25 - (0.25 * 0.25));

            SegmentCircleHit hit = SegmentCircle.Test(-Reach, 0.25, Reach, 0.25, 0.5);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.EntryT * 2 * Reach - Reach, Is.EqualTo(-chord).Within(1e-6));
            Assert.That(hit.ExitT * 2 * Reach - Reach, Is.EqualTo(chord).Within(1e-6));
        }

        [Test]
        public void AVeryLongSegmentThatPassesFarAwayMisses()
        {
            Assert.That(SegmentCircle.Test(-1e6, 0.5001, 1e6, 0.5001, 0.5).Intersects, Is.False);
            Assert.That(SegmentCircle.Test(1e6, 3, 2e6, 3, 0.5).Intersects, Is.False);
        }

        [Test]
        public void ASegmentThatStopsShortOrStartsBeyondMisses()
        {
            Assert.That(SegmentCircle.Test(-5, 0, -1.5, 0, 1).Intersects, Is.False, "Stops short.");
            Assert.That(SegmentCircle.Test(1.5, 0, 5, 0, 1).Intersects, Is.False, "Starts beyond and moves away.");
        }

        [Test]
        public void ASegmentThatOnlyReachesTheEdgeIsAMiss()
        {
            Assert.That(SegmentCircle.Test(-3, 0, -1, 0, 1).Intersects, Is.False);
            Assert.That(SegmentCircle.Test(1, 0, 3, 0, 1).Intersects, Is.False);
        }

        [Test]
        public void ReversingASegmentMirrorsTheFractions()
        {
            SegmentCircleHit forward = SegmentCircle.Test(-3, 0.4, 2.5, -0.3, 0.9);
            SegmentCircleHit backward = SegmentCircle.Test(2.5, -0.3, -3, 0.4, 0.9);

            Assert.That(forward.Intersects && backward.Intersects, Is.True);
            Assert.That(backward.EntryT, Is.EqualTo(1d - forward.ExitT).Within(Tolerance));
            Assert.That(backward.ExitT, Is.EqualTo(1d - forward.EntryT).Within(Tolerance));
        }

        [Test]
        public void TheCircleMayBeAnywhere()
        {
            SegmentCircleHit moved = SegmentCircle.Test(new Vector2(8, 5), new Vector2(12, 5), new Vector2(10, 5), 1f);
            SegmentCircleHit origin = SegmentCircle.Test(-2, 0, 2, 0, 1);

            Assert.That(moved.EntryT, Is.EqualTo(origin.EntryT).Within(1e-6));
            Assert.That(moved.ExitT, Is.EqualTo(origin.ExitT).Within(1e-6));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        public void ACircleWithNoRadiusNeverHits(double radius)
        {
            Assert.That(SegmentCircle.Test(-2, 0, 2, 0, radius).Intersects, Is.False);
        }

        [Test]
        public void NotANumberOrInfinityNeverHitsAndNeverThrows()
        {
            Assert.That(SegmentCircle.Test(double.NaN, 0, 2, 0, 1).Intersects, Is.False);
            Assert.That(SegmentCircle.Test(-2, 0, double.PositiveInfinity, 0, 1).Intersects, Is.False);
        }
    }
}
