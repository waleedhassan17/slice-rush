using SliceRush.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Draws the blade's trail. Rebuilds one mesh per frame in buffers that are created once, so
    /// drawing allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BladeTrailRenderer : MonoBehaviour
    {
        // Unity would otherwise recalculate and check things that are already known here.
        private const MeshUpdateFlags UpdateFlags = MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontValidateIndices
            | MeshUpdateFlags.DontNotifyMeshUsers
            | MeshUpdateFlags.DontResetBoneBounds;

        // Larger than any screen. The trail is always in view, so there is nothing to cull.
        private static readonly Bounds AlwaysVisible = new Bounds(Vector3.zero, Vector3.one * 1000f);

        [SerializeField] private Blade _blade;

        [Tooltip("While this says the blade is stunned, the trail is drawn grey. Optional.")]
        [SerializeField] private BladeStun _stun;

        private readonly BladeRibbon _ribbon = new BladeRibbon();
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Gradient _stunnedColor;

        private void Awake()
        {
            // The ribbon is built in world space.
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            _mesh = new Mesh { name = "Blade Trail", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(BladeRibbon.MaxVertices, BladeRibbonVertex.Layout);
            _mesh.SetIndexBufferParams(BladeRibbon.MaxIndices, IndexFormat.UInt16);
            _mesh.subMeshCount = 1;
            _mesh.bounds = AlwaysVisible;

            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            _stunnedColor = MakeStunnedGradient();
        }

        /// <summary>True while the trail is drawn in the stunned grey.</summary>
        public bool IsGrey { get; private set; }

        private void OnDisable()
        {
            _renderer.enabled = false;
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
        }

        private void LateUpdate()
        {
            BladeSettings settings = _blade.Settings;
            IsGrey = _stun != null && _stun.IsStunned;
            _ribbon.Build(
                _blade.Points, _blade.Now, settings.TrailLifetime, settings.MaxWidth, settings.MinWidth,
                IsGrey ? _stunnedColor : settings.Color);

            bool isVisible = _ribbon.IndexCount > 0;
            _renderer.enabled = isVisible;
            if (isVisible)
            {
                Upload();
            }
        }

        // Dull and half see-through: it reads as dead without relying on hue.
        private static Gradient MakeStunnedGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.62f, 0.62f, 0.62f), 0f),
                    new GradientColorKey(new Color(0.38f, 0.38f, 0.38f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.75f, 0f),
                    new GradientAlphaKey(0.75f, 1f)
                });
            return gradient;
        }

        private void Upload()
        {
            _mesh.SetVertexBufferData(_ribbon.Vertices, 0, 0, _ribbon.VertexCount, 0, UpdateFlags);
            _mesh.SetIndexBufferData(_ribbon.Indices, 0, 0, _ribbon.IndexCount, UpdateFlags);
            var subMesh = new SubMeshDescriptor(0, _ribbon.IndexCount)
            {
                bounds = AlwaysVisible,
                vertexCount = _ribbon.VertexCount
            };
            _mesh.SetSubMesh(0, subMesh, UpdateFlags);
        }
    }
}
