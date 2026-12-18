using System.Collections.Generic;
using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Makes the seed-pod bomb's mesh from nothing: a round body with cone-shaped spikes pushed out of it in a spread
    /// of directions, and a short fuse standing on top. It is a closed solid. The spike height is also written to the UV
    /// so the skin picture can put pale tips on a dark body, which makes the bomb readable without colour. Nothing
    /// here is random, so it comes out the same every time.
    /// </summary>
    internal static class BombMeshBuilder
    {
        /// <summary>The radius of the round body.</summary>
        public const float BodyRadius = 0.36f;

        /// <summary>How far a spike sticks out of the body at its tip.</summary>
        public const float SpikeLength = 0.16f;

        /// <summary>How far down the skin picture the fuse's strip reaches. The body uses the rest.</summary>
        public const float FuseStripHeight = 0.10f;

        /// <summary>Where the spark of the fuse is, in the bomb's own space.</summary>
        public static readonly Vector3 FuseTip = new Vector3(0.07f, BodyRadius + 0.2f, 0f);

        // Around the bomb and from top to bottom. Enough that a spike is made of several steps and looks round.
        private const int Segments = 64;
        private const int Rings = 40;

        // A spike covers this angle either side of its direction, and is sharpest at the tip.
        private const float SpikeHalfAngle = 0.36f;
        private const float SpikeSharpness = 1.6f;

        // Spikes are spread by the golden angle. This many are tried and the ones too near the fuse are left out.
        private const int TriedSpikes = 15;
        private const float FuseClearance = 0.5f;

        private const float PoleMargin = 0.01f;
        private const float NormalStep = 1e-3f;

        private const int FuseSides = 8;
        private const float FuseBaseRadius = 0.06f;
        private const float FuseTipRadius = 0.04f;
        private const float FuseSink = 0.08f;

        /// <summary>The directions the spikes point in, as unit vectors. A new array each call.</summary>
        public static Vector3[] SpikeDirections()
        {
            var directions = new List<Vector3>();
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < TriedSpikes; i++)
            {
                float y = 1f - (2f * (i + 0.5f) / TriedSpikes);
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - (y * y)));
                float angle = i * golden;
                var direction = new Vector3(Mathf.Cos(angle) * ring, y, Mathf.Sin(angle) * ring);
                if (Mathf.Acos(Mathf.Clamp(y, -1f, 1f)) > FuseClearance)
                {
                    directions.Add(direction);
                }
            }

            return directions.ToArray();
        }

        /// <summary>Builds the mesh.</summary>
        public static Mesh Build()
        {
            Vector3[] spikes = SpikeDirections();
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            AddBody(spikes, positions, normals, uvs, triangles);
            AddFuse(positions, normals, uvs, triangles);

            var mesh = new Mesh { name = "SeedPodBomb" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>How far out of the body the surface is in a direction: 0 in the valleys, <see cref="SpikeLength"/> at a tip.</summary>
        public static float SpikeHeight(Vector3[] spikes, Vector3 direction)
        {
            float height = 0f;
            for (int i = 0; i < spikes.Length; i++)
            {
                float angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(spikes[i], direction), -1f, 1f));
                float t = 1f - (angle / SpikeHalfAngle);
                if (t > 0f)
                {
                    height += Mathf.Pow(t, SpikeSharpness);
                }
            }

            return Mathf.Min(1f, height) * SpikeLength;
        }

        /// <summary>A point on the body for a turn around it (theta) and an angle down from the top (phi).</summary>
        public static Vector3 Surface(Vector3[] spikes, float theta, float phi)
        {
            float sinPhi = Mathf.Sin(phi);
            var direction = new Vector3(sinPhi * Mathf.Cos(theta), Mathf.Cos(phi), sinPhi * Mathf.Sin(theta));
            return direction * (BodyRadius + SpikeHeight(spikes, direction));
        }

        private static void AddBody(
            Vector3[] spikes, List<Vector3> positions, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            int first = positions.Count;
            int columns = Segments + 1;
            for (int ring = 0; ring <= Rings; ring++)
            {
                float phi = Mathf.PI * ring / Rings;
                for (int segment = 0; segment <= Segments; segment++)
                {
                    float theta = 2f * Mathf.PI * segment / Segments;
                    Vector3 point = Surface(spikes, theta, phi);
                    positions.Add(point);
                    normals.Add(BodyNormal(spikes, theta, phi));

                    // Across by the turn, and up the picture by how far out of the body this point is: valleys low, tips high.
                    float height = SpikeHeight(spikes, point.normalized) / SpikeLength;
                    uvs.Add(new Vector2(segment / (float)Segments, FuseStripHeight + ((1f - FuseStripHeight) * height)));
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
                    FruitMeshBuilder.AddIfSolid(positions, local, a, b, c);
                    FruitMeshBuilder.AddIfSolid(positions, local, b, d, c);
                }
            }

            FruitMeshBuilder.AppendOutward(positions, local, triangles);
        }

        private static Vector3 BodyNormal(Vector3[] spikes, float theta, float phi)
        {
            float phiMiddle = Mathf.Clamp(phi, PoleMargin, Mathf.PI - PoleMargin);
            Vector3 alongTurn = Surface(spikes, theta + NormalStep, phiMiddle) - Surface(spikes, theta - NormalStep, phiMiddle);
            Vector3 alongAngle = Surface(spikes, theta, phiMiddle + NormalStep) - Surface(spikes, theta, phiMiddle - NormalStep);
            return Vector3.Cross(alongTurn, alongAngle).normalized;
        }

        // A short closed tube from just inside the top of the body up to the fuse tip, with flat caps.
        private static void AddFuse(List<Vector3> positions, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            var baseCentre = new Vector3(0f, BodyRadius - FuseSink, 0f);
            Vector3 tipCentre = FuseTip;
            int first = positions.Count;

            // The whole fuse uses one small patch in the strip at the bottom of the skin picture.
            var patch = new Vector2(0.1f, FuseStripHeight * 0.5f);

            for (int i = 0; i <= FuseSides; i++)
            {
                float angle = 2f * Mathf.PI * i / FuseSides;
                var around = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                positions.Add(baseCentre + (around * FuseBaseRadius));
                positions.Add(tipCentre + (around * FuseTipRadius));
                normals.Add(around);
                normals.Add(around);
                uvs.Add(patch);
                uvs.Add(patch);
            }

            int baseCapCentre = positions.Count;
            positions.Add(baseCentre);
            normals.Add(Vector3.down);
            uvs.Add(patch);
            int baseCapRing = positions.Count;
            for (int i = 0; i <= FuseSides; i++)
            {
                float angle = 2f * Mathf.PI * i / FuseSides;
                positions.Add(baseCentre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * FuseBaseRadius));
                normals.Add(Vector3.down);
                uvs.Add(patch);
            }

            int tipCapCentre = positions.Count;
            positions.Add(tipCentre);
            normals.Add(Vector3.up);
            uvs.Add(patch);
            int tipCapRing = positions.Count;
            for (int i = 0; i <= FuseSides; i++)
            {
                float angle = 2f * Mathf.PI * i / FuseSides;
                positions.Add(tipCentre + (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * FuseTipRadius));
                normals.Add(Vector3.up);
                uvs.Add(patch);
            }

            var local = new List<int>();
            for (int i = 0; i < FuseSides; i++)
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

                // The two caps run along their rings opposite to the side, so the shell is closed.
                local.Add(baseCapCentre);
                local.Add(baseCapRing + i + 1);
                local.Add(baseCapRing + i);
                local.Add(tipCapCentre);
                local.Add(tipCapRing + i);
                local.Add(tipCapRing + i + 1);
            }

            FruitMeshBuilder.AppendOutward(positions, local, triangles);
        }
    }
}
