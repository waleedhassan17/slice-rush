using UnityEngine;

namespace SliceRush.UI
{
    /// <summary>
    /// Spots a tap with three fingers at once, which toggles the debug overlay. Pure: the caller reports each touch going
    /// down, moving and coming up, with the time. A tap is exactly three fingers down within a short gather time, none
    /// of them moving far, and all of them up again quickly. A fourth finger, a long hold or a swipe is not a tap.
    /// </summary>
    public sealed class ThreeFingerTapDetector
    {
        private const int Fingers = 3;

        private readonly float _gatherSeconds;
        private readonly float _tapSeconds;
        private readonly float _maxMoveSquared;

        private readonly int[] _ids = new int[Fingers];
        private readonly Vector2[] _starts = new Vector2[Fingers];
        private int _tracked;
        private int _down;
        private int _upCount;
        private double _firstDownTime;
        private bool _failed;

        /// <summary>Creates a detector.</summary>
        /// <param name="gatherSeconds">The most time between the first finger going down and the third.</param>
        /// <param name="tapSeconds">The most time from the first finger going down to the last coming up.</param>
        /// <param name="maxMovePixels">The furthest a finger may travel and still be a tap.</param>
        public ThreeFingerTapDetector(float gatherSeconds = 0.25f, float tapSeconds = 0.35f, float maxMovePixels = 40f)
        {
            _gatherSeconds = gatherSeconds;
            _tapSeconds = tapSeconds;
            _maxMoveSquared = maxMovePixels * maxMovePixels;
        }

        /// <summary>A finger went down.</summary>
        public void TouchDown(int id, Vector2 position, double time)
        {
            if (_down == 0 && _upCount == 0)
            {
                _tracked = 0;
                _failed = false;
                _firstDownTime = time;
            }

            _down++;
            if (_tracked >= Fingers || time - _firstDownTime > _gatherSeconds || _upCount > 0)
            {
                // A fourth finger, a finger that came too late, or one that landed after another had lifted.
                _failed = true;
                return;
            }

            _ids[_tracked] = id;
            _starts[_tracked] = position;
            _tracked++;
        }

        /// <summary>A finger moved.</summary>
        public void TouchMove(int id, Vector2 position)
        {
            for (int i = 0; i < _tracked; i++)
            {
                if (_ids[i] == id && (position - _starts[i]).sqrMagnitude > _maxMoveSquared)
                {
                    _failed = true;
                }
            }
        }

        /// <summary>A finger came up.</summary>
        /// <returns>True if that finger finished a three-finger tap.</returns>
        public bool TouchUp(int id, double time)
        {
            if (_down == 0)
            {
                return false;
            }

            _down--;
            _upCount++;
            if (_down > 0)
            {
                return false;
            }

            bool tapped = !_failed && _tracked == Fingers && _upCount == Fingers && time - _firstDownTime <= _tapSeconds;
            _upCount = 0;
            _tracked = 0;
            _failed = false;
            return tapped;
        }

        /// <summary>Forgets everything, for when touch input is lost.</summary>
        public void Reset()
        {
            _down = 0;
            _upCount = 0;
            _tracked = 0;
            _failed = false;
        }
    }
}
