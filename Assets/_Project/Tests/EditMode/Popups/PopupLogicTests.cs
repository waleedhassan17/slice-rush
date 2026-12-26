using NUnit.Framework;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.EditMode
{
    /// <summary>The words, the motion and the layout of score popups. All of it is pure, so it is checked without a scene.</summary>
    public sealed class PopupLogicTests
    {
        private static readonly PopupRect Screen = new PopupRect(-8f, -4.5f, 8f, 4.5f);
        private const float Padding = 0.08f;

        // What the shipped styles look like: a CLEAN CUT is 9 letters in font size 4.2, rising 0.9 over a second.
        private static readonly PopupSpec Spec = new PopupSpec(1f, 0.9f, 0.4f, 0.2f, 0.25f);

        // ---- The words ----

        [Test]
        public void TheWordsAreWrittenAsTheDesignSaysThem()
        {
            var text = new PopupText();
            Assert.That(text.Points(12).ToString(), Is.EqualTo("+12"));
            Assert.That(text.Points(1).ToString(), Is.EqualTo("+1"));
            Assert.That(text.CleanCut().ToString(), Is.EqualTo("CLEAN CUT"));
            Assert.That(text.PerfectEdge().ToString(), Is.EqualTo("PERFECT EDGE"), "The 15 points are in the cut's own popup.");
            Assert.That(text.Chain(5, 8).ToString(), Is.EqualTo("SLICE CHAIN x5 +8"));
            Assert.That(text.Chain(12, 34).ToString(), Is.EqualTo("SLICE CHAIN x12 +34"));
            Assert.That(text.Chain(3, 0).ToString(), Is.EqualTo("SLICE CHAIN x3"), "No bonus, no plus.");
        }

        [TestCase(1f, "STREAK x1")]
        [TestCase(1.5f, "STREAK x1.5")]
        [TestCase(2f, "STREAK x2")]
        [TestCase(2.5f, "STREAK x2.5")]
        [TestCase(2.25f, "STREAK x2.25")]
        public void TheStreakShowsItsMultiplierWithoutTrailingZeros(float multiplier, string expected)
        {
            Assert.That(new PopupText().Streak(multiplier).ToString(), Is.EqualTo(expected));
        }

        [Test]
        public void TheTextReusesItsBufferAndStopsAtItsCapacity()
        {
            var text = new PopupText();
            char[] buffer = text.Buffer;
            text.Points(5);
            text.Chain(3, 3);
            Assert.That(text.Buffer, Is.SameAs(buffer), "Nothing is allocated to write a popup.");

            for (int i = 0; i < 20; i++)
            {
                text.Append("SLICE CHAIN");
            }

            Assert.That(text.Length, Is.EqualTo(PopupText.Capacity), "Too long is cut off, not an error.");
        }

        [Test]
        public void ClearEmptiesTheText()
        {
            var text = new PopupText().Points(99);
            Assert.That(text.Clear().Length, Is.Zero);
            Assert.That(text.ToString(), Is.Empty);
        }

        [Test]
        public void ANegativeNumberKeepsItsSign()
        {
            Assert.That(new PopupText().Append(-42).ToString(), Is.EqualTo("-42"));
            Assert.That(new PopupText().Append(0).ToString(), Is.EqualTo("0"));
        }

        // ---- The motion ----

        [Test]
        public void ThePopPunchesPastFullSizeThenSettlesAndShrinksAway()
        {
            const float lifetime = 1f;
            const float punch = 0.4f;
            const float punchSeconds = 0.2f;
            const float exit = 0.25f;

            float start = PopupMotion.Scale(0f, lifetime, punch, punchSeconds, exit);
            Assert.That(start, Is.LessThan(1f), "It starts small.");

            float biggest = 0f;
            for (float age = 0f; age < punchSeconds; age += 0.005f)
            {
                biggest = Mathf.Max(biggest, PopupMotion.Scale(age, lifetime, punch, punchSeconds, exit));
            }

            Assert.That(biggest, Is.EqualTo(1f + punch).Within(0.02f), "It overshoots by the punch.");
            Assert.That(PopupMotion.Scale(0.5f, lifetime, punch, punchSeconds, exit), Is.EqualTo(1f), "Then it rests at full size.");
            Assert.That(PopupMotion.Scale(lifetime, lifetime, punch, punchSeconds, exit), Is.Zero, "And it is gone at the end.");
        }

        [Test]
        public void TheShrinkOutOnlyGoesDownAndNeverBelowZero()
        {
            float previous = float.MaxValue;
            for (float age = 0.75f; age <= 1.1f; age += 0.01f)
            {
                float scale = PopupMotion.Scale(age, 1f, 0.4f, 0.2f, 0.25f);
                Assert.That(scale, Is.GreaterThanOrEqualTo(0f));
                Assert.That(scale, Is.LessThanOrEqualTo(previous + 1e-5f), $"The shrink-out grows at {age:0.00}.");
                previous = scale;
            }
        }

        [Test]
        public void TheRiseStartsAtNothingEndsAtTheDistanceAndNeverGoesBack()
        {
            Assert.That(PopupMotion.Rise(0f, 0.9f, 0.8f), Is.Zero);
            Assert.That(PopupMotion.Rise(0.9f, 0.9f, 0.8f), Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(PopupMotion.Rise(5f, 0.9f, 0.8f), Is.EqualTo(0.8f).Within(1e-5f), "It stops at the distance.");

            float previous = -1f;
            for (float age = 0f; age <= 0.9f; age += 0.01f)
            {
                float rise = PopupMotion.Rise(age, 0.9f, 0.8f);
                Assert.That(rise, Is.GreaterThanOrEqualTo(previous));
                previous = rise;
            }
        }

        // ---- The layout ----

        [Test]
        public void RectanglesThatOnlyTouchDoNotOverlap()
        {
            var a = new PopupRect(0f, 0f, 1f, 1f);
            var b = new PopupRect(1f, 0f, 2f, 1f);
            Assert.That(a.Overlaps(b), Is.False);
            Assert.That(a.Overlaps(b, 0.1f), Is.True, "But they are too close once there is padding.");
            Assert.That(a.Overlaps(new PopupRect(0.5f, 0.5f, 1.5f, 1.5f)), Is.True);
        }

        [Test]
        public void TheEstimatedSizeGrowsWithTheTextAndTheFont()
        {
            Vector2 small = PopupLayout.EstimateSize(3, 4f);
            Assert.That(PopupLayout.EstimateSize(9, 4f).x, Is.GreaterThan(small.x));
            Assert.That(PopupLayout.EstimateSize(3, 6f).x, Is.GreaterThan(small.x));
            Assert.That(PopupLayout.EstimateSize(3, 6f).y, Is.GreaterThan(small.y));
            Assert.That(PopupLayout.EstimateSize(0, 4f).x, Is.GreaterThan(0f), "An empty text still has a size.");
        }

        [Test]
        public void ATrackRisesSwellsAndEnds()
        {
            var track = new PopupTrack(new Vector2(1f, 2f), new Vector2(2f, 0.5f), 0f, Spec);
            Assert.That(track.TryGetBox(0f, out PopupRect atStart), Is.True);
            Assert.That(track.TryGetBox(0.5f, out PopupRect atRest), Is.True);
            Assert.That(track.TryGetBox(0.9f, out PopupRect late), Is.True);
            Assert.That(atRest.MinY, Is.GreaterThan(atStart.MinY), "It rises.");
            Assert.That(late.MinY, Is.GreaterThan(atRest.MinY));
            Assert.That(atRest.MaxX - atRest.MinX, Is.EqualTo(2f).Within(1e-4f), "Full size at rest.");
            Assert.That(late.MaxX - late.MinX, Is.LessThan(2f), "Shrinking out at the end.");
            Assert.That(track.TryGetBox(1.0f, out _), Is.False, "It is over after its lifetime.");
            Assert.That(track.Remaining, Is.EqualTo(1f));

            var older = new PopupTrack(new Vector2(1f, 2f), new Vector2(2f, 0.5f), 0.6f, Spec);
            Assert.That(older.Remaining, Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(older.TryGetBox(0.5f, out _), Is.False, "An older one ends sooner.");
        }

        [Test]
        public void TheReachCoversEverywhereATrackWillBe()
        {
            var track = new PopupTrack(new Vector2(1f, 2f), new Vector2(2f, 0.5f), 0f, Spec);
            PopupRect reach = track.Reach;
            for (float seconds = 0f; seconds < 1f; seconds += 0.01f)
            {
                Assert.That(track.TryGetBox(seconds, out PopupRect box), Is.True);
                Assert.That(box.MinX, Is.GreaterThanOrEqualTo(reach.MinX - 1e-4f));
                Assert.That(box.MaxX, Is.LessThanOrEqualTo(reach.MaxX + 1e-4f));
                Assert.That(box.MinY, Is.GreaterThanOrEqualTo(reach.MinY - 1e-4f));
                Assert.That(box.MaxY, Is.LessThanOrEqualTo(reach.MaxY + 1e-4f));
            }
        }

        [Test]
        public void TwoPopupsThatRiseTogetherAreNotKeptApartByTheWholeRise()
        {
            // The old layout kept a popup clear of everything the other would rise through. Two that start a line apart (a line
            // being the height of a swollen popup) and rise together never meet, so they can be one line apart, not a line and a rise.
            Vector2 size = PopupLayout.EstimateSize(9, 4.2f);
            var first = new PopupTrack(Vector2.zero, size, 0f, Spec);
            float swollen = 1f + Spec.PunchScale;
            var second = new PopupTrack(new Vector2(0f, (size.y * swollen) + Padding + 0.01f), size, 0f, Spec);
            Assert.That(PopupLayout.Meet(first, second, Padding), Is.False);

            var inTheWay = new PopupTrack(new Vector2(0f, size.y * 0.5f), size, 0f, Spec);
            Assert.That(PopupLayout.Meet(first, inTheWay, Padding), Is.True);
        }

        [Test]
        public void ARisingPopupMeetsOneThatItClimbsInto()
        {
            // The later one starts above the first, but the first has a head start, and rises into it.
            Vector2 size = new Vector2(2f, 0.5f);
            var spec = new PopupSpec(2f, 1f, 0f, 0.1f, 0f);
            var low = new PopupTrack(Vector2.zero, size, 0f, spec);
            var high = new PopupTrack(new Vector2(0f, 0.8f), size, 1.9f, spec);
            Assert.That(PopupLayout.Meet(low, high, 0f), Is.False, "The older one has nearly finished and rose to where it will stay.");

            var highAndYoung = new PopupTrack(new Vector2(0f, 0.8f), size, 0f, spec);
            Assert.That(PopupLayout.Meet(low, highAndYoung, 0f), Is.False, "Both rise by the same distance, so the gap holds.");

            var highAndSlow = new PopupTrack(new Vector2(0f, 0.8f), size, 0f, new PopupSpec(2f, 0.1f, 0f, 0.1f, 0f));
            Assert.That(PopupLayout.Meet(low, highAndSlow, 0f), Is.True, "One that rises a metre meets one that hardly rises.");
        }

        // Places popups at one spot, one every 0.05 s, as a swipe through fruit does, and returns where each began.
        private static Vector2[] PlaceBurst(int count, Vector2 desired, int characters, float fontSize, PopupRect bounds, out PopupTrack[] tracks)
        {
            Vector2 size = PopupLayout.EstimateSize(characters, fontSize);
            var placed = new Vector2[count];
            var live = new PopupTrack[count];
            tracks = live;
            for (int i = 0; i < count; i++)
            {
                // The popups that are up, as they are now: each is older by the time since it was placed.
                var occupied = new PopupTrack[count];
                int up = 0;
                for (int other = 0; other < i; other++)
                {
                    float age = (i - other) * 0.05f;
                    if (age < Spec.Lifetime)
                    {
                        occupied[up++] = new PopupTrack(placed[other], size, age, Spec);
                    }
                }

                placed[i] = PopupLayout.Place(desired, size, Spec, occupied, up, bounds, Padding);
            }

            return placed;
        }

        // The most any two popups of a burst overlap at any moment, in area. Zero when they never meet.
        private static float WorstOverlap(Vector2[] placed, Vector2 size)
        {
            float worst = 0f;
            for (float time = 0f; time < 3f; time += 0.01f)
            {
                for (int i = 0; i < placed.Length; i++)
                {
                    for (int j = i + 1; j < placed.Length; j++)
                    {
                        var a = new PopupTrack(placed[i], size, time - (i * 0.05f), Spec);
                        var b = new PopupTrack(placed[j], size, time - (j * 0.05f), Spec);
                        float ageA = time - (i * 0.05f);
                        float ageB = time - (j * 0.05f);
                        if (ageA < 0f || ageB < 0f || ageA >= Spec.Lifetime || ageB >= Spec.Lifetime)
                        {
                            continue;
                        }

                        a.TryGetBox(0f, out PopupRect boxA);
                        b.TryGetBox(0f, out PopupRect boxB);
                        float width = Mathf.Min(boxA.MaxX, boxB.MaxX) - Mathf.Max(boxA.MinX, boxB.MinX);
                        float height = Mathf.Min(boxA.MaxY, boxB.MaxY) - Mathf.Max(boxA.MinY, boxB.MinY);
                        if (width > 0f && height > 0f)
                        {
                            worst = Mathf.Max(worst, width * height);
                        }
                    }
                }
            }

            return worst;
        }

        [TestCase(2)]
        [TestCase(6)]
        [TestCase(12)]
        public void PopupsPlacedAtTheSameSpotNeverMeetAtAnyMoment(int count)
        {
            Vector2 size = PopupLayout.EstimateSize(9, 4.2f);
            Vector2[] placed = PlaceBurst(count, new Vector2(0f, 1.5f), 9, 4.2f, Screen, out _);
            Assert.That(WorstOverlap(placed, size), Is.Zero, "Two popups were on top of each other at some moment: " + string.Join(" ", placed));
        }

        [Test]
        public void ANewPopupStaysNearWhereItWasAskedFor()
        {
            // Words that appear far from the fruit that earned them are no use. The second of two is about a line away (a bit more,
            // because a popup swells as it appears).
            Vector2 size = PopupLayout.EstimateSize(9, 4.2f);
            Vector2[] placed = PlaceBurst(2, new Vector2(0f, 1.5f), 9, 4.2f, Screen, out _);
            Assert.That(placed[0], Is.EqualTo(new Vector2(0f, 1.5f)), "The first goes exactly where it asked.");
            Assert.That(Vector2.Distance(placed[0], placed[1]), Is.LessThan(size.y * 2f));
        }

        [Test]
        public void SixBigWordsAtOnePointStayInAColumnAroundIt()
        {
            Vector2 size = PopupLayout.EstimateSize(9, 4.2f);
            Vector2[] placed = PlaceBurst(6, new Vector2(0f, 1.5f), 9, 4.2f, Screen, out _);
            for (int i = 0; i < placed.Length; i++)
            {
                Assert.That(Vector2.Distance(placed[i], new Vector2(0f, 1.5f)), Is.LessThan(size.y * 7f), $"Popup {i} is far away: six words stacked above and below need about six lines.");
            }
        }

        [Test]
        public void ThePlaceIsNotMovedWhenNothingIsThere()
        {
            Vector2 size = PopupLayout.EstimateSize(3, 5f);
            Vector2 placed = PopupLayout.Place(new Vector2(1f, 1f), size, Spec, new PopupTrack[1], 0, Screen, Padding);
            Assert.That(placed, Is.EqualTo(new Vector2(1f, 1f)));
        }

        [TestCase(-50f, 0f)]
        [TestCase(50f, 0f)]
        [TestCase(0f, 50f)]
        [TestCase(0f, -50f)]
        [TestCase(50f, 50f)]
        public void APopupAskedForOffTheScreenIsBroughtIn(float x, float y)
        {
            Vector2 size = PopupLayout.EstimateSize(17, 5.6f);
            Vector2 placed = PopupLayout.Place(new Vector2(x, y), size, Spec, new PopupTrack[1], 0, Screen, Padding);
            var track = new PopupTrack(placed, size, 0f, Spec);
            for (float seconds = 0.3f; seconds < 0.9f; seconds += 0.05f)
            {
                // At rest: the punch and the shrink-out are not counted.
                Assert.That(track.TryGetBox(seconds, out PopupRect box), Is.True);
                if (Spec.Scale(seconds) < 0.999f || Spec.Scale(seconds) > 1.001f)
                {
                    continue;
                }

                Assert.That(box.MinX, Is.GreaterThanOrEqualTo(Screen.MinX - 1e-4f));
                Assert.That(box.MaxX, Is.LessThanOrEqualTo(Screen.MaxX + 1e-4f));
                Assert.That(box.MinY, Is.GreaterThanOrEqualTo(Screen.MinY - 1e-4f));
                Assert.That(box.MaxY, Is.LessThanOrEqualTo(Screen.MaxY + 1e-4f));
            }
        }

        [Test]
        public void ManyPopupsAtTheTopOfTheScreenStillFindRoom()
        {
            // A request above the screen is brought in, and the others must go down, not on top.
            Vector2 size = PopupLayout.EstimateSize(11, 5f);
            Vector2[] placed = PlaceBurst(8, new Vector2(0f, 20f), 11, 5f, Screen, out _);
            Assert.That(WorstOverlap(placed, size), Is.Zero);
        }

        [Test]
        public void ThePlacementIsTheSameEveryTime()
        {
            Vector2 size = PopupLayout.EstimateSize(9, 4.2f);
            var occupied = new[] { new PopupTrack(new Vector2(0.3f, 1.5f), size, 0.1f, Spec) };
            Vector2 first = PopupLayout.Place(new Vector2(0f, 1.5f), size, Spec, occupied, 1, Screen, Padding);
            for (int i = 0; i < 5; i++)
            {
                Assert.That(PopupLayout.Place(new Vector2(0f, 1.5f), size, Spec, occupied, 1, Screen, Padding), Is.EqualTo(first));
            }
        }

        [Test]
        public void WhenThereIsNoRoomAtAllItStillAnswersInsideTheScreenAtTheLeastMeeting()
        {
            // Popups that fill the whole screen for their whole life.
            var big = new PopupSpec(5f, 0f, 0f, 0.1f, 0f);
            var occupied = new[]
            {
                new PopupTrack(Vector2.zero, new Vector2(16f, 9f), 0f, big),
                new PopupTrack(new Vector2(0f, 1f), new Vector2(16f, 9f), 0f, big),
            };
            Vector2 size = PopupLayout.EstimateSize(9, 4.2f);
            Vector2 placed = PopupLayout.Place(Vector2.zero, size, Spec, occupied, 2, Screen, Padding);
            Assert.That(placed.x, Is.InRange(Screen.MinX, Screen.MaxX));
            Assert.That(placed.y, Is.InRange(Screen.MinY, Screen.MaxY));
        }
    }
}
