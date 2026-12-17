using System.Collections.Generic;
using NUnit.Framework;
using SliceRush.EditorTools;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SliceRush.Tests.EditMode
{
    public sealed class MeshHalverTests
    {
        private const float Epsilon = 1e-4f;

        private Mesh _sphere;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            GameObject primitive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _sphere = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        [Test]
        public void TheSphereWeCutIsItselfClosedAndFacesOutwards()
        {
            Assert.That(_sphere.isReadable, Is.True, "The built-in sphere must be readable for the setup to cut it.");
            Assert.That(MeshChecks.CountOpenEdges(_sphere), Is.Zero);
            Assert.That(MeshChecks.SignedVolume(_sphere), Is.GreaterThan(0f));
        }

        [Test]
        public void EveryVertexOfEachHalfIsOnItsOwnSideOfThePlane()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));

            foreach (Vector3 vertex in halves.Positive.vertices)
            {
                Assert.That(vertex.y, Is.GreaterThanOrEqualTo(-Epsilon));
            }

            foreach (Vector3 vertex in halves.Negative.vertices)
            {
                Assert.That(vertex.y, Is.LessThanOrEqualTo(Epsilon));
            }

            Assert.That(halves.Positive.vertices, Is.Not.Empty);
            Assert.That(halves.Negative.vertices, Is.Not.Empty);
        }

        [Test]
        public void BothHalvesAreClosedSolidsWithAFlatCutFace()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));

            Assert.That(halves.CapLoops, Is.EqualTo(1));
            Assert.That(halves.ProblemLoops, Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Positive), Is.Zero, "The upper half has a hole or a crack.");
            Assert.That(MeshChecks.CountOpenEdges(halves.Negative), Is.Zero, "The lower half has a hole or a crack.");
            Assert.That(MeshChecks.SignedVolume(halves.Positive), Is.GreaterThan(0f), "The upper half is inside out.");
            Assert.That(MeshChecks.SignedVolume(halves.Negative), Is.GreaterThan(0f), "The lower half is inside out.");
        }

        [Test]
        public void TheTwoVolumesAddUpToTheWholeAndEachIsHalf()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));
            float whole = MeshChecks.Volume(_sphere);
            float upper = MeshChecks.Volume(halves.Positive);
            float lower = MeshChecks.Volume(halves.Negative);

            Assert.That(upper + lower, Is.EqualTo(whole).Within(whole * 1e-4f));

            // The built-in sphere is not quite mirrored about its equator, so each half is only close to half.
            Assert.That(upper, Is.EqualTo(whole * 0.5f).Within(whole * 0.01f));
            Assert.That(lower, Is.EqualTo(whole * 0.5f).Within(whole * 0.01f));
        }

        [Test]
        public void TheCombinedBoundsAreTheOriginalBounds()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));

            Bounds combined = halves.Positive.bounds;
            combined.Encapsulate(halves.Negative.bounds);

            Assert.That(combined.min.x, Is.EqualTo(_sphere.bounds.min.x).Within(Epsilon));
            Assert.That(combined.min.y, Is.EqualTo(_sphere.bounds.min.y).Within(Epsilon));
            Assert.That(combined.min.z, Is.EqualTo(_sphere.bounds.min.z).Within(Epsilon));
            Assert.That(combined.max.x, Is.EqualTo(_sphere.bounds.max.x).Within(Epsilon));
            Assert.That(combined.max.y, Is.EqualTo(_sphere.bounds.max.y).Within(Epsilon));
            Assert.That(combined.max.z, Is.EqualTo(_sphere.bounds.max.z).Within(Epsilon));
        }

        [Test]
        public void TheCutFaceIsItsOwnLastSubmeshOnBothHalves()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));

            Assert.That(halves.CapSubmesh, Is.EqualTo(_sphere.subMeshCount));
            Assert.That(halves.Positive.subMeshCount, Is.EqualTo(_sphere.subMeshCount + 1));
            Assert.That(halves.Negative.subMeshCount, Is.EqualTo(_sphere.subMeshCount + 1));
            AssertCapSubmesh(halves.Positive, halves.CapSubmesh, Vector3.up, -1f);
            AssertCapSubmesh(halves.Negative, halves.CapSubmesh, Vector3.up, 1f);
        }

        [Test]
        public void TheCutFaceUsesTheWholeTextureSoARoundPictureReachesTheRim()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));

            foreach (Mesh half in new[] { halves.Positive, halves.Negative })
            {
                Vector2 min = Vector2.one;
                Vector2 max = Vector2.zero;
                foreach (int index in half.GetTriangles(halves.CapSubmesh))
                {
                    Vector2 uv = half.uv[index];
                    Assert.That(uv.x, Is.InRange(-Epsilon, 1f + Epsilon));
                    Assert.That(uv.y, Is.InRange(-Epsilon, 1f + Epsilon));
                    min = Vector2.Min(min, uv);
                    max = Vector2.Max(max, uv);
                }

                Assert.That(min.x, Is.EqualTo(0f).Within(Epsilon));
                Assert.That(min.y, Is.EqualTo(0f).Within(Epsilon));
                Assert.That(max.x, Is.EqualTo(1f).Within(Epsilon));
                Assert.That(max.y, Is.EqualTo(1f).Within(Epsilon));
            }
        }

        [Test]
        public void AnAngledPlaneThroughTheMiddleStillGivesTwoClosedHalves()
        {
            var normal = new Vector3(1f, 1f, 0.5f);

            MeshHalves halves = Track(MeshHalver.Cut(_sphere, normal, 0f));

            Assert.That(halves.ProblemLoops, Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Positive), Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Negative), Is.Zero);
            float whole = MeshChecks.Volume(_sphere);
            Assert.That(MeshChecks.Volume(halves.Positive) + MeshChecks.Volume(halves.Negative), Is.EqualTo(whole).Within(whole * 1e-4f));
            Assert.That(MeshChecks.Volume(halves.Positive), Is.EqualTo(whole * 0.5f).Within(whole * 0.02f));
            AssertCapSubmesh(halves.Positive, halves.CapSubmesh, normal.normalized, -1f);
            AssertCapSubmesh(halves.Negative, halves.CapSubmesh, normal.normalized, 1f);
        }

        [Test]
        public void APlaneOffCentreCutsOffASmallerCap()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0.3f));

            Assert.That(halves.ProblemLoops, Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Positive), Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Negative), Is.Zero);
            Assert.That(MeshChecks.Volume(halves.Positive), Is.LessThan(MeshChecks.Volume(halves.Negative)));
            float whole = MeshChecks.Volume(_sphere);
            Assert.That(MeshChecks.Volume(halves.Positive) + MeshChecks.Volume(halves.Negative), Is.EqualTo(whole).Within(whole * 1e-4f));
        }

        [Test]
        public void APlaneThatMissesTheMeshLeavesOneSideEmpty()
        {
            MeshHalves halves = MeshHalver.Cut(_sphere, Vector3.up, 10f);
            _made.Add(halves.Negative);

            Assert.That(halves.Positive, Is.Null);
            Assert.That(halves.Negative, Is.Not.Null);
            Assert.That(halves.CapLoops, Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Negative), Is.Zero);
        }

        [Test]
        public void NormalsAndUvsComeAlongAndStayUsable()
        {
            MeshHalves halves = Track(MeshHalver.Cut(_sphere, Vector3.up, 0f));

            foreach (Mesh half in new[] { halves.Positive, halves.Negative })
            {
                Assert.That(half.normals.Length, Is.EqualTo(half.vertexCount));
                Assert.That(half.uv.Length, Is.EqualTo(half.vertexCount));
                foreach (Vector3 normal in half.normals)
                {
                    Assert.That(normal.magnitude, Is.EqualTo(1f).Within(1e-3f));
                }
            }
        }

        [Test]
        public void ACrossingThatMakesTwoSeparateOutlinesIsFilledTwice()
        {
            Mesh torus = Track(MakeTorus(1f, 0.3f, 32, 16));

            // The torus lies flat round the Z axis. A plane through that axis cuts it in two round slices.
            MeshHalves halves = Track(MeshHalver.Cut(torus, Vector3.right, 0f));

            Assert.That(halves.CapLoops, Is.EqualTo(2));
            Assert.That(halves.ProblemLoops, Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Positive), Is.Zero);
            Assert.That(MeshChecks.CountOpenEdges(halves.Negative), Is.Zero);
            float whole = MeshChecks.Volume(torus);
            Assert.That(MeshChecks.Volume(halves.Positive) + MeshChecks.Volume(halves.Negative), Is.EqualTo(whole).Within(whole * 1e-3f));
        }

        [Test]
        public void ABadRequestSaysWhatIsWrong()
        {
            Assert.That(() => MeshHalver.Cut(null, Vector3.up, 0f), Throws.ArgumentNullException);
            Assert.That(() => MeshHalver.Cut(_sphere, Vector3.zero, 0f), Throws.ArgumentException);

            var unreadable = new Mesh { name = "Unreadable" };
            unreadable.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            unreadable.triangles = new[] { 0, 1, 2 };
            unreadable.UploadMeshData(true);
            _made.Add(unreadable);
            Assert.That(() => MeshHalver.Cut(unreadable, Vector3.up, 0f), Throws.InvalidOperationException.With.Message.Contains("Read/Write"));

            var empty = new Mesh { name = "Empty" };
            _made.Add(empty);
            Assert.That(() => MeshHalver.Cut(empty, Vector3.up, 0f), Throws.ArgumentException);
        }

        // The cap submesh's triangles lie on the plane, face the given way and its vertices carry the flat normal.
        private static void AssertCapSubmesh(Mesh half, int capSubmesh, Vector3 planeNormal, float facing)
        {
            int[] indices = half.GetTriangles(capSubmesh);
            Assert.That(indices.Length, Is.GreaterThan(0), "The cap has no triangles.");
            Vector3[] vertices = half.vertices;
            Vector3[] normals = half.normals;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]];
                Vector3 b = vertices[indices[i + 1]];
                Vector3 c = vertices[indices[i + 2]];
                Assert.That(Vector3.Dot(planeNormal, a), Is.EqualTo(0f).Within(Epsilon), "The cap is not flat.");
                Vector3 faceNormal = Vector3.Cross(b - a, c - a);
                Assert.That(Vector3.Dot(faceNormal, planeNormal) * facing, Is.GreaterThan(0f), "The cap faces the wrong way.");
                Assert.That(Vector3.Dot(normals[indices[i]], planeNormal) * facing, Is.GreaterThan(0.99f), "The cap's vertex normal is wrong.");
            }
        }

        private MeshHalves Track(MeshHalves halves)
        {
            _made.Add(halves.Positive);
            _made.Add(halves.Negative);
            return halves;
        }

        private Mesh Track(Mesh mesh)
        {
            _made.Add(mesh);
            return mesh;
        }

        // A doughnut lying in the XY plane round the Z axis, wound so it faces outwards.
        private static Mesh MakeTorus(float major, float minor, int around, int tube)
        {
            var positions = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < around; i++)
            {
                float theta = i * Mathf.PI * 2f / around;
                for (int j = 0; j < tube; j++)
                {
                    float phi = j * Mathf.PI * 2f / tube;
                    float ring = major + (minor * Mathf.Cos(phi));
                    positions.Add(new Vector3(ring * Mathf.Cos(theta), ring * Mathf.Sin(theta), minor * Mathf.Sin(phi)));
                }
            }

            for (int i = 0; i < around; i++)
            {
                for (int j = 0; j < tube; j++)
                {
                    int a = (i * tube) + j;
                    int b = (((i + 1) % around) * tube) + j;
                    int c = (((i + 1) % around) * tube) + ((j + 1) % tube);
                    int d = (i * tube) + ((j + 1) % tube);
                    triangles.AddRange(new[] { a, b, c, a, c, d });
                }
            }

            var mesh = new Mesh { name = "Torus" };
            mesh.SetVertices(positions);
            mesh.SetTriangles(triangles, 0);
            if (MeshChecks.SignedVolume(mesh) < 0f)
            {
                triangles.Reverse();
                mesh.SetTriangles(triangles, 0);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
