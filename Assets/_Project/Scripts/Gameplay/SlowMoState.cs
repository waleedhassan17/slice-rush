using System;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// One slow-motion effect and the rules for stacking them. Plain arithmetic with no Unity types, so every rule
    /// can be tested without frames. <see cref="GameplayClock"/> feeds it real (unscaled) frame time and multiplies
    /// gameplay time by <see cref="Multiplier"/>.
    /// <para>
    /// An effect lasts <c>duration</c> seconds in total: it eases from the current speed to the target scale over
    /// <c>easeIn</c>, holds, and eases back to normal over <c>easeOut</c>, ending exactly at <c>duration</c>.
    /// Stacking never adds durations. A request that is slower than the current speed replaces the effect and eases
    /// from where the speed is now. A request that is not slower is ignored, except one at the same speed, which
    /// only extends the effect to whichever of the two has more time left.
    /// </para>
    /// </summary>
    public sealed class SlowMoState
    {
        /// <summary>Two scales closer than this count as the same strength.</summary>
        public const float Tolerance = 1e-4f;

        private float _from = 1f;
        private float _target = 1f;
        private float _duration;
        private float _easeIn;
        private float _easeOut;
        private float _elapsed;

        /// <summary>True while an effect is running.</summary>
        public bool IsActive { get; private set; }

        /// <summary>What gameplay time is multiplied by right now: 1 when nothing is running.</summary>
        public float Multiplier { get; private set; } = 1f;

        /// <summary>The scale the running effect is heading for, or 1 when nothing is running.</summary>
        public float TargetScale => IsActive ? _target : 1f;

        /// <summary>Seconds the running effect has left, or 0 when nothing is running. Infinity for a hold-forever effect.</summary>
        public float Remaining => IsActive ? Math.Max(0f, _duration - _elapsed) : 0f;

        /// <summary>
        /// Asks for slow motion. See the class summary for the stacking rules.
        /// </summary>
        /// <param name="scale">Speed to slow to: 0 freezes, 0.5 is half speed. At 1 or more there is nothing to do.</param>
        /// <param name="duration">Total seconds from the request until normal speed is back. Use
        /// <see cref="float.PositiveInfinity"/> to hold until <see cref="Clear"/>.</param>
        /// <param name="easeIn">Seconds to ease down to the scale. Zero jumps there at once.</param>
        /// <param name="easeOut">Seconds at the end spent easing back to normal. Zero jumps back at once.</param>
        /// <returns>True if the request started, replaced or extended an effect; false if it was ignored.</returns>
        public bool Request(float scale, float duration, float easeIn, float easeOut)
        {
            if (float.IsNaN(scale) || float.IsNaN(duration) || float.IsNaN(easeIn) || float.IsNaN(easeOut))
            {
                return false;
            }

            scale = Math.Max(0f, scale);
            if (scale >= 1f - Tolerance || duration <= 0f)
            {
                return false;
            }

            easeIn = Math.Max(0f, easeIn);
            easeOut = Math.Max(0f, easeOut);
            float ease = easeIn + easeOut;
            if (ease > duration)
            {
                // The two eases can't be longer than the effect. Shrink them together.
                float shrink = duration / ease;
                easeIn *= shrink;
                easeOut *= shrink;
            }

            if (!IsActive)
            {
                Begin(1f, scale, duration, easeIn, easeOut);
                return true;
            }

            if (scale < Multiplier - Tolerance)
            {
                Begin(Multiplier, scale, duration, easeIn, easeOut);
                return true;
            }

            if (Math.Abs(scale - Multiplier) <= Tolerance && duration > Remaining)
            {
                _duration = _elapsed + duration;
                return true;
            }

            return false;
        }

        /// <summary>Moves the effect on by real time and updates <see cref="Multiplier"/>.</summary>
        /// <param name="seconds">Real seconds since the last call. Zero or less does nothing.</param>
        public void Advance(float seconds)
        {
            if (!IsActive || !(seconds > 0f))
            {
                return;
            }

            _elapsed += seconds;
            Evaluate();
        }

        /// <summary>Stops the effect and returns to normal speed at once.</summary>
        public void Clear()
        {
            IsActive = false;
            Multiplier = 1f;
            _from = 1f;
            _target = 1f;
            _duration = 0f;
            _easeIn = 0f;
            _easeOut = 0f;
            _elapsed = 0f;
        }

        private void Begin(float from, float target, float duration, float easeIn, float easeOut)
        {
            IsActive = true;
            _from = from;
            _target = target;
            _duration = duration;
            _easeIn = easeIn;
            _easeOut = easeOut;
            _elapsed = 0f;
            Multiplier = from;
            Evaluate();
        }

        private void Evaluate()
        {
            if (_elapsed >= _duration)
            {
                Clear();
                return;
            }

            float easeOutStart = _duration - _easeOut;
            if (_easeIn > 0f && _elapsed < _easeIn)
            {
                Multiplier = Lerp(_from, _target, Smooth(_elapsed / _easeIn));
            }
            else if (_easeOut > 0f && _elapsed >= easeOutStart)
            {
                Multiplier = Lerp(_target, 1f, Smooth((_elapsed - easeOutStart) / _easeOut));
            }
            else
            {
                Multiplier = _target;
            }
        }

        private static float Smooth(float t)
        {
            t = Math.Min(1f, Math.Max(0f, t));
            return t * t * (3f - 2f * t);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }
    }
}
