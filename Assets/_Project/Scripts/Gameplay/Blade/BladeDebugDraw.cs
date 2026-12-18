using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Shows what the blade is doing: sample points and cut segments as Gizmos, and a counter of
    /// samples per frame on the screen. The debug flag is this component's checkbox. While it is off,
    /// nothing here runs.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Blade), typeof(BladeInput))]
    public sealed class BladeDebugDraw : MonoBehaviour
    {
        private const int SegmentCapacity = 256;

        // Segments last one frame, which is too short to see. Both are in seconds.
        private const float SegmentLifetime = 1f;
        private const float PeakWindow = 1f;

        private const float PointRadius = 0.05f;
        private const int LinesOfTextPerScreen = 24;

        private static readonly Color PointColor = new Color(0.2f, 0.9f, 1f);
        private static readonly Color SegmentColor = new Color(1f, 0.25f, 0.2f);

        private readonly BladeSegment[] _segments = new BladeSegment[SegmentCapacity];
        private int _segmentsSeen;
        private Blade _blade;
        private BladeInput _input;
        private GUIStyle _style;
        private int _peakSamples;
        private float _peakTime;

        private void Awake()
        {
            _blade = GetComponent<Blade>();
            _input = GetComponent<BladeInput>();
        }

        private void OnEnable()
        {
            _segmentsSeen = 0;
            EventBus.Subscribe<BladeSegments>(RememberSegments);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BladeSegments>(RememberSegments);
        }

        private void Update()
        {
            int samples = _input.Samples.Count;
            if (samples >= _peakSamples || FrameTime.UnscaledNow - _peakTime > PeakWindow)
            {
                _peakSamples = samples;
                _peakTime = FrameTime.UnscaledNow;
            }
        }

        private void RememberSegments(BladeSegments segments)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                _segments[_segmentsSeen++ % SegmentCapacity] = segments[i];
            }
        }

        private void OnDrawGizmos()
        {
            if (!isActiveAndEnabled || _blade == null)
            {
                return;
            }

            Gizmos.color = PointColor;
            for (int i = 0; i < _blade.Points.Count; i++)
            {
                Gizmos.DrawSphere(_blade.Points[i].Position, PointRadius);
            }

            Gizmos.color = SegmentColor;
            for (int i = 0; i < Mathf.Min(_segmentsSeen, SegmentCapacity); i++)
            {
                if (_blade.Now - _segments[i].To.Time < SegmentLifetime)
                {
                    Gizmos.DrawLine(_segments[i].From.Position, _segments[i].To.Position);
                }
            }
        }

        private void OnGUI()
        {
            int lineHeight = Screen.height / LinesOfTextPerScreen;
            _style ??= new GUIStyle(GUI.skin.label);
            _style.fontSize = lineHeight * 2 / 3;

            var area = new Rect(lineHeight, lineHeight, Screen.width, lineHeight * 4f);
            GUI.Label(
                area,
                $"Samples this frame: {_input.Samples.Count} (most in the last second: {_peakSamples})\n"
                + $"Speed: {_blade.Speed:0.0}  Cutting: {(_blade.IsCutting ? "yes" : "no")}  Swipe: {_blade.SwipeId}",
                _style);
        }
    }
}
