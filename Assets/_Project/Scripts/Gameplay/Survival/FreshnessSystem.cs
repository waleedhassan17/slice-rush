using System;

namespace SliceRush.Gameplay
{
    /// <summary>Why Freshness changed.</summary>
    public enum FreshnessReason
    {
        /// <summary>The run began, or was reset.</summary>
        Reset = 0,

        /// <summary>A fruit fell off the screen uncut.</summary>
        Miss = 1,

        /// <summary>A chain of cuts gave some back.</summary>
        Chain = 2,

        /// <summary>A bomb blast.</summary>
        Bomb = 3
    }

    /// <summary>
    /// Survival's one resource, from <see cref="FreshnessConfig.Max"/> down to 0. Missed fruit drain it by size, a
    /// swipe that cuts a chain of fruit refills it, and a bomb takes a big piece. The run is over when it reaches 0.
    /// Plain C# with no Unity types, so every rule is tested without a scene.
    /// <para>
    /// Rules: the value never leaves 0 to Max. <see cref="Emptied"/> fires exactly once. After that the system
    /// ignores everything and fires nothing until <see cref="Reset"/>. A change that changes nothing, such as a refill at
    /// full, fires nothing. Cut halves are not fruit and never reach this class.
    /// </para>
    /// </summary>
    public sealed class FreshnessSystem
    {
        private readonly FreshnessConfig _config;
        private int _chainSwipe = -1;
        private int _chainCount;
        private double _chainLastTime;

        /// <summary>Creates a system at full Freshness.</summary>
        public FreshnessSystem(FreshnessConfig config)
        {
            _config = config;
            Value = config.Max;
        }

        /// <summary>Raised after every change with the old value, the new value and why.</summary>
        public event Action<float, float, FreshnessReason> Changed;

        /// <summary>Raised once, when Freshness reaches 0. It comes after the <see cref="Changed"/> that took it there.</summary>
        public event Action Emptied;

        /// <summary>The numbers this system plays by.</summary>
        public FreshnessConfig Config => _config;

        /// <summary>Freshness now, from 0 to Max.</summary>
        public float Value { get; private set; }

        /// <summary>The most it can be.</summary>
        public float Max => _config.Max;

        /// <summary>Freshness as a fraction, 0 to 1.</summary>
        public float Fraction => _config.Max > 0f ? Value / _config.Max : 0f;

        /// <summary>True once it reached 0, until <see cref="Reset"/>.</summary>
        public bool IsEmpty { get; private set; }

        /// <summary>True while it is below the low threshold and not yet empty.</summary>
        public bool IsLow => !IsEmpty && Value < _config.LowThreshold;

        /// <summary>How many fruit the current chain has cut so far. 0 when no chain has started.</summary>
        public int ChainLength => _chainCount;

        /// <summary>A fruit of this size fell off the screen. Drains by the size's cost.</summary>
        /// <returns>True if Freshness changed.</returns>
        public bool DrainMiss(FruitSize size)
        {
            return Apply(-_config.DrainFor(size), FreshnessReason.Miss);
        }

        /// <summary>
        /// A fruit was cut. Cuts count towards a chain when they are of the same swipe and each within the chain
        /// window of the one before. Starting with the fruit that makes the chain long enough, every fruit in it gives
        /// back the refill, the ones before it too: a chain of 3 gives 3 times the refill at once, and each fruit
        /// after that gives one more.
        /// </summary>
        /// <param name="swipeId">The swipe that made the cut.</param>
        /// <param name="time">When, in seconds. Only the gaps matter.</param>
        /// <returns>True if Freshness changed.</returns>
        public bool RegisterSlice(int swipeId, double time)
        {
            if (IsEmpty)
            {
                return false;
            }

            if (_chainCount > 0 && swipeId == _chainSwipe && time - _chainLastTime <= _config.ChainWindow)
            {
                _chainCount++;
            }
            else
            {
                _chainSwipe = swipeId;
                _chainCount = 1;
            }

            _chainLastTime = time;

            if (_chainCount == _config.ChainMinimum)
            {
                return Apply(_config.ChainRefill * _chainCount, FreshnessReason.Chain);
            }

            if (_chainCount > _config.ChainMinimum)
            {
                return Apply(_config.ChainRefill, FreshnessReason.Chain);
            }

            return false;
        }

        /// <summary>A bomb blast. Takes the config's bomb damage. A bomb is never part of a chain and breaks the one running.</summary>
        /// <returns>True if Freshness changed.</returns>
        public bool ApplyBomb()
        {
            _chainCount = 0;
            return Apply(-_config.BombDamage, FreshnessReason.Bomb);
        }

        /// <summary>Back to full and ready for a new run. Fires <see cref="Changed"/> if the value was not full.</summary>
        public void Reset()
        {
            float old = Value;
            Value = _config.Max;
            IsEmpty = false;
            _chainSwipe = -1;
            _chainCount = 0;
            _chainLastTime = 0d;
            if (old != Value)
            {
                Changed?.Invoke(old, Value, FreshnessReason.Reset);
            }
        }

        private bool Apply(float delta, FreshnessReason reason)
        {
            if (IsEmpty || delta == 0f || float.IsNaN(delta))
            {
                return false;
            }

            float old = Value;
            float next = Math.Min(_config.Max, Math.Max(0f, old + delta));
            if (next == old)
            {
                return false;
            }

            Value = next;
            bool becameEmpty = next <= 0f;
            if (becameEmpty)
            {
                IsEmpty = true;
            }

            Changed?.Invoke(old, next, reason);
            if (becameEmpty)
            {
                Emptied?.Invoke();
            }

            return true;
        }
    }
}
