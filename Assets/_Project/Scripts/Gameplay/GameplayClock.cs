using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The speed of gameplay time. Things that move or count down in the game read their time step from
    /// here instead of from <see cref="Time.deltaTime"/>, so Charms and slow motion can change gameplay
    /// speed while the UI, which keeps using Unity's time, carries on normally. It sits on top of
    /// <see cref="Time.timeScale"/>: pausing the whole game with that still stops gameplay too.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]
    public sealed class GameplayClock : MonoBehaviour
    {
        /// <summary>The highest scale. Above this a frame would move things too far at once.</summary>
        public const float MaxScale = 10f;

        [Tooltip("1 is normal speed, 0.5 is half speed, 0 freezes gameplay. Can be changed while playing.")]
        [SerializeField, Range(0f, MaxScale)] private float _scale = 1f;

        private readonly HitStopBudget _hitStop = new HitStopBudget();
        private readonly SlowMoState _slowMo = new SlowMoState();
        private int _slowMoFrame = -1;
        private int _hitStopFrame = -1;
        private float _frozenThisFrame;

        /// <summary>Gameplay speed relative to normal. Limited to 0 up to <see cref="MaxScale"/>.</summary>
        public float Scale
        {
            get => _scale;
            set => _scale = Mathf.Clamp(value, 0f, MaxScale);
        }

        /// <summary>
        /// Seconds of gameplay time that passed this frame. Zero while a hit-stop freezes the frame, and slowed down
        /// while a <see cref="SlowMo"/> runs.
        /// </summary>
        public float DeltaTime => (Time.deltaTime - FrozenThisFrame()) * _scale * SlowMoMultiplier;

        /// <summary>What gameplay time is multiplied by because of <see cref="SlowMo"/>: 1 when no slow motion runs.</summary>
        public float SlowMoMultiplier
        {
            get
            {
                TickSlowMo();
                return _slowMo.Multiplier;
            }
        }

        /// <summary>Gameplay speed after slow motion: <see cref="Scale"/> times <see cref="SlowMoMultiplier"/>.</summary>
        public float EffectiveScale => _scale * SlowMoMultiplier;

        /// <summary>True while a slow-motion effect is running.</summary>
        public bool IsSlowMoActive
        {
            get
            {
                TickSlowMo();
                return _slowMo.IsActive;
            }
        }

        /// <summary>Seconds of hit-stop still to come.</summary>
        public float HitStopRemaining => _hitStop.Remaining;

        /// <summary>
        /// Freezes gameplay for a very short time, for example when a fruit is cut. Real time, so it is the same
        /// at any gameplay scale. It starts with the next frame. Asking again doesn't add up: the longer one wins.
        /// </summary>
        public void RequestHitStop(float seconds)
        {
            _hitStop.Request(seconds);
        }

        /// <summary>
        /// Slows gameplay for a while, on real time so it is the same at any <see cref="Scale"/>. It eases down to
        /// <paramref name="scale"/> over <paramref name="easeIn"/>, holds, and eases back so that normal speed returns
        /// exactly <paramref name="duration"/> seconds after the call. Requests never add up: the slowest one wins,
        /// a weaker one is ignored, and one at the same speed only extends the time to the longer of the two. See
        /// <see cref="SlowMoState"/>. Pass <see cref="float.PositiveInfinity"/> as the duration to hold until
        /// <see cref="ClearSlowMo"/> or <see cref="ResetEffects"/>.
        /// </summary>
        /// <param name="scale">Speed to slow to: 0 freezes, 0.5 is half speed.</param>
        /// <param name="duration">Total seconds until normal speed is back.</param>
        /// <param name="easeIn">Seconds to ease down to the scale.</param>
        /// <param name="easeOut">Seconds at the end spent easing back.</param>
        /// <returns>True if the request started, replaced or extended the effect.</returns>
        public bool SlowMo(float scale, float duration, float easeIn, float easeOut)
        {
            // Bring the running effect up to date first, so the new one starts from this frame on.
            TickSlowMo();
            return _slowMo.Request(scale, duration, easeIn, easeOut);
        }

        /// <summary>Stops any slow motion at once.</summary>
        public void ClearSlowMo()
        {
            _slowMo.Clear();
        }

        /// <summary>
        /// Puts the clock back to normal: no slow motion, no hit-stop and a <see cref="Scale"/> of 1. Used when a
        /// run is reset, so nothing from the last run leaks into the next.
        /// </summary>
        public void ResetEffects()
        {
            _slowMo.Clear();
            _hitStop.Clear();
            _scale = 1f;
        }

        // Runs early so slow motion is current for everything that reads DeltaTime this frame.
        private void Update()
        {
            TickSlowMo();
        }

        private void OnDisable()
        {
            _hitStop.Clear();
            _slowMo.Clear();
        }

        // Advances slow motion by real time, once per frame however many scripts ask.
        private void TickSlowMo()
        {
            int frame = Time.frameCount;
            if (frame != _slowMoFrame)
            {
                _slowMoFrame = frame;
                _slowMo.Advance(FrameTime.UnscaledDelta);
            }
        }

        // Taken from the budget once per frame, however many scripts ask for DeltaTime in that frame.
        private float FrozenThisFrame()
        {
            int frame = Time.frameCount;
            if (frame != _hitStopFrame)
            {
                _hitStopFrame = frame;
                _frozenThisFrame = _hitStop.Consume(Time.deltaTime);
            }

            return _frozenThisFrame;
        }
    }
}
