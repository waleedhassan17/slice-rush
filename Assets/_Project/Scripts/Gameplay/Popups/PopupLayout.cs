using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>A rectangle in the world, by its corners. What the popup layout keeps apart.</summary>
    public readonly struct PopupRect
    {
        /// <summary>Creates a rectangle.</summary>
        public PopupRect(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        /// <summary>The left edge.</summary>
        public float MinX { get; }

        /// <summary>The bottom edge.</summary>
        public float MinY { get; }

        /// <summary>The right edge.</summary>
        public float MaxX { get; }

        /// <summary>The top edge.</summary>
        public float MaxY { get; }

        /// <summary>Whether the two share any area, with <paramref name="padding"/> kept clear around this one.</summary>
        public bool Overlaps(in PopupRect other, float padding = 0f)
        {
            return MinX - padding < other.MaxX && MaxX + padding > other.MinX
                && MinY - padding < other.MaxY && MaxY + padding > other.MinY;
        }

        /// <summary>Makes a rectangle from a rectangle of Unity's.</summary>
        public static PopupRect From(Rect rect)
        {
            return new PopupRect(rect.xMin, rect.yMin, rect.xMax, rect.yMax);
        }
    }

    /// <summary>How a popup moves, as plain numbers: the same ones a <see cref="Data.PopupStyle"/> holds. What the layout needs to know where a popup will be.</summary>
    public readonly struct PopupSpec
    {
        /// <summary>Creates a spec.</summary>
        public PopupSpec(float lifetime, float riseDistance, float punchScale, float punchSeconds, float exitFraction)
        {
            Lifetime = lifetime;
            RiseDistance = riseDistance;
            PunchScale = punchScale;
            PunchSeconds = punchSeconds;
            ExitFraction = exitFraction;
        }

        /// <summary>How long the popup lasts.</summary>
        public float Lifetime { get; }

        /// <summary>How far it rises.</summary>
        public float RiseDistance { get; }

        /// <summary>How far past full size it swells.</summary>
        public float PunchScale { get; }

        /// <summary>How long the pop-in takes.</summary>
        public float PunchSeconds { get; }

        /// <summary>The last fraction of its life, when it shrinks away.</summary>
        public float ExitFraction { get; }

        /// <summary>Its size at an age, 1 at rest.</summary>
        public float Scale(float age)
        {
            return PopupMotion.Scale(age, Lifetime, PunchScale, PunchSeconds, ExitFraction);
        }

        /// <summary>How far it has risen at an age.</summary>
        public float Rise(float age)
        {
            return PopupMotion.Rise(age, Lifetime, RiseDistance);
        }
    }

    /// <summary>
    /// One popup's path through time: where its middle starts, how big its words are at rest, how old it is and how it moves.
    /// The layout asks where it will be and how big at any moment, so a popup that rises with another is not kept apart from it
    /// by the whole distance it rises, only by what is really in the way.
    /// </summary>
    public readonly struct PopupTrack
    {
        /// <summary>Creates a track.</summary>
        /// <param name="start">Where the middle of the popup began.</param>
        /// <param name="size">The size of its words at rest.</param>
        /// <param name="age">Seconds since it appeared.</param>
        /// <param name="spec">How it moves.</param>
        public PopupTrack(Vector2 start, Vector2 size, float age, in PopupSpec spec)
        {
            Start = start;
            Size = size;
            Age = age;
            Spec = spec;

            // Everything the popup can ever cover from now on, at its biggest: for ruling out the far-away popups quickly.
            float peak = 1f + Mathf.Max(0f, spec.PunchScale);
            float halfWidth = size.x * 0.5f * peak;
            float halfHeight = size.y * 0.5f * peak;
            Reach = new PopupRect(
                start.x - halfWidth, start.y + spec.Rise(age) - halfHeight,
                start.x + halfWidth, start.y + spec.RiseDistance + halfHeight);
        }

        /// <summary>Where the middle of the popup began.</summary>
        public Vector2 Start { get; }

        /// <summary>The size of its words at rest.</summary>
        public Vector2 Size { get; }

        /// <summary>Seconds since it appeared.</summary>
        public float Age { get; }

        /// <summary>How it moves.</summary>
        public PopupSpec Spec { get; }

        /// <summary>The most of the world it can cover from now to the end of its life.</summary>
        public PopupRect Reach { get; }

        /// <summary>Seconds left in its life.</summary>
        public float Remaining => Spec.Lifetime - Age;

        /// <summary>The space it covers a number of seconds from now. False if it is over by then.</summary>
        public bool TryGetBox(float seconds, out PopupRect box)
        {
            float age = Age + seconds;
            if (age >= Spec.Lifetime)
            {
                box = default;
                return false;
            }

            float scale = Spec.Scale(age);
            float centerY = Start.y + Spec.Rise(age);
            float halfWidth = Size.x * 0.5f * scale;
            float halfHeight = Size.y * 0.5f * scale;
            box = new PopupRect(Start.x - halfWidth, centerY - halfHeight, Start.x + halfWidth, centerY + halfHeight);
            return true;
        }
    }

    /// <summary>
    /// Keeps score popups from overlapping. A new popup is put as near as it can to where it wants to be without meeting any popup
    /// that is up, at any moment of both their lives (the two are compared as they swell, rise and shrink, every 25 milliseconds), and never off the screen. If there is no room at all it takes the spot where it meets the fewest.
    /// Pure and deterministic: the same popups always give the same places.
    /// </summary>
    public static class PopupLayout
    {
        /// <summary>How many steps up or down from where it wants to be a popup may be moved. A step is half a line of text.</summary>
        public const int MaxLines = 12;

        /// <summary>How many steps to either side a popup may be moved.</summary>
        public const int MaxSideSteps = 3;

        /// <summary>
        /// How often, in seconds, two popups are compared over their lives. Short enough that an edge moves less than the padding
        /// between two looks (a swelling popup's edge moves about 2.5 units a second), so a brief meeting is not stepped over.
        /// </summary>
        public const float SampleSeconds = 0.025f;

        // How wide, as a share of a letter's height, a letter is. Wider than most real letters: the layout would rather be
        // a little roomy than let two words touch.
        private const float LetterWidth = 0.72f;

        // How tall a line of text is, as a share of the font size, and how many world units a font size of 1 is.
        private const float LineHeight = 1.25f;
        private const float WorldPerFontSize = 0.1f;

        // A tie goes to the spot above: popups rise, so it is the natural place for the next one.
        private const float DownwardTieBreak = 1e-4f;

        /// <summary>
        /// The size of some words, estimated from how many characters and the font size. Measuring the real text would mean building
        /// its mesh first. The estimate is a little wider than the real text, and a PlayMode test compares the two.
        /// </summary>
        /// <param name="characters">How many characters.</param>
        /// <param name="fontSize">The font size of the style.</param>
        public static Vector2 EstimateSize(int characters, float fontSize)
        {
            float height = fontSize * WorldPerFontSize;
            return new Vector2(Mathf.Max(1, characters) * height * LetterWidth, height * LineHeight);
        }

        /// <summary>
        /// Chooses where a new popup's middle begins.
        /// </summary>
        /// <param name="desired">Where the popup would like its middle to start.</param>
        /// <param name="size">The size of its words at rest.</param>
        /// <param name="spec">How it moves.</param>
        /// <param name="occupied">The popups that are up. Only the first <paramref name="count"/> are read.</param>
        /// <param name="count">How many popups are up.</param>
        /// <param name="bounds">The part of the world it may be in.</param>
        /// <param name="padding">The gap kept clear around every popup.</param>
        /// <returns>The place for the middle of the popup. Always inside the bounds, if they are big enough.</returns>
        public static Vector2 Place(
            Vector2 desired, Vector2 size, in PopupSpec spec, PopupTrack[] occupied, int count, in PopupRect bounds, float padding)
        {
            Vector2 first = Clamp(desired, size, spec.RiseDistance, bounds);
            int bestConflicts = Conflicts(new PopupTrack(first, size, 0f, spec), occupied, count, padding, int.MaxValue);
            if (bestConflicts == 0)
            {
                return first;
            }

            Vector2 best = first;
            float bestCost = 0f;
            float lineStep = (size.y + padding) * 0.5f;
            float sideStep = (size.x * 0.5f) + padding;

            for (int line = -MaxLines; line <= MaxLines; line++)
            {
                for (int step = -MaxSideSteps; step <= MaxSideSteps; step++)
                {
                    if (line == 0 && step == 0)
                    {
                        continue;
                    }

                    Vector2 candidate = Clamp(
                        new Vector2(first.x + (step * sideStep), first.y + (line * lineStep)), size, spec.RiseDistance, bounds);
                    float dx = candidate.x - first.x;
                    float dy = candidate.y - first.y;
                    float cost = (dx * dx) + (dy * dy) + (dy < 0f ? DownwardTieBreak : 0f);

                    // Fewer meetings always wins; among equals, the nearest. Stop counting once it can't beat the best.
                    int conflicts = Conflicts(new PopupTrack(candidate, size, 0f, spec), occupied, count, padding, bestConflicts);
                    if (conflicts < bestConflicts || (conflicts == bestConflicts && cost < bestCost - 1e-6f))
                    {
                        best = candidate;
                        bestConflicts = conflicts;
                        bestCost = cost;
                    }
                }
            }

            return best;
        }

        /// <summary>Whether two popups meet at any moment while both are up.</summary>
        /// <param name="a">One popup.</param>
        /// <param name="b">The other.</param>
        /// <param name="padding">The gap that has to be kept between them.</param>
        public static bool Meet(in PopupTrack a, in PopupTrack b, float padding)
        {
            if (!a.Reach.Overlaps(b.Reach, padding))
            {
                return false;
            }

            float horizon = Mathf.Min(a.Remaining, b.Remaining);
            for (float seconds = 0f; seconds <= horizon; seconds += SampleSeconds)
            {
                if (a.TryGetBox(seconds, out PopupRect boxA) && b.TryGetBox(seconds, out PopupRect boxB) && boxA.Overlaps(boxB, padding))
                {
                    return true;
                }
            }

            return false;
        }

        // How many of the popups that are up this one meets. Stops counting once the count is past the limit, because a spot that
        // meets more than the best so far can't win, and then the number it returns is only "more than the limit".
        private static int Conflicts(in PopupTrack candidate, PopupTrack[] occupied, int count, float padding, int limit)
        {
            int conflicts = 0;
            for (int i = 0; i < count && conflicts <= limit; i++)
            {
                if (Meet(candidate, occupied[i], padding))
                {
                    conflicts++;
                }
            }

            return conflicts;
        }

        // Moves a popup in from the edge, so the space it rises through is inside the bounds when the bounds are big enough.
        private static Vector2 Clamp(Vector2 center, Vector2 size, float rise, in PopupRect bounds)
        {
            float halfWidth = size.x * 0.5f;
            float halfHeight = size.y * 0.5f;
            float minX = bounds.MinX + halfWidth;
            float maxX = bounds.MaxX - halfWidth;
            float minY = bounds.MinY + halfHeight;
            float maxY = bounds.MaxY - halfHeight - Mathf.Max(0f, rise);
            center.x = maxX < minX ? (bounds.MinX + bounds.MaxX) * 0.5f : Mathf.Clamp(center.x, minX, maxX);
            center.y = maxY < minY ? minY : Mathf.Clamp(center.y, minY, maxY);
            return center;
        }
    }
}
