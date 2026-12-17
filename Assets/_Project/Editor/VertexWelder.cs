using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>Finds points that sit in the same place, such as the doubled vertices along a texture seam.</summary>
    internal static class VertexWelder
    {
        /// <summary>
        /// Gives every point the number of the place it is in. Points closer than the tolerance share a number.
        /// </summary>
        /// <param name="points">The points.</param>
        /// <param name="tolerance">How close counts as the same place.</param>
        /// <param name="places">Receives one position for each place, in the order places first appear.</param>
        /// <returns>For each point, the index of its place in <paramref name="places"/>.</returns>
        public static int[] Weld(IReadOnlyList<Vector3> points, float tolerance, List<Vector3> places)
        {
            int n = points.Count;
            var parent = new int[n];
            var order = new int[n];
            for (int i = 0; i < n; i++)
            {
                parent[i] = i;
                order[i] = i;
            }

            // Sorted along X, a point only needs to look at the ones just after it.
            Array.Sort(order, (a, b) => points[a].x.CompareTo(points[b].x));
            float toleranceSquared = tolerance * tolerance;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[order[i]];
                for (int j = i + 1; j < n && points[order[j]].x - p.x <= tolerance; j++)
                {
                    if ((points[order[j]] - p).sqrMagnitude <= toleranceSquared)
                    {
                        Union(parent, order[i], order[j]);
                    }
                }
            }

            var placeOfRoot = new Dictionary<int, int>();
            var result = new int[n];
            places.Clear();
            for (int i = 0; i < n; i++)
            {
                int root = Find(parent, i);
                if (!placeOfRoot.TryGetValue(root, out int place))
                {
                    place = places.Count;
                    placeOfRoot.Add(root, place);
                    places.Add(points[i]);
                }

                result[i] = place;
            }

            return result;
        }

        private static int Find(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int rootA = Find(parent, a);
            int rootB = Find(parent, b);
            if (rootA != rootB)
            {
                parent[rootB] = rootA;
            }
        }
    }
}
