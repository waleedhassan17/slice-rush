using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// A fruit. Flies, and goes back to its pool if it falls off the bottom of the screen after
    /// rising, publishing <see cref="FruitMissed"/>. Whoever cuts it calls <see cref="MarkSliced"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Fruit : Launchable
    {
        // What a cut leaves behind. Day 5 replaces all of this with a FruitData asset per kind of fruit.
        [Header("Temporary until the fruit data arrives")]
        [SerializeField] private string _fruitId = "placeholder";
        [SerializeField] private Mesh _leftHalfMesh;
        [SerializeField] private Mesh _rightHalfMesh;
        [SerializeField] private Material _skinMaterial;
        [SerializeField] private Material _fleshMaterial;
        [SerializeField] private Color _juiceColor = new Color(1f, 0.55f, 0.1f);
        [SerializeField, Min(0f)] private float _juiceAmount = 1f;

        private CameraBounds _bounds;
        private ObjectPool<Fruit> _pool;

        /// <summary>What it is doing. A fruit that is back in the pool keeps the state it ended in until it is taken out again.</summary>
        public FruitState State { get; private set; }

        /// <summary>Which kind of fruit it is.</summary>
        public string FruitId => _fruitId;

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
        /// returns false if the fruit can't be cut, which includes one that was cut already.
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

            if (!MarkSliced())
            {
                return false;
            }

            var settings = kit.Settings;
            float scale = Radius / BaseRadius;
            float spin = Mathf.Lerp(settings.MinHalfSpin, settings.MaxHalfSpin, (float)kit.Random.NextDouble());
            LaunchHalf(kit, true, _leftHalfMesh, result.Normal, result.AngleDegrees, spin, scale);
            LaunchHalf(kit, false, _rightHalfMesh, -result.Normal, result.AngleDegrees, -spin, scale);

            EventBus.Publish(new FruitSliced(
                _fruitId, SpawnId, Position, result.Direction, result.SwipeId, result.Time, _juiceColor, _juiceAmount, Radius));

            if (settings.HitStopEnabled)
            {
                kit.Clock.RequestHitStop(settings.HitStopSeconds);
            }

            ReturnToPool();
            return true;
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
            half.Configure(mesh, _skinMaterial, _fleshMaterial, isLeft, BaseRadius);

            // Opposite turns about the swipe line, so both cut faces swing toward the camera.
            float side = isLeft ? 1f : -1f;
            half.SetTumble(side * settings.HalfTilt, side * settings.HalfTumbleSpeed);
            half.Launch(Position, Velocity + (away * settings.HalfSeparationSpeed), Gravity, spin, scale, SpawnId, swipeAngle);
        }

        private void Miss()
        {
            State = FruitState.Missed;
            Halt();
            EventBus.Publish(new FruitMissed(SpawnId, Position));
            ReturnToPool();
        }
    }
}
