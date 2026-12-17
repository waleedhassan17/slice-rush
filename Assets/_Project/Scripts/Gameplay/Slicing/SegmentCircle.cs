using System;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// How a straight segment meets a circle. <see cref="EntryT"/> and <see cref="ExitT"/> are fractions along the
    /// segment, 0 at its start and 1 at its end.
    /// </summary>
    public readonly struct SegmentCircleHit
    {
        /// <summary>Creates a result.</summary>
        public SegmentCircleHit(bool intersects, bool startsInside, bool endsInside, double entryT, double exitT)
        {
            Intersects = intersects;
            StartsInside = startsInside;
            EndsInside = endsInside;
            EntryT = entryT;
            ExitT = exitT;
        }

        /// <summary>
        /// True if part of the segment, with some length, is inside the circle. Touching it at one point does not
        /// count, and neither does a segment of zero length.
        /// </summary>
        public bool Intersects { get; }

        /// <summary>The segment starts inside the circle. Then <see cref="EntryT"/> is 0.</summary>
        public bool StartsInside { get; }

        /// <summary>The segment ends inside the circle. Then <see cref="ExitT"/> is 1.</summary>
        public bool EndsInside { get; }

        /// <summary>Where along the segment it enters the circle, or 0 if it starts inside.</summary>
        public double EntryT { get; }

        /// <summary>Where along the segment it leaves the circle, or 1 if it ends inside.</summary>
        public double ExitT { get; }

        /// <summary>The result for a segment that doesn't meet the circle.</summary>
        public static SegmentCircleHit Miss => new SegmentCircleHit(false, false, false, 0d, 0d);
    }

    /// <summary>
    /// Segment against circle, in double precision so that even a segment a million units long is exact. Pure
    /// maths with no Unity objects.
    /// </summary>
    public static class SegmentCircle
    {
        /// <summary>Tests a segment against a circle whose centre is the origin.</summary>
        /// <param name="ax">Segment start X.</param>
        /// <param name="ay">Segment start Y.</param>
        /// <param name="bx">Segment end X.</param>
        /// <param name="by">Segment end Y.</param>
        /// <param name="radius">Circle radius. Zero or less never hits.</param>
        public static SegmentCircleHit Test(double ax, double ay, double bx, double by, double radius)
        {
            if (!(radius > 0d) || !IsFinite(ax) || !IsFinite(ay) || !IsFinite(bx) || !IsFinite(by))
            {
                return SegmentCircleHit.Miss;
            }

            double dx = bx - ax;
            double dy = by - ay;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            double radiusSquared = radius * radius;
            if (length == 0d)
            {
                // A point has no direction and no chord. It only says whether it is inside.
                bool inside = (ax * ax) + (ay * ay) < radiusSquared;
                return new SegmentCircleHit(false, inside, inside, 0d, 0d);
            }

            // Work along the segment with a unit direction: p is where it passes closest to the centre and h is
            // how far from the centre that is. This stays exact for very long segments, unlike a quadratic in t.
            double ux = dx / length;
            double uy = dy / length;
            double p = (-ax * ux) + (-ay * uy);
            double h = (ux * -ay) - (uy * -ax);
            double hSquared = h * h;
            if (hSquared >= radiusSquared)
            {
                return SegmentCircleHit.Miss;
            }

            double half = Math.Sqrt(radiusSquared - hSquared);
            double s0 = p - half;
            double s1 = p + half;
            double lo = Math.Max(s0, 0d);
            double hi = Math.Min(s1, length);
            if (!(hi > lo))
            {
                return SegmentCircleHit.Miss;
            }

            bool startsInside = s0 < 0d && s1 > 0d;
            bool endsInside = s0 < length && s1 > length;
            return new SegmentCircleHit(true, startsInside, endsInside, lo / length, hi / length);
        }

        /// <summary>Tests a segment against a circle anywhere.</summary>
        public static SegmentCircleHit Test(Vector2 from, Vector2 to, Vector2 center, float radius)
        {
            return Test(
                (double)from.x - center.x,
                (double)from.y - center.y,
                (double)to.x - center.x,
                (double)to.y - center.y,
                radius);
        }

        /// <summary>
        /// Tests a moving segment against a moving circle. The blade goes from <paramref name="bladeFrom"/> to
        /// <paramref name="bladeTo"/> while the circle's centre goes from <paramref name="circleAtFrom"/> to
        /// <paramref name="circleAtTo"/>, both in a straight line over the same time. Seen from the circle, the
        /// blade point then moves along one straight segment, so this is exact however fast either one is: they
        /// cannot pass through each other between two frames. The fractions are of that shared time.
        /// </summary>
        public static SegmentCircleHit TestSwept(
            Vector2 bladeFrom, Vector2 bladeTo, Vector2 circleAtFrom, Vector2 circleAtTo, float radius)
        {
            return Test(
                (double)bladeFrom.x - circleAtFrom.x,
                (double)bladeFrom.y - circleAtFrom.y,
                (double)bladeTo.x - circleAtTo.x,
                (double)bladeTo.y - circleAtTo.y,
                radius);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
