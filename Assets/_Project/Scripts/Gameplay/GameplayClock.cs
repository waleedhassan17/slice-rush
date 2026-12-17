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
    public sealed class GameplayClock : MonoBehaviour
    {
        /// <summary>The highest scale. Above this a frame would move things too far at once.</summary>
        public const float MaxScale = 10f;

        [Tooltip("1 is normal speed, 0.5 is half speed, 0 freezes gameplay. Can be changed while playing.")]
        [SerializeField, Range(0f, MaxScale)] private float _scale = 1f;

        private readonly HitStopBudget _hitStop = new HitStopBudget();
        private int _hitStopFrame = -1;
        private float _frozenThisFrame;

        /// <summary>Gameplay speed relative to normal. Limited to 0 up to <see cref="MaxScale"/>.</summary>
        public float Scale
        {
            get => _scale;
            set => _scale = Mathf.Clamp(value, 0f, MaxScale);
        }

        /// <summary>Seconds of gameplay time that passed this frame. Zero while a hit-stop freezes the frame.</summary>
        public float DeltaTime => (Time.deltaTime - FrozenThisFrame()) * _scale;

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

        private void OnDisable()
        {
            _hitStop.Clear();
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
