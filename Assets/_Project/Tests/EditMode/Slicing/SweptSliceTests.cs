using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;
using Random = System.Random;

namespace SliceRush.Tests.EditMode
{
    /// <summary>A fast blade and a fast fruit must not be able to pass through each other between two frames.</summary>
    public sealed class SweptSliceTests
    {
        private const float Radius = 0.5f;

        [Test]
        public void AFruitMovingTwoUnitsAndABladeMovingFiveInOppositeDirectionsStillMeet()
        {
            var fruitFrom = new Vector2(-1f, 0f);
            var fruitTo = new Vector2(1f, 0f);
            var bladeFrom = new Vector2(2.5f, 0f);
            var bladeTo = new Vector2(-2.5f, 0f);

            // Looking only at where they are at the two frame ends, they are 3.5 apart both times: no meeting.
            Assert.That(Vector2.Distance(bladeFrom, fruitFrom), Is.GreaterThan(Radius));
            Assert.That(Vector2.Distance(bladeTo, fruitTo), Is.GreaterThan(Radius));

            SegmentCircleHit hit = SegmentCircle.TestSwept(bladeFrom, bladeTo, fruitFrom, fruitTo, Radius);

            Assert.That(hit.Intersects, Is.True);
            Assert.That(hit.StartsInside, Is.False);
            Assert.That(hit.EndsInside, Is.False);
            // They close at 7 units per frame from 3.5 apart, so the blade is inside from 3.0 to 4.0 units of travel.
            Assert.That(hit.EntryT, Is.EqualTo(3.0 / 7.0).Within(1e-6));
            Assert.That(hit.ExitT, Is.EqualTo(4.0 / 7.0).Within(1e-6));
        }

        [Test]
        public void TheSameHoldsInEveryDirectionOfTravel()
        {
            for (int degrees = 0; degrees < 360; degrees += 15)
            {
                Vector2 along = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
                Vector2 centre = new Vector2(3f, -1f);

                SegmentCircleHit hit = SegmentCircle.TestSwept(
                    centre + (along * 2.5f), centre - (along * 2.5f), centre - along, centre + along, Radius);

                Assert.That(hit.Intersects, Is.True, $"Missed at {degrees} degrees.");
            }
        }

        [Test]
        public void TheyDoNotHitWhenTheyCrossAtDifferentTimes()
        {
            // The blade passes the fruit's height when the fruit is still 0.8 to one side, then the fruit arrives
            // after the blade has gone.
            var fruitFrom = new Vector2(-1f, 0f);
            var fruitTo = new Vector2(1f, 0f);
            var bladeFrom = new Vector2(0.8f, 2.5f);
            var bladeTo = new Vector2(0.8f, -2.5f);

            SegmentCircleHit swept = SegmentCircle.TestSwept(bladeFrom, bladeTo, fruitFrom, fruitTo, Radius);
            // Checking the blade's line against only the fruit's final place would wrongly say hit.
            SegmentCircleHit againstTheEnd = SegmentCircle.Test(bladeFrom, bladeTo, fruitTo, Radius);

            Assert.That(swept.Intersects, Is.False);
            Assert.That(againstTheEnd.Intersects, Is.True);
        }

        [Test]
        public void AStationaryFruitIsPlainSegmentVersusCircle()
        {
            var fruit = new Vector2(1f, 2f);
            var from = new Vector2(-3f, 2.2f);
            var to = new Vector2(4f, 2.2f);

            SegmentCircleHit swept = SegmentCircle.TestSwept(from, to, fruit, fruit, Radius);
            SegmentCircleHit plain = SegmentCircle.Test(from, to, fruit, Radius);

            Assert.That(swept.EntryT, Is.EqualTo(plain.EntryT));
            Assert.That(swept.ExitT, Is.EqualTo(plain.ExitT));
        }

        [Test]
        public void ItAgreesWithAFineBruteForceOnFiveThousandRandomFrames()
        {
            const int Cases = 5000;
            const int Steps = 2000;
            var random = new Random(8675309);
            int hits = 0;
            for (int i = 0; i < Cases; i++)
            {
                Vector2 fruitFrom = RandomPoint(random, 4f);
                Vector2 fruitTo = fruitFrom + RandomPoint(random, 3f);
                Vector2 bladeFrom = RandomPoint(random, 6f);
                Vector2 bladeTo = RandomPoint(random, 6f);
                float radius = 0.2f + ((float)random.NextDouble() * 0.7f);

                SegmentCircleHit hit = SegmentCircle.TestSwept(bladeFrom, bladeTo, fruitFrom, fruitTo, radius);

                // Walk the frame in tiny steps and find the first moment the blade point is inside the fruit.
                double firstInside = -1d;
                double nearest = double.MaxValue;
                for (int step = 0; step <= Steps; step++)
                {
                    float t = step / (float)Steps;
                    float distance = Vector2.Distance(Vector2.Lerp(bladeFrom, bladeTo, t), Vector2.Lerp(fruitFrom, fruitTo, t));
                    nearest = System.Math.Min(nearest, distance);
                    if (firstInside < 0d && distance < radius)
                    {
                        firstInside = t;
                    }
                }

                // Relative speed of the two, which is how far the blade moves against the fruit in one step.
                double slack = (bladeTo - bladeFrom - (fruitTo - fruitFrom)).magnitude / Steps;
                if (hit.Intersects)
                {
                    hits++;
                    Assert.That(nearest, Is.LessThanOrEqualTo(radius + slack + 1e-4), $"Case {i}: swept hit, brute force found no overlap.");
                    if (firstInside >= 0d)
                    {
                        Assert.That(hit.EntryT, Is.EqualTo(firstInside).Within((1d / Steps) + 1e-4), $"Case {i}: entry time.");
                    }
                }
                else
                {
                    Assert.That(firstInside, Is.LessThan(0d), $"Case {i}: swept missed, brute force found the blade inside the fruit at {firstInside}.");
                }
            }

            Assert.That(hits, Is.GreaterThan(Cases / 20), "The random cases should include plenty of hits.");
            Assert.That(hits, Is.LessThan(Cases * 19 / 20), "The random cases should include plenty of misses.");
        }

        private static Vector2 RandomPoint(Random random, float reach)
        {
            return new Vector2(
                ((float)random.NextDouble() * 2f - 1f) * reach,
                ((float)random.NextDouble() * 2f - 1f) * reach);
        }
    }
}
