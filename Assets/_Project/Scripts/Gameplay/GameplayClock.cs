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

        /// <summary>Gameplay speed relative to normal. Limited to 0 up to <see cref="MaxScale"/>.</summary>
        public float Scale
        {
            get => _scale;
            set => _scale = Mathf.Clamp(value, 0f, MaxScale);
        }

        /// <summary>Seconds of gameplay time that passed this frame.</summary>
        public float DeltaTime => Time.deltaTime * _scale;
    }
}
