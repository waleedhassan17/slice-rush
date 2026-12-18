using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Something that is thrown into the air and falls back: fruit now, bombs later. It moves by its own
    /// simple physics under gravity, with no Rigidbody, using the time step from a
    /// <see cref="GameplayClock"/>. Positions are on the Z = 0 plane.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    public abstract class Launchable : MonoBehaviour, IPoolable
    {
        // After the Blade (-50), so a frame's cuts are made against where things were at the end of the last one.
        private const int ExecutionOrder = -40;

        [Tooltip("Radius at scale 1, in world units. The blade tests cuts against it.")]
        [SerializeField, Min(0.01f)] private float _baseRadius = 0.5f;

        private Transform _transform;
        private GameplayClock _clock;
        private bool _isLaunched;
        private float _angle;

        /// <summary>Radius at scale 1.</summary>
        public float BaseRadius => _baseRadius;

        /// <summary>The radius now, scale included. Used to decide whether the blade touches it.</summary>
        public float Radius { get; private set; }

        /// <summary>Where it is.</summary>
        public Vector2 Position { get; private set; }

        /// <summary>
        /// Where it was at the start of the latest <see cref="Step"/>, even a step of zero length. The cutting
        /// code interpolates between this and <see cref="Position"/> to know where it was during the frame.
        /// </summary>
        public Vector2 PreviousPosition { get; private set; }

        /// <summary>How fast it is moving, in world units per second.</summary>
        public Vector2 Velocity { get; private set; }

        /// <summary>Downward acceleration it was launched with.</summary>
        public float Gravity { get; private set; }

        /// <summary>Spin in degrees per second. Positive turns anticlockwise.</summary>
        public float AngularVelocity { get; private set; }

        /// <summary>Where it started, for drawing and checking its arc.</summary>
        public Vector2 LaunchPosition { get; private set; }

        /// <summary>How fast it started.</summary>
        public Vector2 LaunchVelocity { get; private set; }

        /// <summary>Seconds of gameplay time since the launch.</summary>
        public float Age { get; private set; }

        /// <summary>The number given at launch.</summary>
        public int SpawnId { get; private set; }

        /// <summary>True from <see cref="Launch"/> until it is halted or released.</summary>
        public bool IsLaunched => _isLaunched;

        /// <summary>Whether the blade may cut it right now. Things that can never be cut, such as halves, say no.</summary>
        public virtual bool CanBeSliced => false;

        /// <summary>
        /// Called by the slice detector when the blade has cut it. A fruit falls into halves, a bomb goes off. The
        /// default does nothing and says no, so things that can't be cut need no code.
        /// </summary>
        /// <param name="result">Where and which way the blade went.</param>
        /// <param name="kit">The halves' pool and settings.</param>
        /// <returns>True if it was cut.</returns>
        public virtual bool TryCut(in SliceResult result, SliceKit kit)
        {
            return false;
        }

        /// <summary>Sets where the time step comes from. Without a clock it only moves when <see cref="Step"/> is called.</summary>
        public void Bind(GameplayClock clock)
        {
            _clock = clock;
        }

        /// <summary>Starts the flight.</summary>
        /// <param name="position">Starting position.</param>
        /// <param name="velocity">Starting velocity in world units per second.</param>
        /// <param name="gravity">Downward acceleration, positive.</param>
        /// <param name="angularVelocity">Spin in degrees per second.</param>
        /// <param name="scale">Size multiplier. Also scales <see cref="Radius"/>.</param>
        /// <param name="spawnId">A number for telling launches apart in events.</param>
        /// <param name="startAngle">Starting turn around the Z axis, in degrees.</param>
        public void Launch(
            Vector2 position, Vector2 velocity, float gravity, float angularVelocity, float scale, int spawnId, float startAngle = 0f)
        {
            Position = position;
            PreviousPosition = position;
            Velocity = velocity;
            LaunchPosition = position;
            LaunchVelocity = velocity;
            Gravity = gravity;
            AngularVelocity = angularVelocity;
            SpawnId = spawnId;
            Radius = _baseRadius * scale;
            Age = 0f;
            _angle = startAngle;
            _isLaunched = true;

            _transform.localScale = new Vector3(scale, scale, scale);
            ApplyTransform();
            OnLaunched();
        }

        /// <summary>
        /// Moves it forward in time. Called every frame with the gameplay clock's time step. Exact for any
        /// step size, so a long step ends where many short ones would.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (!_isLaunched)
            {
                return;
            }

            PreviousPosition = Position;
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector2 velocity = Velocity;
            Position = new Vector2(
                Position.x + Ballistics.Displacement(velocity.x, 0f, deltaTime),
                Position.y + Ballistics.Displacement(velocity.y, -Gravity, deltaTime));
            Velocity = new Vector2(velocity.x, Ballistics.VelocityYAt(velocity.y, Gravity, deltaTime));
            _angle += AngularVelocity * deltaTime;
            Age += deltaTime;

            ApplyTransform();
            OnStepped();
        }

        /// <summary>Where it will be <paramref name="secondsAfterLaunch"/> seconds after the launch, if nothing changes its course.</summary>
        public Vector2 PredictPosition(float secondsAfterLaunch)
        {
            return new Vector2(
                LaunchPosition.x + (LaunchVelocity.x * secondsAfterLaunch),
                Ballistics.HeightAt(LaunchPosition.y, LaunchVelocity.y, Gravity, secondsAfterLaunch));
        }

        /// <summary>Resets it for a new use. Overrides must call the base.</summary>
        public virtual void OnGet()
        {
            _isLaunched = false;
            Position = Vector2.zero;
            PreviousPosition = Vector2.zero;
            Velocity = Vector2.zero;
            LaunchPosition = Vector2.zero;
            LaunchVelocity = Vector2.zero;
            Gravity = 0f;
            AngularVelocity = 0f;
            Radius = _baseRadius;
            SpawnId = 0;
            Age = 0f;
            _angle = 0f;
        }

        /// <summary>Stops it for the time it spends in the pool. Overrides must call the base.</summary>
        public virtual void OnRelease()
        {
            _isLaunched = false;
        }

        /// <summary>Stops all movement. It stays where it is, for example while it is being cut.</summary>
        protected void Halt()
        {
            _isLaunched = false;
        }

        /// <summary>Changes the radius at scale 1. For things whose size depends on what they are, such as each kind of fruit.</summary>
        protected void SetBaseRadius(float baseRadius)
        {
            _baseRadius = Mathf.Max(0.01f, baseRadius);
            Radius = _baseRadius * (_isLaunched ? _transform.localScale.x : 1f);
        }

        /// <summary>
        /// The rotation to show for a given turn around the Z axis. The default is a flat spin. Overrides can
        /// add a turn about another axis, to tumble toward the camera.
        /// </summary>
        /// <param name="zAngle">Degrees turned so far around Z, starting angle included.</param>
        protected virtual Quaternion ComputeRotation(float zAngle)
        {
            return Quaternion.Euler(0f, 0f, zAngle);
        }

        /// <summary>Called at the end of <see cref="Launch"/>.</summary>
        protected virtual void OnLaunched()
        {
        }

        /// <summary>Called at the end of every <see cref="Step"/>, after the new position is set.</summary>
        protected virtual void OnStepped()
        {
        }

        /// <summary>Caches the transform. Overrides must call the base.</summary>
        protected virtual void Awake()
        {
            _transform = transform;
            Radius = _baseRadius;
        }

        private void Update()
        {
            if (_isLaunched && _clock != null)
            {
                Step(_clock.DeltaTime);
            }
        }

        private void ApplyTransform()
        {
            _transform.SetPositionAndRotation(new Vector3(Position.x, Position.y, 0f), ComputeRotation(_angle));
        }
    }
}
