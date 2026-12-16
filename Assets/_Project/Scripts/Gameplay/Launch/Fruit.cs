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
        private CameraBounds _bounds;
        private ObjectPool<Fruit> _pool;

        /// <summary>What it is doing. A fruit that is back in the pool keeps the state it ended in until it is taken out again.</summary>
        public FruitState State { get; private set; }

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

        private void Miss()
        {
            State = FruitState.Missed;
            Halt();
            EventBus.Publish(new FruitMissed(SpawnId, Position));
            ReturnToPool();
        }
    }
}
