using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.EditorTools
{
    /// <summary>The two pieces a mesh was cut into.</summary>
    public sealed class MeshHalves
    {
        /// <summary>Creates the result.</summary>
        public MeshHalves(Mesh positive, Mesh negative, int capSubmesh, int capLoops, int problemLoops)
        {
            Positive = positive;
            Negative = negative;
            CapSubmesh = capSubmesh;
            CapLoops = capLoops;
            ProblemLoops = problemLoops;
        }

        /// <summary>The piece on the side the plane's normal points to. Null if nothing of the mesh is on that side.</summary>
        public Mesh Positive { get; }

        /// <summary>The piece on the other side. Null if nothing of the mesh is on that side.</summary>
        public Mesh Negative { get; }

        /// <summary>The submesh number of the flat cut face, last in both pieces.</summary>
        public int CapSubmesh { get; }

        /// <summary>How many separate outlines the cut made. A plain fruit has one.</summary>
        public int CapLoops { get; }

        /// <summary>
        /// Outlines that could not be closed or filled, which means the mesh was not closed to begin with. Zero for a
        /// good mesh.
        /// </summary>
        public int ProblemLoops { get; }
    }

    /// <summary>
    /// Cuts a closed mesh along a plane into two closed meshes, each with a flat face where it was cut. The cut
    /// face is its own last submesh, so it can have its own material (the fruit's flesh). Positions, normals,
    /// the first UV set, tangents and vertex colours are carried over. This turns any whole fruit model into
    /// halves without a modelling program.
    /// </summary>
    public static class MeshHalver
    {
        // Triangles with less area than this are dropped. They are slivers that make no visible difference.
        private const float MinimumTriangleArea = 1e-12f;

        /// <summary>
        /// Cuts a mesh. The part where the point's signed distance to the plane is zero or more goes to
        /// <see cref="MeshHalves.Positive"/>, the rest to <see cref="MeshHalves.Negative"/>.
        /// </summary>
        /// <param name="source">A closed mesh with Read/Write enabled.</param>
        /// <param name="planeNormal">Which way the plane faces. It does not need to be a unit vector.</param>
        /// <param name="planeDistance">Where the plane is: points with <c>dot(normal, point) = distance</c> lie on it.</param>
        /// <exception cref="ArgumentException">The normal is zero or the mesh has no triangles.</exception>
        /// <exception cref="InvalidOperationException">The mesh is not readable.</exception>
        public static MeshHalves Cut(Mesh source, Vector3 planeNormal, float planeDistance)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (planeNormal.sqrMagnitude < 1e-12f)
            {
                throw new ArgumentException("The cut plane needs a direction.", nameof(planeNormal));
            }

            if (!source.isReadable)
            {
                throw new InvalidOperationException($"Mesh '{source.name}' is not readable. Tick Read/Write on its import settings.");
            }

            float length = planeNormal.magnitude;
            Vector3 normal = planeNormal / length;
            float distance = planeDistance / length;

            Vertex[] vertices = ReadVertices(source, out bool hasNormals, out bool hasUvs, out bool hasTangents, out bool hasColors);
            int submeshCount = Mathf.Max(1, source.subMeshCount);

            // Vertices that are within a hair of the plane are moved onto it. Otherwise an outline that follows a ring
            // of vertices (the equator of a sphere) gets extra points along its edges and slivers of triangles.
            float tolerance = Mathf.Max(1e-6f, source.bounds.size.magnitude * 1e-5f);
            var distances = new float[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                float signed = Vector3.Dot(normal, vertices[i].Position) - distance;
                if (Mathf.Abs(signed) <= tolerance)
                {
                    vertices[i].Position -= normal * signed;
                    signed = 0f;
                }

                distances[i] = signed;
            }

            var positive = new Side(vertices.Length, submeshCount + 1);
            var negative = new Side(vertices.Length, submeshCount + 1);
            var cutSegments = new List<(Vector3 From, Vector3 To)>();
            var triangles = new List<int>();
            int triangleCount = 0;
            for (int submesh = 0; submesh < submeshCount; submesh++)
            {
                source.GetTriangles(triangles, submesh);
                triangleCount += triangles.Count / 3;
                for (int t = 0; t + 2 < triangles.Count; t += 3)
                {
                    CutTriangle(
                        vertices, distances, triangles[t], triangles[t + 1], triangles[t + 2], submesh, positive, negative, cutSegments);
                }
            }

            if (triangleCount == 0)
            {
                throw new ArgumentException($"Mesh '{source.name}' has no triangles.", nameof(source));
            }

            var places = new List<Vector3>();
            List<List<int>> loops = ChainLoops(cutSegments, tolerance, places, out int openChains);
            int capSubmesh = submeshCount;
            int problems = openChains;
            if (loops.Count > 0)
            {
                problems += AddCaps(positive, negative, loops, places, normal, capSubmesh);
            }

            return new MeshHalves(
                positive.ToMesh(source.name + "_Positive", hasNormals, hasUvs, hasTangents, hasColors),
                negative.ToMesh(source.name + "_Negative", hasNormals, hasUvs, hasTangents, hasColors),
                capSubmesh,
                loops.Count,
                problems);
        }

        private static Vertex[] ReadVertices(Mesh source, out bool hasNormals, out bool hasUvs, out bool hasTangents, out bool hasColors)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tangents = new List<Vector4>();
            var colors = new List<Color>();
            source.GetVertices(positions);
            source.GetNormals(normals);
            source.GetUVs(0, uvs);
            source.GetTangents(tangents);
            source.GetColors(colors);

            hasNormals = normals.Count == positions.Count;
            hasUvs = uvs.Count == positions.Count;
            hasTangents = tangents.Count == positions.Count;
            hasColors = colors.Count == positions.Count;
            var vertices = new Vertex[positions.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vertex
                {
                    Position = positions[i],
                    Normal = hasNormals ? normals[i] : Vector3.zero,
                    Uv = hasUvs ? uvs[i] : Vector2.zero,
                    Tangent = hasTangents ? tangents[i] : Vector4.zero,
                    Color = hasColors ? colors[i] : Color.white
                };
            }

            return vertices;
        }

        private static void CutTriangle(
            Vertex[] vertices, float[] distances, int a, int b, int c, int submesh, Side positive, Side negative,
            List<(Vector3 From, Vector3 To)> cutSegments)
        {
            bool sideA = distances[a] >= 0f;
            bool sideB = distances[b] >= 0f;
            bool sideC = distances[c] >= 0f;
            if (sideA == sideB && sideB == sideC)
            {
                (sideA ? positive : negative).AddTriangle(submesh, vertices, a, b, c);
                return;
            }

            // Turn the corners round, without changing their order, until the first one is the odd one out.
            int lone, second, third;
            if (sideB == sideC)
            {
                lone = a;
                second = b;
                third = c;
            }
            else if (sideA == sideC)
            {
                lone = b;
                second = c;
                third = a;
            }
            else
            {
                lone = c;
                second = a;
                third = b;
            }

            bool loneIsPositive = distances[lone] >= 0f;
            Side loneSide = loneIsPositive ? positive : negative;
            Side otherSide = loneIsPositive ? negative : positive;

            // The same edge gives the same new vertex from both of its triangles and on both sides of the cut.
            int onLonePair2 = loneSide.EdgeVertex(vertices, distances, lone, second);
            int onLonePair3 = loneSide.EdgeVertex(vertices, distances, lone, third);
            loneSide.AddTriangleByIndex(submesh, loneSide.VertexOf(lone, vertices), onLonePair2, onLonePair3);

            int onOther2 = otherSide.EdgeVertex(vertices, distances, lone, second);
            int onOther3 = otherSide.EdgeVertex(vertices, distances, lone, third);
            int otherSecond = otherSide.VertexOf(second, vertices);
            int otherThird = otherSide.VertexOf(third, vertices);
            otherSide.AddTriangleByIndex(submesh, onOther2, otherSecond, otherThird);
            otherSide.AddTriangleByIndex(submesh, onOther2, otherThird, onOther3);

            cutSegments.Add((otherSide.PositionOf(onOther2), otherSide.PositionOf(onOther3)));
        }

        // Joins the cut segments end to end into closed outlines.
        private static List<List<int>> ChainLoops(
            List<(Vector3 From, Vector3 To)> segments, float tolerance, List<Vector3> places, out int openChains)
        {
            openChains = 0;
            var loops = new List<List<int>>();
            if (segments.Count == 0)
            {
                return loops;
            }

            var ends = new List<Vector3>(segments.Count * 2);
            foreach ((Vector3 from, Vector3 to) in segments)
            {
                ends.Add(from);
                ends.Add(to);
            }

            int[] place = VertexWelder.Weld(ends, tolerance, places);
            var joins = new List<(int A, int B)>(segments.Count);
            var atPlace = new List<int>[places.Count];
            for (int i = 0; i < segments.Count; i++)
            {
                int a = place[i * 2];
                int b = place[(i * 2) + 1];
                if (a == b)
                {
                    continue;
                }

                int join = joins.Count;
                joins.Add((a, b));
                (atPlace[a] ??= new List<int>()).Add(join);
                (atPlace[b] ??= new List<int>()).Add(join);
            }

            var used = new bool[joins.Count];
            for (int start = 0; start < joins.Count; start++)
            {
                if (used[start])
                {
                    continue;
                }

                used[start] = true;
                var loop = new List<int> { joins[start].A };
                int current = joins[start].B;
                bool closed = false;
                while (true)
                {
                    if (current == loop[0])
                    {
                        closed = true;
                        break;
                    }

                    loop.Add(current);
                    int next = -1;
                    foreach (int join in atPlace[current])
                    {
                        if (!used[join])
                        {
                            used[join] = true;
                            next = joins[join].A == current ? joins[join].B : joins[join].A;
                            break;
                        }
                    }

                    if (next < 0)
                    {
                        break;
                    }

                    current = next;
                }

                if (closed && loop.Count >= 3)
                {
                    loops.Add(loop);
                }
                else
                {
                    openChains++;
                }
            }

            return loops;
        }

        // Fills every outline with a flat face on each side. Returns how many outlines could not be filled cleanly.
        private static int AddCaps(
            Side positive, Side negative, List<List<int>> loops, List<Vector3> places, Vector3 normal, int capSubmesh)
        {
            Vector3 helper = Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 across = Vector3.Cross(helper, normal).normalized;
            Vector3 up = Vector3.Cross(normal, across);

            int problems = 0;
            var outline = new List<Vector2>();
            var fan = new List<int>();
            foreach (List<int> loop in loops)
            {
                outline.Clear();
                fan.Clear();
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 max = new Vector2(float.MinValue, float.MinValue);
                foreach (int placeIndex in loop)
                {
                    Vector3 p = places[placeIndex];
                    var flat = new Vector2(Vector3.Dot(p, across), Vector3.Dot(p, up));
                    outline.Add(flat);
                    min = Vector2.Min(min, flat);
                    max = Vector2.Max(max, flat);
                }

                if (!PolygonTriangulator.Triangulate(outline, fan))
                {
                    problems++;
                }

                // The cut face's own vertices: flat normal, and UVs that stretch the outline's bounds over 0 to 1,
                // so a round flesh picture always reaches the rim.
                Vector2 size = max - min;
                int firstPositive = positive.VertexCount;
                int firstNegative = negative.VertexCount;
                for (int i = 0; i < loop.Count; i++)
                {
                    var uv = new Vector2(
                        size.x > 1e-9f ? (outline[i].x - min.x) / size.x : 0.5f,
                        size.y > 1e-9f ? (outline[i].y - min.y) / size.y : 0.5f);
                    Vector3 position = places[loop[i]];
                    positive.AddCapVertex(position, -normal, uv, new Vector4(across.x, across.y, across.z, 1f));
                    negative.AddCapVertex(position, normal, uv, new Vector4(across.x, across.y, across.z, 1f));
                }

                // The triangulation runs anticlockwise round the plane's normal, so as it is it faces the negative
                // side's cap outwards. The positive side's cap faces the other way, so its triangles are turned over.
                for (int t = 0; t + 2 < fan.Count; t += 3)
                {
                    negative.AddTriangleByIndex(capSubmesh, firstNegative + fan[t], firstNegative + fan[t + 1], firstNegative + fan[t + 2]);
                    positive.AddTriangleByIndex(capSubmesh, firstPositive + fan[t], firstPositive + fan[t + 2], firstPositive + fan[t + 1]);
                }
            }

            return problems;
        }

        private struct Vertex
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 Uv;
            public Vector4 Tangent;
            public Color Color;

            public static Vertex Lerp(in Vertex a, in Vertex b, float t)
            {
                Vector3 normal = Vector3.Lerp(a.Normal, b.Normal, t);
                Vector4 tangent = Vector4.Lerp(a.Tangent, b.Tangent, t);
                tangent.w = a.Tangent.w;
                return new Vertex
                {
                    Position = Vector3.Lerp(a.Position, b.Position, t),
                    Normal = normal.sqrMagnitude > 1e-12f ? normal.normalized : a.Normal,
                    Uv = Vector2.Lerp(a.Uv, b.Uv, t),
                    Tangent = tangent,
                    Color = Color.Lerp(a.Color, b.Color, t)
                };
            }
        }

        // One side of the cut: the vertices and triangles that end up in one of the two meshes.
        private sealed class Side
        {
            private readonly List<Vertex> _vertices = new List<Vertex>();
            private readonly List<int>[] _triangles;
            private readonly int[] _fromSource;
            private readonly Dictionary<long, int> _onEdges = new Dictionary<long, int>();

            public Side(int sourceVertexCount, int submeshCount)
            {
                _triangles = new List<int>[submeshCount];
                for (int i = 0; i < submeshCount; i++)
                {
                    _triangles[i] = new List<int>();
                }

                _fromSource = new int[sourceVertexCount];
                for (int i = 0; i < sourceVertexCount; i++)
                {
                    _fromSource[i] = -1;
                }
            }

            public int VertexCount => _vertices.Count;

            public Vector3 PositionOf(int vertex) => _vertices[vertex].Position;

            // The vertex for a source vertex, made the first time it is needed.
            public int VertexOf(int sourceIndex, Vertex[] source)
            {
                if (_fromSource[sourceIndex] < 0)
                {
                    _fromSource[sourceIndex] = _vertices.Count;
                    _vertices.Add(source[sourceIndex]);
                }

                return _fromSource[sourceIndex];
            }

            // The new vertex where the plane crosses an edge, shared by every triangle that has the edge.
            public int EdgeVertex(Vertex[] source, float[] distances, int a, int b)
            {
                int low = Math.Min(a, b);
                int high = Math.Max(a, b);
                long key = ((long)low << 32) | (uint)high;
                if (!_onEdges.TryGetValue(key, out int index))
                {
                    // Always worked out from the lower index, so both triangles get exactly the same point.
                    float t = distances[low] / (distances[low] - distances[high]);
                    index = _vertices.Count;
                    _vertices.Add(Vertex.Lerp(source[low], source[high], t));
                    _onEdges.Add(key, index);
                }

                return index;
            }

            public void AddCapVertex(Vector3 position, Vector3 normal, Vector2 uv, Vector4 tangent)
            {
                _vertices.Add(new Vertex { Position = position, Normal = normal, Uv = uv, Tangent = tangent, Color = Color.white });
            }

            public void AddTriangle(int submesh, Vertex[] source, int a, int b, int c)
            {
                AddTriangleByIndex(submesh, VertexOf(a, source), VertexOf(b, source), VertexOf(c, source));
            }

            public void AddTriangleByIndex(int submesh, int a, int b, int c)
            {
                Vector3 pa = _vertices[a].Position;
                float area = Vector3.Cross(_vertices[b].Position - pa, _vertices[c].Position - pa).magnitude * 0.5f;
                if (area < MinimumTriangleArea)
                {
                    return;
                }

                List<int> list = _triangles[submesh];
                list.Add(a);
                list.Add(b);
                list.Add(c);
            }

            public Mesh ToMesh(string name, bool hasNormals, bool hasUvs, bool hasTangents, bool hasColors)
            {
                int total = 0;
                foreach (List<int> list in _triangles)
                {
                    total += list.Count;
                }

                if (total == 0)
                {
                    return null;
                }

                var mesh = new Mesh { name = name };
                if (_vertices.Count > ushort.MaxValue)
                {
                    mesh.indexFormat = IndexFormat.UInt32;
                }

                var positions = new Vector3[_vertices.Count];
                for (int i = 0; i < positions.Length; i++)
                {
                    positions[i] = _vertices[i].Position;
                }

                mesh.SetVertices(positions);
                if (hasNormals)
                {
                    var normals = new Vector3[positions.Length];
                    for (int i = 0; i < normals.Length; i++)
                    {
                        normals[i] = _vertices[i].Normal;
                    }

                    mesh.SetNormals(normals);
                }

                if (hasUvs)
                {
                    var uvs = new Vector2[positions.Length];
                    for (int i = 0; i < uvs.Length; i++)
                    {
                        uvs[i] = _vertices[i].Uv;
                    }

                    mesh.SetUVs(0, uvs);
                }

                if (hasTangents)
                {
                    var tangents = new Vector4[positions.Length];
                    for (int i = 0; i < tangents.Length; i++)
                    {
                        tangents[i] = _vertices[i].Tangent;
                    }

                    mesh.SetTangents(tangents);
                }

                if (hasColors)
                {
                    var colors = new Color[positions.Length];
                    for (int i = 0; i < colors.Length; i++)
                    {
                        colors[i] = _vertices[i].Color;
                    }

                    mesh.SetColors(colors);
                }

                mesh.subMeshCount = _triangles.Length;
                for (int i = 0; i < _triangles.Length; i++)
                {
                    mesh.SetTriangles(_triangles[i], i);
                }

                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
