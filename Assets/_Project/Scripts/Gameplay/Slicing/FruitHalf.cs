using System.Collections.Generic;
using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// One half of a cut fruit. It flies like the whole fruit did, under gravity, turns to show its flesh, and goes
    /// back to its pool once it has fallen off the bottom of the screen. It can never be cut again.
    /// </summary>
    /// <remarks>
    /// The half's mesh has the cut face in the plane where local Y is 0. Local X then lies along the swipe, so
    /// turning the object by the swipe's angle puts the cut along the blade's path.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class FruitHalf : Launchable
    {
        [SerializeField] private MeshFilter _filter;
        [SerializeField] private MeshRenderer _renderer;

        // Reused, so setting the two materials makes no garbage.
        private readonly List<Material> _materials = new List<Material>(2);
        private CameraBounds _bounds;
        private ObjectPool<FruitHalf> _pool;
        private bool _isLeft;
        private float _startTilt;
        private float _tumbleSpeed;

        /// <summary>Halves can never be cut.</summary>
        public override bool CanBeSliced => false;

        /// <summary>The half on the left of the blade's direction, as opposed to the right.</summary>
        public bool IsLeft => _isLeft;

        /// <summary>The way the cut face points in the world right now. Toward the camera is the negative Z direction.</summary>
        public Vector3 CapNormal => transform.rotation * new Vector3(0f, _isLeft ? -1f : 1f, 0f);

        /// <summary>Sets what the half needs from the scene. Call after taking it from the pool and before configuring it.</summary>
        public void Bind(GameplayClock clock, CameraBounds bounds, ObjectPool<FruitHalf> pool)
        {
            Bind(clock);
            _bounds = bounds;
            _pool = pool;
        }

        /// <summary>Shows a mesh with its two materials. The mesh's last submesh is the cut face.</summary>
        /// <param name="mesh">The half mesh.</param>
        /// <param name="skin">Material for the fruit's skin, the first submesh.</param>
        /// <param name="flesh">Material for the cut face, the last submesh.</param>
        /// <param name="isLeft">Whether this is the half on the left of the swipe.</param>
        /// <param name="baseRadius">The fruit's radius at scale 1, so the half leaves the screen at the right moment.</param>
        public void Configure(Mesh mesh, Material skin, Material flesh, bool isLeft, float baseRadius)
        {
            _filter.sharedMesh = mesh;
            _materials.Clear();
            _materials.Add(skin);
            _materials.Add(flesh);
            _renderer.SetSharedMaterials(_materials);
            _isLeft = isLeft;
            SetBaseRadius(baseRadius);
        }

        /// <summary>
        /// Sets how the half turns about the swipe line, which shows its flesh. Call before <c>Launch</c>.
        /// </summary>
        /// <param name="startTilt">Degrees at the cut. Positive turns the left half's flesh toward the camera.</param>
        /// <param name="degreesPerSecond">How fast it keeps turning.</param>
        public void SetTumble(float startTilt, float degreesPerSecond)
        {
            _startTilt = startTilt;
            _tumbleSpeed = degreesPerSecond;
        }

        /// <summary>Gives the half back to its pool.</summary>
        public void ReturnToPool()
        {
            if (_pool == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A fruit half that was never bound to a pool can't return to one.", this);
                return;
            }

            _pool.Release(this);
        }

        /// <inheritdoc />
        public override void OnGet()
        {
            base.OnGet();
            _startTilt = 0f;
            _tumbleSpeed = 0f;
        }

        /// <inheritdoc />
        protected override Quaternion ComputeRotation(float zAngle)
        {
            // First tumble about the swipe line (local X), then turn that to the swipe's direction.
            return Quaternion.Euler(0f, 0f, zAngle) * Quaternion.Euler(_startTilt + (_tumbleSpeed * Age), 0f, 0f);
        }

        /// <inheritdoc />
        protected override void OnStepped()
        {
            if (_bounds != null && Velocity.y < 0f && Position.y + Radius < _bounds.Visible.yMin)
            {
                ReturnToPool();
            }
        }
    }
}
