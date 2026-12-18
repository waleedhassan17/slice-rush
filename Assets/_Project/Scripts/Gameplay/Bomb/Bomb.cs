using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// A spiky seed-pod bomb. It flies like a fruit, but cutting it sets it off: it publishes <see cref="BombHit"/>
    /// and goes back to its pool, with no halves and no juice. A bomb that falls off the screen is harmless and silent.
    /// <para>
    /// It can be told apart without colour. The spikes make it a star-shaped silhouette with pale tips on a dark body,
    /// and a bright core pulses in its middle. The core is a sprite that always faces the camera and doesn't spin
    /// with the pod, so it is never turned away. The pulse runs on real time, so it carries on through a freeze.
    /// A small fuse at the top throws sparks.
    /// </para>
    /// While it is in the air it is <i>armed</i>: <see cref="BombArmed"/> and <see cref="BombDisarmed"/> are published
    /// around that, so a ticking loop can follow them once audio exists.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Bomb : Launchable
    {
        /// <summary>The id of the bomb kind in events that carry a fruit id.</summary>
        public const string BombId = "bomb";

        // The pulse of the core. Starting values: how it looks is checked by eye.
        private const float PulseHertz = 3.2f;
        private const float CoreScaleLow = 0.8f;
        private const float CoreScaleHigh = 1.12f;
        private const float CoreAlphaLow = 0.72f;

        // How far in front of the bomb's centre the core sits, in bomb radii, so it is never hidden inside the pod.
        private const float CoreDistanceInRadii = 1.12f;

        [Tooltip("The mesh that shows the pod.")]
        [SerializeField] private MeshFilter _filter;

        [SerializeField] private MeshRenderer _renderer;

        [Tooltip("The glowing core. A sprite that faces the camera.")]
        [SerializeField] private SpriteRenderer _core;

        [Tooltip("The sparks at the fuse.")]
        [SerializeField] private ParticleSystem _fuse;

        private FruitData _data;
        private CameraBounds _bounds;
        private ObjectPool<Bomb> _pool;
        private Transform _selfTransform;
        private Transform _coreTransform;
        private float _coreBaseScale = 1f;
        private Color _coreColor = Color.white;
        private bool _isArmed;

        /// <summary>What it is doing. A bomb that is back in the pool keeps the state it ended in until it is taken out again.</summary>
        public FruitState State { get; private set; }

        /// <summary>The kind it was last set up as. Null before <see cref="Configure"/>.</summary>
        public FruitData Data => _data;

        /// <summary>True from the launch until it is cut, missed or cleared.</summary>
        public bool IsArmed => _isArmed;

        /// <summary>The glowing core, so a test can check it is there and how bright it is.</summary>
        public SpriteRenderer Core => _core;

        /// <summary>The fuse sparks.</summary>
        public ParticleSystem Fuse => _fuse;

        /// <summary>A bomb can be cut while it flies, and only once.</summary>
        public override bool CanBeSliced => State == FruitState.Flying;

        /// <summary>Sets what the bomb needs from the scene. Call after taking it from the pool and before launching it.</summary>
        /// <param name="clock">The source of its time step.</param>
        /// <param name="bounds">Tells it where the bottom of the screen is.</param>
        /// <param name="pool">The pool it returns to.</param>
        public void Bind(GameplayClock clock, CameraBounds bounds, ObjectPool<Bomb> pool)
        {
            Bind(clock);
            _bounds = bounds;
            _pool = pool;
        }

        /// <summary>
        /// Gives the bomb its mesh, material and size. Call after taking it from the pool and before launching it,
        /// because the size is read when it launches. Allocates nothing.
        /// </summary>
        /// <param name="data">The bomb's data. Its behaviour must be Bomb.</param>
        public void Configure(FruitData data)
        {
            if (data == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A bomb can't be set up from no data.", this);
                return;
            }

            if (data.Behaviour != FruitBehaviour.Bomb)
            {
                GameLog.Error(LogCategory.Gameplay, $"'{data.name}' is not a bomb. A Bomb can only be set up from data whose behaviour is Bomb.", this);
                return;
            }

            _data = data;
            _filter.sharedMesh = data.WholeMesh;
            _renderer.sharedMaterial = data.SkinMaterial;
            _coreColor = data.JuiceColor;
            SetBaseRadius(data.Radius);
        }

        /// <summary>
        /// Sets the bomb off. Publishes <see cref="BombHit"/> and goes back to the pool. Does nothing and returns false
        /// if it isn't flying, which includes one that was cut already.
        /// </summary>
        public override bool TryCut(in SliceResult result, SliceKit kit)
        {
            if (State != FruitState.Flying)
            {
                return false;
            }

            State = FruitState.Sliced;
            Halt();
            Vector2 where = Position;
            int spawnId = SpawnId;
            Disarm();
            EventBus.Publish(new BombHit(spawnId, where, result.SwipeId));
            ReturnToPool();
            return true;
        }

        /// <summary>Gives the bomb back to the pool it came from.</summary>
        public void ReturnToPool()
        {
            if (_pool == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A bomb that was never bound to a pool can't return to one.", this);
                return;
            }

            _pool.Release(this);
        }

        /// <inheritdoc />
        public override void OnGet()
        {
            base.OnGet();
            State = FruitState.Waiting;
            _isArmed = false;
            StopFuse();
            ShowCore(0f);
        }

        /// <inheritdoc />
        public override void OnRelease()
        {
            // Cleared or released without being cut: the ticking must still stop.
            Disarm();
            base.OnRelease();
            StopFuse();
        }

        /// <inheritdoc />
        protected override void Awake()
        {
            base.Awake();
            _selfTransform = transform;
            _coreTransform = _core != null ? _core.transform : null;
            if (_coreTransform != null)
            {
                _coreBaseScale = _coreTransform.localScale.x;
            }
        }

        /// <inheritdoc />
        protected override void OnLaunched()
        {
            State = FruitState.Flying;
            _isArmed = true;
            if (_fuse != null)
            {
                _fuse.Clear(true);
                _fuse.Play(true);
            }

            EventBus.Publish(new BombArmed(SpawnId, Position));
        }

        /// <inheritdoc />
        protected override void OnStepped()
        {
            if (State != FruitState.Flying || _bounds == null)
            {
                return;
            }

            // Falling and completely below the screen, after having been up. Nothing happens: the player let it go.
            if (Velocity.y < 0f && Position.y + Radius < _bounds.Visible.yMin)
            {
                State = FruitState.Missed;
                Halt();
                Disarm();
                ReturnToPool();
            }
        }

        // After every step of the frame, so the core sits on the bomb's final place.
        private void LateUpdate()
        {
            if (State != FruitState.Flying)
            {
                return;
            }

            float wave = 0.5f + (0.5f * Mathf.Sin(FrameTime.UnscaledNow * PulseHertz * Mathf.PI * 2f));
            ShowCore(wave);
        }

        // Puts the core in front of the pod at the given point of its pulse (0 to 1). The core never spins with the pod.
        private void ShowCore(float wave)
        {
            if (_core == null || _coreTransform == null || _selfTransform == null)
            {
                return;
            }

            _coreTransform.SetPositionAndRotation(
                _selfTransform.position + (Vector3.back * (Radius * CoreDistanceInRadii)),
                Quaternion.identity);
            // The core is a child, so the bomb's own scale already applies to it.
            float size = _coreBaseScale * Mathf.Lerp(CoreScaleLow, CoreScaleHigh, wave);
            _coreTransform.localScale = new Vector3(size, size, 1f);
            _core.color = new Color(_coreColor.r, _coreColor.g, _coreColor.b, Mathf.Lerp(CoreAlphaLow, 1f, wave));
        }

        private void Disarm()
        {
            if (!_isArmed)
            {
                return;
            }

            _isArmed = false;
            EventBus.Publish(new BombDisarmed(SpawnId));
        }

        private void StopFuse()
        {
            if (_fuse != null)
            {
                _fuse.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
