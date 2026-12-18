using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes a fruit's whole mesh from nothing: a sphere pushed into the shape of the fruit, with a stem. The cut plane
    /// is Y = 0, through the middle, and the stem is on +Y. The skin is one submesh. Nothing here is random, so the same
    /// fruit comes out the same every time.
    /// </summary>
    internal static class FruitMeshBuilder
    {
        /// <summary>
        /// The bottom tenth of the skin picture is kept for the stem, and the body uses the rest. The skin
        /// pictures are drawn with the same number.
        /// </summary>
        public const float StemStripHeight = 0.10f;

        // Around the fruit, and from the top to the bottom. The second is even, so a ring of points falls on the
        // equator, which is where the fruit is cut.
        private const int Segments = 28;
        private const int Rings = 20;

        // Keeps the normals well defined at the very top and bottom.
        private const float PoleMargin = 0.01f;
        private const float NormalStep = 1e-3f;

        private const int StemSides = 8;
        private const float StemBaseRadius = 0.075f;
        private const float StemTipRadius = 0.055f;
        private const float StemLean = 0.25f;

        // How far the stem's base is sunk into the body, so there is no gap.
        private const float StemSink = 0.08f;

        private const float DegenerateArea = 1e-9f;

        /// <summary>Builds the whole mesh, scaled so the fruit's outline is a circle of about the spec's radius.</summary>
        public static Mesh Build(FruitSpec spec)
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            AddBody(spec.Shape, positions, normals, uvs, triangles);
            int bodyVertices = positions.Count;
            if (spec.StemLength > 0f)
            {
                AddStem(spec, positions, normals, uvs, triangles);
            }

            // The outline is what a swipe has to touch, so that decides the size. The stem doesn't count.
            float widest = 0f;
            for (int i = 0; i < bodyVertices; i++)
            {
                widest = Mathf.Max(widest, new Vector2(positions[i].x, positions[i].y).magnitude);
            }

            float scale = spec.Radius / widest;
            for (int i = 0; i < positions.Count; i++)
            {
                positions[i] *= scale;
            }

            var mesh = new Mesh { name = spec.Id };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A point on the body for a turn around the fruit (theta) and an angle down from the top (phi), before scaling.</summary>
        public static Vector3 Surface(FruitShape shape, float theta, float phi)
        {
            float sinPhi = Mathf.Sin(phi);
            float cosPhi = Mathf.Cos(phi);
            var direction = new Vector3(sinPhi * Mathf.Cos(theta), cosPhi, sinPhi * Mathf.Sin(theta));
            float radius = 1f;
            var axes = Vector3.one;

            switch (shape)
            {
                case FruitShape.Apple:
                    axes = new Vector3(1f, 0.9f, 1f);

                    // Dimples where the stem goes and at the bottom, a little wider at the shoulders, and five soft lobes.
                    radius *= 1f - (0.20f * Bump(phi, 0f, 0.45f)) - (0.10f * Bump(phi, Mathf.PI, 0.40f));
                    radius *= 1f + (0.06f * cosPhi) + (0.035f * Mathf.Cos(5f * theta) * sinPhi * sinPhi);
                    break;
                case FruitShape.Orange:
                    axes = new Vector3(1f, 0.96f, 1f);
                    radius *= 1f + (0.04f * Bump(phi, 0f, 0.2f)) + (0.03f * Bump(phi, Mathf.PI, 0.2f));
                    break;
                case FruitShape.Lemon:
                    axes = new Vector3(0.82f, 1.1f, 0.82f);
                    radius *= 1f + (0.16f * Bump(phi, 0f, 0.22f)) + (0.16f * Bump(phi, Mathf.PI, 0.22f));
                    break;
                case FruitShape.Lime:
                    axes = new Vector3(0.95f, 0.92f, 0.95f);
                    radius *= 1f + (0.07f * Bump(phi, Mathf.PI, 0.2f)) + (0.03f * Bump(phi, 0f, 0.2f));
                    break;
                case FruitShape.Watermelon:
                    axes = new Vector3(1.1f, 0.92f, 0.95f);
                    break;
                case FruitShape.Kiwi:
                    // An egg: fuller at the top.
                    axes = new Vector3(0.85f, 1f, 0.85f);
                    radius *= 1f + (0.07f * cosPhi);
                    break;
                case FruitShape.Plum:
                    axes = new Vector3(0.95f, 1f, 0.95f);

                    // A shallow groove down one side.
                    radius *= 1f - (0.08f * Bump(AngleDifference(theta, 0f), 0f, 0.35f) * sinPhi);
                    radius *= 1f - (0.06f * Bump(phi, 0f, 0.4f));
                    break;
                case FruitShape.Peach:
                    axes = new Vector3(1f, 0.97f, 1f);

                    // A deeper groove, a dimple at the top and a hint of a point at the bottom.
                    radius *= 1f - (0.11f * Bump(AngleDifference(theta, 0f), 0f, 0.35f) * sinPhi);
                    radius *= 1f - (0.08f * Bump(phi, 0f, 0.4f)) + (0.05f * Bump(phi, Mathf.PI, 0.25f));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(shape), shape, "Unknown fruit shape.");
            }

            return Vector3.Scale(direction * radius, axes);
        }

        private static void AddBody(
            FruitShape shape, List<Vector3> positions, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            int first = positions.Count;
            int columns = Segments + 1;
            for (int ring = 0; ring <= Rings; ring++)
            {
                float phi = Mathf.PI * ring / Rings;
                for (int segment = 0; segment <= Segments; segment++)
                {
                    float theta = 2f * Mathf.PI * segment / Segments;
                    positions.Add(Surface(shape, theta, phi));
                    normals.Add(BodyNormal(shape, theta, phi));

                    // Across by the turn, up by how near the top, in the part of the picture left for the body.
                    uvs.Add(new Vector2(
                        segment / (float)Segments,
                        StemStripHeight + ((1f - StemStripHeight) * (1f - (ring / (float)Rings)))));
                }
            }

            var local = new List<int>();
            for (int ring = 0; ring < Rings; ring++)
            {
                for (int segment = 0; segment < Segments; segment++)
                {
                    int a = first + (ring * columns) + segment;
                    int b = a + 1;
                    int c = a + columns;
                    int d = c + 1;
                    AddIfSolid(positions, local, a, b, c);
                    AddIfSolid(positions, local, b, d, c);
                }
            }

            AppendOutward(positions, local, triangles);
        }

        // The normal comes from how the surface changes: across the fruit by turning, and down it by the angle. The cross
        // product of the two points outward, because of the order they are taken in.
        private static Vector3 BodyNormal(FruitShape shape, float theta, float phi)
        {
            float phiMiddle = Mathf.Clamp(phi, PoleMargin, Mathf.PI - PoleMargin);
            Vector3 alongTurn = Surface(shape, theta + NormalStep, phiMiddle) - Surface(shape, theta - NormalStep, phiMiddle);
            Vector3 alongAngle = Surface(shape, theta, phiMiddle + NormalStep) - Surface(shape, theta, phiMiddle - NormalStep);
            return Vector3.Cross(alongTurn, alongAngle).normalized;
        }

        private static void AddStem(
            FruitSpec spec, List<Vector3> positions, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            float top = Surface(spec.Shape, 0f, 0f).y;
            var baseCentre = new Vector3(0f, top - StemSink, 0f);
            var tipCentre = new Vector3(StemLean * spec.StemLength, top - StemSink + spec.StemLength, 0f);
            int first = positions.Count;

            // The whole stem uses one small patch of brown in the strip at the bottom of the skin picture.
            Vector2 patch = new Vector2(0.1f, StemStripHeight * 0.4f);

            // Sides.
            for (int i = 0; i <= StemSides; i++)
            {
                float angle = 2f * Mathf.PI * i / StemSides;
                var around = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                positions.Add(baseCentre + (around * StemBaseRadius));
                positions.Add(tipCentre + (around * StemTipRadius));
                normals.Add(around);
                normals.Add(around);
                uvs.Add(patch);
                uvs.Add(patch);
            }

            // Caps: a centre and a ring each, with their own normals, so the edge is sharp.
            int baseCapCentre = positions.Count;
            positions.Add(baseCentre);
            normals.Add(Vector3.down);
            uvs.Add(patch);
            int baseCapRing = positions.Count;
            for (int i = 0; i <= StemSides; i++)
            {
                float angle = 2f * Mathf.PI * i / StemSides;
                positions.Add(baseCentre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * StemBaseRadius));
                normals.Add(Vector3.down);
                uvs.Add(patch);
            }

            int tipCapCentre = positions.Count;
            positions.Add(tipCentre);
            normals.Add(Vector3.up);
            uvs.Add(patch);
            int tipCapRing = positions.Count;
            for (int i = 0; i <= StemSides; i++)
            {
                float angle = 2f * Mathf.PI * i / StemSides;
                positions.Add(tipCentre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * StemTipRadius));
                normals.Add(Vector3.up);
                uvs.Add(patch);
            }

            var local = new List<int>();
            for (int i = 0; i < StemSides; i++)
            {
                int bottomLeft = first + (i * 2);
                int topLeft = bottomLeft + 1;
                int bottomRight = bottomLeft + 2;
                int topRight = bottomLeft + 3;
                local.Add(bottomLeft);
                local.Add(bottomRight);
                local.Add(topLeft);
                local.Add(topLeft);
                local.Add(bottomRight);
                local.Add(topRight);

                // A cap meets the side along a ring, and the two must run along that ring in opposite directions, or the
                // shell is not closed. The side goes up the angle along its bottom and down it along its top.
                local.Add(baseCapCentre);
                local.Add(baseCapRing + i + 1);
                local.Add(baseCapRing + i);
                local.Add(tipCapCentre);
                local.Add(tipCapRing + i);
                local.Add(tipCapRing + i + 1);
            }

            AppendOutward(positions, local, triangles);
        }

        // Keeps the triangle unless it has no area, which is what the very top and bottom rings of the body make.
        internal static void AddIfSolid(List<Vector3> positions, List<int> into, int a, int b, int c)
        {
            if (Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]).sqrMagnitude < DegenerateArea * DegenerateArea)
            {
                return;
            }

            into.Add(a);
            into.Add(b);
            into.Add(c);
        }

        // Adds a closed shell's triangles, turned around if they came out facing inward.
        internal static void AppendOutward(List<Vector3> positions, List<int> shell, List<int> into)
        {
            float volume = 0f;
            for (int i = 0; i < shell.Count; i += 3)
            {
                volume += Vector3.Dot(positions[shell[i]], Vector3.Cross(positions[shell[i + 1]], positions[shell[i + 2]]));
            }

            bool inward = volume < 0f;
            for (int i = 0; i < shell.Count; i += 3)
            {
                into.Add(shell[i]);
                into.Add(inward ? shell[i + 2] : shell[i + 1]);
                into.Add(inward ? shell[i + 1] : shell[i + 2]);
            }
        }

        // A smooth hill of height 1 centred on a value, with the given width.
        private static float Bump(float value, float centre, float width)
        {
            float x = (value - centre) / width;
            return Mathf.Exp(-(x * x));
        }

        // The shortest way round from one angle to another, from -pi to pi.
        private static float AngleDifference(float angle, float other)
        {
            float difference = Mathf.Repeat(angle - other + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
            return difference;
        }
    }
}
