using System;
using System.Collections.Generic;

namespace SliceRush.Gameplay
{
    /// <summary>Why the No-Drop Streak changed.</summary>
    public enum StreakChangeReason
    {
        /// <summary>A new run began.</summary>
        Reset = 0,

        /// <summary>A whole stretch of play went by with no miss and no bomb.</summary>
        TimeUp = 1,

        /// <summary>A fruit was missed.</summary>
        Miss = 2,

        /// <summary>A bomb was cut.</summary>
        Bomb = 3
    }

    /// <summary>
    /// The No-Drop Streak: a score multiplier that climbs one step every so many seconds without a missed fruit or a cut
    /// bomb, and drops one step (never straight to the bottom) when either happens, restarting the count. The steps
    /// are a list of multipliers, for example 1, 1.5, 2, 2.5, and the top one is the cap. A streak that is switched off,
    /// as it can be per mode, stays at the first step and never moves. Pure C#: the caller says how much time passed.
    /// </summary>
    public sealed class StreakMultiplier
    {
        private float[] _steps;
        private float _stepSeconds;
        private float _timer;

        /// <summary>Creates a streak at its first step.</summary>
        /// <param name="stepSeconds">Seconds without a miss or a bomb that raise the multiplier one step.</param>
        /// <param name="steps">The multiplier at each step, lowest first. At least one.</param>
        /// <param name="enabled">False for a mode that has no streak.</param>
        public StreakMultiplier(float stepSeconds, IReadOnlyList<float> steps, bool enabled)
        {
            Configure(stepSeconds, steps, enabled);
        }

        /// <summary>Raised after the step changes, with the old step, the new one and why.</summary>
        public event Action<int, int, StreakChangeReason> Changed;

        /// <summary>The step it is on, from 0.</summary>
        public int Step { get; private set; }

        /// <summary>The top step.</summary>
        public int MaxStep => _steps.Length - 1;

        /// <summary>Whether the streak is on. Off, it is always the first step and never moves.</summary>
        public bool Enabled { get; private set; }

        /// <summary>The multiplier now. 1 when the streak is off.</summary>
        public float Value => Enabled ? _steps[Step] : 1f;

        /// <summary>The multiplier of the next step up. The same as <see cref="Value"/> at the top.</summary>
        public float NextValue => Enabled ? _steps[Step < MaxStep ? Step + 1 : Step] : 1f;

        /// <summary>True on the top step.</summary>
        public bool IsMaxed => Step >= MaxStep;

        /// <summary>How far it is to the next step, from 0 to 1. 1 at the top, 0 when the streak is off.</summary>
        public float Progress
        {
            get
            {
                if (!Enabled)
                {
                    return 0f;
                }

                return IsMaxed || _stepSeconds <= 0f ? 1f : Math.Min(1f, _timer / _stepSeconds);
            }
        }

        /// <summary>Changes the numbers and puts the streak back to its first step.</summary>
        public void Configure(float stepSeconds, IReadOnlyList<float> steps, bool enabled)
        {
            _stepSeconds = stepSeconds;
            if (steps == null || steps.Count == 0)
            {
                _steps = new[] { 1f };
            }
            else
            {
                _steps = new float[steps.Count];
                for (int i = 0; i < _steps.Length; i++)
                {
                    _steps[i] = steps[i];
                }
            }

            Enabled = enabled;
            Step = 0;
            _timer = 0f;
        }

        /// <summary>Switches the streak on or off for a mode, and puts it back to its first step without raising events.</summary>
        public void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            Step = 0;
            _timer = 0f;
        }

        /// <summary>Time passed with no miss and no bomb. Raises the multiplier a step for each full stretch.</summary>
        /// <param name="seconds">Seconds of gameplay time.</param>
        public void Advance(float seconds)
        {
            if (!Enabled || seconds <= 0f || float.IsNaN(seconds))
            {
                return;
            }

            if (IsMaxed)
            {
                _timer = 0f;
                return;
            }

            _timer += seconds;
            while (_timer >= _stepSeconds && Step < MaxStep)
            {
                _timer -= _stepSeconds;
                int old = Step;
                Step++;
                Changed?.Invoke(old, Step, StreakChangeReason.TimeUp);
            }

            if (IsMaxed)
            {
                _timer = 0f;
            }
        }

        /// <summary>A fruit was missed or a bomb was cut: drops one step, never below the first, and starts the count again.</summary>
        /// <param name="reason">Miss or Bomb.</param>
        public void Penalise(StreakChangeReason reason)
        {
            if (!Enabled)
            {
                return;
            }

            int old = Step;
            Step = Math.Max(0, Step - 1);
            _timer = 0f;
            if (old != Step)
            {
                Changed?.Invoke(old, Step, reason);
            }
        }

        /// <summary>Back to the first step for a new run. Raises <see cref="Changed"/> if the step was not the first.</summary>
        public void Reset()
        {
            int old = Step;
            Step = 0;
            _timer = 0f;
            if (old != 0)
            {
                Changed?.Invoke(old, 0, StreakChangeReason.Reset);
            }
        }
    }
}
