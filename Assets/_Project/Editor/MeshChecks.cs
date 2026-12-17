using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>Checks on a mesh's shape, for the fruit tools and their tests.</summary>
    public static class MeshChecks
    {
        /// <summary>
        /// Counts the edges that stop a mesh from being a closed, consistently wound solid. Vertices in the same
        /// place count as one, so a texture seam is not a hole. A closed mesh gives zero.
        /// </summary>
        public static int CountOpenEdges(Mesh mesh)
        {
            var positions = new List<Vector3>();
            mesh.GetVertices(positions);
            if (positions.Count == 0)
            {
                return 0;
            }

            float tolerance = Mathf.Max(1e-6f, mesh.bounds.size.magnitude * 1e-5f);
            int[] place = VertexWelder.Weld(positions, tolerance, new List<Vector3>());

            var edges = new Dictionary<long, int>();
            var triangles = new List<int>();
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                mesh.GetTriangles(triangles, submesh);
                for (int t = 0; t + 2 < triangles.Count; t += 3)
                {
                    int a = place[triangles[t]];
                    int b = place[triangles[t + 1]];
                    int c = place[triangles[t + 2]];
                    if (a == b || b == c || c == a)
                    {
                        continue;
                    }

                    CountEdge(edges, a, b);
                    CountEdge(edges, b, c);
                    CountEdge(edges, c, a);
                }
            }

            int open = 0;
            foreach (KeyValuePair<long, int> edge in edges)
            {
                int from = (int)(edge.Key >> 32);
                int to = (int)(edge.Key & 0xFFFFFFFFL);
                long reverse = ((long)to << 32) | (uint)from;
                if (edge.Value != 1 || !edges.TryGetValue(reverse, out int back) || back != 1)
                {
                    open++;
                }
            }

            return open;
        }

        /// <summary>The volume of a closed mesh, whichever way round it is wound.</summary>
        public static float Volume(Mesh mesh)
        {
            return Math.Abs(SignedVolume(mesh));
        }

        /// <summary>
        /// The volume of a closed mesh. Positive when the triangles face outwards, as they should, and negative
        /// when the mesh is inside out.
        /// </summary>
        public static float SignedVolume(Mesh mesh)
        {
            var positions = new List<Vector3>();
            var triangles = new List<int>();
            mesh.GetVertices(positions);
            double sum = 0d;
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                mesh.GetTriangles(triangles, submesh);
                for (int t = 0; t + 2 < triangles.Count; t += 3)
                {
                    Vector3 a = positions[triangles[t]];
                    Vector3 b = positions[triangles[t + 1]];
                    Vector3 c = positions[triangles[t + 2]];
                    sum += Vector3.Dot(a, Vector3.Cross(b, c));
                }
            }

            return (float)(sum / 6d);
        }

        private static void CountEdge(Dictionary<long, int> edges, int from, int to)
        {
            long key = ((long)from << 32) | (uint)to;
            edges.TryGetValue(key, out int count);
            edges[key] = count + 1;
        }
    }
}
