using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// How a popup moves with age. Pure functions of time, so a popup looks the same at any frame rate and the look is
    /// tested without a scene: it pops in (small, past full size, back to full), rises with a slowing speed, and shrinks
    /// away at the end of its life.
    /// </summary>
    public static class PopupMotion
    {
        // A popup starts at this fraction of its size, and reaches its biggest this far through the pop-in.
        private const float StartScale = 0.4f;
        private const float PeakAt = 0.55f;

        /// <summary>The popup's size at an age: 1 is its natural size.</summary>
        /// <param name="age">Seconds since it appeared.</param>
        /// <param name="lifetime">How long it lasts.</param>
        /// <param name="punchScale">How far past full size it swells, as a fraction.</param>
        /// <param name="punchSeconds">How long the pop-in takes.</param>
        /// <param name="exitFraction">The last fraction of its life, when it shrinks away.</param>
        public static float Scale(float age, float lifetime, float punchScale, float punchSeconds, float exitFraction)
        {
            if (age <= 0f)
            {
                return StartScale;
            }

            if (age >= lifetime)
            {
                return 0f;
            }

            float scale = 1f;
            if (age < punchSeconds && punchSeconds > 0f)
            {
                float u = age / punchSeconds;
                float peak = 1f + punchScale;
                scale = u < PeakAt
                    ? Mathf.Lerp(StartScale, peak, EaseOut(u / PeakAt))
                    : Mathf.Lerp(peak, 1f, Smooth((u - PeakAt) / (1f - PeakAt)));
            }

            float exitStart = lifetime * (1f - exitFraction);
            if (exitFraction > 0f && age > exitStart)
            {
                float v = (age - exitStart) / (lifetime - exitStart);
                scale *= 1f - (v * v);
            }

            return scale;
        }

        /// <summary>How far above where it appeared the popup is at an age. Quick at first, then slowing to a stop.</summary>
        public static float Rise(float age, float lifetime, float distance)
        {
            if (lifetime <= 0f)
            {
                return distance;
            }

            return distance * EaseOut(Mathf.Clamp01(age / lifetime));
        }

        private static float EaseOut(float t)
        {
            float inverse = 1f - Mathf.Clamp01(t);
            return 1f - (inverse * inverse);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - (2f * t));
        }
    }
}
