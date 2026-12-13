using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Reads every touch sample the device sent, including the ones between two frames.
    /// </summary>
    public sealed class TouchPointerSource : IPointerSource
    {
        // Touchscreens report up to ten fingers. The array grows if a device has more.
        private const int InitialFingerCapacity = 10;

        private FingerCursor[] _cursors = new FingerCursor[InitialFingerCapacity];

        /// <inheritdoc/>
        public double Now => InputState.currentTime;

        /// <inheritdoc/>
        public void Enable()
        {
            EnhancedTouchSupport.Enable();

            // By default Unity merges all moves within a frame into one, which would throw away the
            // samples in between.
            InputSystem.settings.disableRedundantEventsMerging = true;

            ReadOnlyArray<Finger> fingers = Touch.fingers;
            FitCursorsTo(fingers.Count);
            Array.Clear(_cursors, 0, _cursors.Length);
            for (int i = 0; i < fingers.Count; i++)
            {
                _cursors[i].TakeUnread(fingers[i].touchHistory);
            }
        }

        /// <inheritdoc/>
        public void Disable()
        {
            EnhancedTouchSupport.Disable();
        }

        /// <inheritdoc/>
        public void ReadSamples(List<PointerSample> samples)
        {
            int first = samples.Count;
            ReadOnlyArray<Finger> fingers = Touch.fingers;
            FitCursorsTo(fingers.Count);
            for (int i = 0; i < fingers.Count; i++)
            {
                // Finger.touchHistory holds the same records as Touch.history, but reading
                // Touch.history allocates when it is called on an active touch.
                TouchHistory history = fingers[i].touchHistory;
                int unread = _cursors[i].TakeUnread(history);

                // History is newest first.
                for (int j = unread - 1; j >= 0; j--)
                {
                    samples.Add(ToSample(history[j]));
                }
            }

            SortByTime(samples, first);
        }

        /// <inheritdoc/>
        public bool IsDown(int pointerId)
        {
            ReadOnlyArray<Finger> fingers = Touch.fingers;
            for (int i = 0; i < fingers.Count; i++)
            {
                Touch touch = fingers[i].lastTouch;
                if (touch.valid && touch.touchId == pointerId)
                {
                    return touch.isInProgress;
                }
            }

            return false;
        }

        private static PointerSample ToSample(Touch touch)
        {
            return new PointerSample(touch.touchId, ToPointerPhase(touch.phase), touch.screenPosition, touch.time);
        }

        private static PointerPhase ToPointerPhase(TouchPhase phase)
        {
            switch (phase)
            {
                case TouchPhase.Began:
                    return PointerPhase.Down;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    return PointerPhase.Up;
                default:
                    return PointerPhase.Move;
            }
        }

        // Samples arrive finger by finger. Putting them in time order lets a second finger take over in
        // the same frame as the first one lifts. The list is short and almost sorted, so insertion sort
        // is fast, and it keeps the order of samples with equal times.
        private static void SortByTime(List<PointerSample> samples, int first)
        {
            for (int i = first + 1; i < samples.Count; i++)
            {
                PointerSample sample = samples[i];
                int j = i - 1;
                while (j >= first && samples[j].Time > sample.Time)
                {
                    samples[j + 1] = samples[j];
                    j--;
                }

                samples[j + 1] = sample;
            }
        }

        private void FitCursorsTo(int fingerCount)
        {
            if (fingerCount > _cursors.Length)
            {
                Array.Resize(ref _cursors, fingerCount);
            }
        }

        // Remembers how far one finger's history has been read. Two samples can share a timestamp, so
        // the time alone is not enough.
        private struct FingerCursor
        {
            private double _time;
            private int _readAtTime;

            // Returns how many records at the start of the history are new, and marks them as read.
            public int TakeUnread(TouchHistory history)
            {
                int count = history.Count;
                int newer = 0;
                while (newer < count && history[newer].time > _time)
                {
                    newer++;
                }

                int atTime = 0;
                while (newer + atTime < count && history[newer + atTime].time == _time)
                {
                    atTime++;
                }

                int unread = newer + Math.Max(0, atTime - _readAtTime);
                if (newer == 0)
                {
                    _readAtTime = Math.Max(_readAtTime, atTime);
                    return unread;
                }

                _time = history[0].time;
                _readAtTime = 1;
                while (_readAtTime < newer && history[_readAtTime].time == _time)
                {
                    _readAtTime++;
                }

                return unread;
            }
        }
    }
}
