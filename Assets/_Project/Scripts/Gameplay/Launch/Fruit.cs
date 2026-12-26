using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// A fruit. There is one Fruit prefab for every kind: <see cref="Configure"/> gives it the look, size and juice of
    /// a <see cref="FruitData"/> when it is launched. It flies, and goes back to its pool if it falls off the bottom
    /// of the screen after rising, publishing <see cref="FruitMissed"/>. When the blade cuts it, it turns into two halves.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Fruit : Launchable
    {
        /// <summary>The id a fruit has until it is given a <see cref="FruitData"/>.</summary>
        public const string UnconfiguredId = "unconfigured";

        [Tooltip("The mesh that shows the whole fruit.")]
        [SerializeField] private MeshFilter _filter;

        [SerializeField] private MeshRenderer _renderer;

        private FruitData _data;
        private CameraBounds _bounds;
        private ObjectPool<Fruit> _pool;

        /// <summary>What it is doing. A fruit that is back in the pool keeps the state it ended in until it is taken out again.</summary>
        public FruitState State { get; private set; }

        /// <summary>The kind of fruit it was last set up as. Null before <see cref="Configure"/>.</summary>
        public FruitData Data => _data;

        /// <summary>Which kind of fruit it is, as in <see cref="FruitData.Id"/>.</summary>
        public string FruitId => _data != null ? _data.Id : UnconfiguredId;

        /// <summary>A fruit can be cut while it is flying, and only once.</summary>
        public override bool CanBeSliced => State == FruitState.Flying;

        /// <summary>Sets what the fruit needs from the scene. Call after taking it from the pool and before launching it.</summary>
        /// <param name="clock">The source of its time step.</param>
        /// <param name="bounds">Tells it where the bottom of the screen is.</param>
        /// <param name="pool">The pool it returns to when it is missed or when <see cref="ReturnToPool"/> is called.</param>
        public void Bind(GameplayClock clock, CameraBounds bounds, ObjectPool<Fruit> pool)
        {
            Bind(clock);
            _bounds = bounds;
            _pool = pool;
        }

        /// <summary>
        /// Makes this fruit one kind of fruit: its mesh, its skin and its size. Call after taking it from the pool and
        /// before launching it, because the size is read when it launches. Allocates nothing.
        /// </summary>
        /// <param name="data">The kind of fruit.</param>
        public void Configure(FruitData data)
        {
            if (data == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A fruit can't be set up from no fruit data.", this);
                return;
            }

            if (data.Behaviour == FruitBehaviour.Bomb)
            {
                GameLog.Error(LogCategory.Gameplay, $"'{data.name}' is a bomb. A bomb is launched as a Bomb, not as a Fruit.", this);
                return;
            }

            _data = data;
            _filter.sharedMesh = data.WholeMesh;
            _renderer.sharedMaterial = data.SkinMaterial;
            SetBaseRadius(data.Radius);
        }

        /// <summary>
        /// Marks a flying fruit as cut and stops it. The caller then does what a cut fruit needs and returns
        /// it with <see cref="ReturnToPool"/>. Returns false, changing nothing, if it isn't flying.
        /// </summary>
        public bool MarkSliced()
        {
            if (State != FruitState.Flying)
            {
                return false;
            }

            State = FruitState.Sliced;
            Halt();
            return true;
        }

        /// <summary>
        /// Cuts the fruit. The whole fruit goes back to its pool and two halves take its place, from where the blade
        /// went through: they keep its speed, are pushed apart sideways to the swipe, and spin. Does nothing and
        /// returns false if the fruit can't be cut, which includes one that was cut already and one that was never
        /// given a <see cref="FruitData"/>.
        /// </summary>
        /// <param name="result">Where and which way the blade went.</param>
        /// <param name="kit">The halves' pool and settings.</param>
        public bool Slice(in SliceResult result, SliceKit kit)
        {
            if (kit == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A fruit can't be cut without a slice kit.", this);
                return false;
            }

            if (_data == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A fruit that was never set up with fruit data can't be cut. Call Configure first.", this);
                return false;
            }

            if (!MarkSliced())
            {
                return false;
            }

            var settings = kit.Settings;
            float scale = Radius / BaseRadius;
            float spin = Mathf.Lerp(settings.MinHalfSpin, settings.MaxHalfSpin, (float)kit.Random.NextDouble());
            LaunchHalf(kit, true, _data.LeftHalfMesh, result.Normal, result.AngleDegrees, spin, scale);
            LaunchHalf(kit, false, _data.RightHalfMesh, -result.Normal, result.AngleDegrees, -spin, scale);

            EventBus.Publish(new FruitSliced(
                _data.Id, SpawnId, Position, result.Direction, result.SwipeId, result.Time,
                _data.JuiceColor, _data.JuiceAmount, Radius, _data.SplatterSprite, _data.BasePoints,
                result.CenterOffset, Velocity, Gravity));

            if (settings.HitStopEnabled)
            {
                kit.Clock.RequestHitStop(settings.HitStopSeconds);
            }

            ReturnToPool();
            return true;
        }

        /// <inheritdoc />
        public override bool TryCut(in SliceResult result, SliceKit kit)
        {
            return Slice(result, kit);
        }

        /// <summary>Gives the fruit back to the pool it came from.</summary>
        public void ReturnToPool()
        {
            if (_pool == null)
            {
                GameLog.Error(LogCategory.Gameplay, "A fruit that was never bound to a pool can't return to one.", this);
                return;
            }

            _pool.Release(this);
        }

        /// <inheritdoc />
        public override void OnGet()
        {
            base.OnGet();
            State = FruitState.Waiting;
        }

        /// <inheritdoc />
        protected override void OnLaunched()
        {
            State = FruitState.Flying;
        }

        /// <inheritdoc />
        protected override void OnStepped()
        {
            if (State != FruitState.Flying || _bounds == null)
            {
                return;
            }

            // Falling and completely below the screen. A fruit that has just been launched is below the
            // screen too, but it is rising, so only one that has been up and come back down is missed.
            if (Velocity.y < 0f && Position.y + Radius < _bounds.Visible.yMin)
            {
                Miss();
            }
        }

        private void LaunchHalf(SliceKit kit, bool isLeft, Mesh mesh, Vector2 away, float swipeAngle, float spin, float scale)
        {
            FruitHalf half = kit.Halves.Get();
            if (half == null)
            {
                return;
            }

            var settings = kit.Settings;
            half.Bind(kit.Clock, kit.Bounds, kit.Halves);
            half.Configure(mesh, _data.SkinMaterial, _data.FleshMaterial, isLeft, BaseRadius);

            // Opposite turns about the swipe line, so both cut faces swing toward the camera.
            float side = isLeft ? 1f : -1f;
            half.SetTumble(side * settings.HalfTilt, side * settings.HalfTumbleSpeed);
            half.Launch(Position, Velocity + (away * settings.HalfSeparationSpeed), Gravity, spin, scale, SpawnId, swipeAngle);
        }

        private void Miss()
        {
            State = FruitState.Missed;
            Halt();
            EventBus.Publish(new FruitMissed(SpawnId, Position, FruitId, _data != null ? _data.Radius : 0f));
            ReturnToPool();
        }
    }
}
