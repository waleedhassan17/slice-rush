using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Whether the blade is stunned. A stunned blade can't cut: the slice detector throws away what it does, and the
    /// trail is drawn grey. A bomb stuns the blade for a moment, and the end of a run stuns it for good until the
    /// next run starts. It counts real (unscaled) time, so a freeze or slow motion neither shortens nor lengthens it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BladeStun : MonoBehaviour
    {
        // When the stun is over, on Unity's unscaled clock. Infinity lasts until Clear.
        private float _until;

        /// <summary>True while the blade is stunned.</summary>
        public bool IsStunned => FrameTime.UnscaledNow < _until;

        /// <summary>Seconds of stun left. 0 when not stunned and infinity when it lasts until cleared.</summary>
        public float Remaining => IsStunned ? _until - FrameTime.UnscaledNow : 0f;

        /// <summary>
        /// Stuns the blade. Stuns never add up: the stun lasts until whichever of the old and the new ends later.
        /// </summary>
        /// <param name="seconds">How long, in real seconds. Pass infinity to last until <see cref="Clear"/>.</param>
        public void Stun(float seconds)
        {
            if (float.IsNaN(seconds) || seconds <= 0f)
            {
                return;
            }

            _until = Mathf.Max(_until, FrameTime.UnscaledNow + seconds);
        }

        /// <summary>Ends the stun at once.</summary>
        public void Clear()
        {
            _until = 0f;
        }

        private void OnDisable()
        {
            _until = 0f;
        }
    }
}
