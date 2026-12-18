using UnityEngine;

namespace SliceRush.Core
{
    /// <summary>
    /// Real (unscaled) frame time for things that must not slow down with the game: freezes, the stun, the blast
    /// sequence, the pulsing meter. On a device this is just Unity's unscaled clock. Unity's own unscaled clock keeps
    /// running in real time even under <see cref="Time.captureFramerate"/>, which would make every test of a timed
    /// sequence depend on how fast the test machine is, so while a capture frame rate is set this counts whole frames
    /// instead: exactly 1/rate per frame.
    /// </summary>
    public static class FrameTime
    {
        /// <summary>Seconds the last frame took, ignoring every game time scale.</summary>
        public static float UnscaledDelta
        {
            get
            {
                float captured = Time.captureDeltaTime;
                return captured > 0f ? captured : Time.unscaledDeltaTime;
            }
        }

        /// <summary>
        /// Seconds since start, ignoring every game time scale. Only compare values read under the same capture
        /// setting: switching <see cref="Time.captureFramerate"/> on or off moves this clock.
        /// </summary>
        public static float UnscaledNow
        {
            get
            {
                float captured = Time.captureDeltaTime;
                return captured > 0f ? (float)(Time.frameCount * (double)captured) : Time.unscaledTime;
            }
        }
    }
}
