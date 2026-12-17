using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Cuts a flat outline into triangles by ear clipping. Works for outlines that curve inwards, not only
    /// for convex ones. Outlines with holes are not supported.
    /// </summary>
    public static class PolygonTriangulator
    {
        // Points this close to a triangle's edge count as inside it, so an ear never overlaps an inward corner.
        private const float InsideTolerance = 1e-7f;

        /// <summary>
        /// Splits the outline into triangles. Whichever way the outline runs round, the triangles come out
        /// anticlockwise, so their normal by the right-hand rule points to the viewer.
        /// </summary>
        /// <param name="polygon">The outline's corners in order, without repeating the first at the end.</param>
        /// <param name="triangles">Receives the corner numbers, three for each triangle.</param>
        /// <returns>False if the outline was degenerate or crossed itself. The triangles are still a best effort.</returns>
        public static bool Triangulate(IReadOnlyList<Vector2> polygon, List<int> triangles)
        {
            if (polygon == null)
            {
                throw new ArgumentNullException(nameof(polygon));
            }

            if (triangles == null)
            {
                throw new ArgumentNullException(nameof(triangles));
            }

            int n = polygon.Count;
            if (n < 3)
            {
                return false;
            }

            float area = SignedArea(polygon);
            if (area == 0f)
            {
                return false;
            }

            var remaining = new List<int>(n);
            if (area > 0f)
            {
                for (int i = 0; i < n; i++)
                {
                    remaining.Add(i);
                }
            }
            else
            {
                for (int i = n - 1; i >= 0; i--)
                {
                    remaining.Add(i);
                }
            }

            bool clean = true;
            while (remaining.Count > 3)
            {
                int ear = FindEar(polygon, remaining);
                if (ear < 0)
                {
                    // Nothing clips cleanly: the outline touches itself or has flat spots. Take the most convex
                    // corner so the cap still gets closed.
                    clean = false;
                    ear = MostConvexCorner(polygon, remaining);
                }

                int count = remaining.Count;
                triangles.Add(remaining[(ear + count - 1) % count]);
                triangles.Add(remaining[ear]);
                triangles.Add(remaining[(ear + 1) % count]);
                remaining.RemoveAt(ear);
            }

            triangles.Add(remaining[0]);
            triangles.Add(remaining[1]);
            triangles.Add(remaining[2]);
            return clean;
        }

        /// <summary>Positive when the outline runs anticlockwise.</summary>
        public static float SignedArea(IReadOnlyList<Vector2> polygon)
        {
            double sum = 0d;
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % polygon.Count];
                sum += ((double)a.x * b.y) - ((double)b.x * a.y);
            }

            return (float)(sum * 0.5d);
        }

        private static int FindEar(IReadOnlyList<Vector2> polygon, List<int> remaining)
        {
            int count = remaining.Count;
            for (int k = 0; k < count; k++)
            {
                int previous = remaining[(k + count - 1) % count];
                int current = remaining[k];
                int next = remaining[(k + 1) % count];
                Vector2 a = polygon[previous];
                Vector2 b = polygon[current];
                Vector2 c = polygon[next];
                if (Cross(b - a, c - b) <= 0f)
                {
                    continue;
                }

                bool blocked = false;
                for (int j = 0; j < count && !blocked; j++)
                {
                    int other = remaining[j];
                    if (other == previous || other == current || other == next)
                    {
                        continue;
                    }

                    Vector2 p = polygon[other];
                    if (p == a || p == b || p == c)
                    {
                        continue;
                    }

                    blocked = IsInside(p, a, b, c);
                }

                if (!blocked)
                {
                    return k;
                }
            }

            return -1;
        }

        private static int MostConvexCorner(IReadOnlyList<Vector2> polygon, List<int> remaining)
        {
            int count = remaining.Count;
            int best = 0;
            float bestCross = float.MinValue;
            for (int k = 0; k < count; k++)
            {
                Vector2 a = polygon[remaining[(k + count - 1) % count]];
                Vector2 b = polygon[remaining[k]];
                Vector2 c = polygon[remaining[(k + 1) % count]];
                float cross = Cross(b - a, c - b);
                if (cross > bestCross)
                {
                    bestCross = cross;
                    best = k;
                }
            }

            return best;
        }

        private static bool IsInside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            return Cross(b - a, p - a) >= -InsideTolerance
                && Cross(c - b, p - b) >= -InsideTolerance
                && Cross(a - c, p - c) >= -InsideTolerance;
        }

        private static float Cross(Vector2 a, Vector2 b)
        {
            return (a.x * b.y) - (a.y * b.x);
        }
    }
}
