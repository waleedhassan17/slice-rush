using System.Collections.Generic;
using SliceRush.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Follows one finger and turns everything it did since the last frame into world positions.
    /// Other fingers are ignored until it lifts, and so are touches that start on UI.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    public sealed class BladeInput : MonoBehaviour
    {
        // Before Blade, so a touch reaches the screen in the same frame it was read.
        private const int ExecutionOrder = -60;

        // Enough for a long hitch on a 240 Hz touchscreen. The lists grow if they ever need to.
        private const int SampleCapacity = 128;

        private readonly List<PointerSample> _pointerSamples = new List<PointerSample>(SampleCapacity);
        private readonly List<BladeSample> _samples = new List<BladeSample>(SampleCapacity);
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        private IPointerSource _source;
        private Camera _camera;
        private EventSystem _eventSystem;
        private PointerEventData _uiPointer;
        private int _pointerId;
        private bool _isListening;

        /// <summary>What the finger did since the last frame, oldest first.</summary>
        public IReadOnlyList<BladeSample> Samples => _samples;

        /// <summary>Whether a finger is controlling the blade.</summary>
        public bool IsTracking { get; private set; }

        /// <summary>The time of this frame, on the same clock as the samples.</summary>
        public double Now { get; private set; }

        /// <summary>Replaces where the input comes from. A swipe in progress ends.</summary>
        public void UseSource(IPointerSource source)
        {
            bool wasListening = _isListening;
            StopListening();
            _source = source;
            if (wasListening)
            {
                StartListening();
            }
        }

        private void Awake()
        {
            // The Device version also answers for the phone shown in the Editor's Device Simulator.
            _source ??= UnityEngine.Device.Application.isMobilePlatform
                ? new TouchPointerSource()
                : new MousePointerSource();
        }

        private void OnEnable()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                GameLog.Error(LogCategory.Gameplay, "BladeInput needs a camera tagged MainCamera.", this);
                enabled = false;
                return;
            }

            StartListening();
        }

        private void OnDisable()
        {
            StopListening();
        }

        private void Update()
        {
            Now = _source.Now;
            _samples.Clear();
            _pointerSamples.Clear();
            _source.ReadSamples(_pointerSamples);
            for (int i = 0; i < _pointerSamples.Count; i++)
            {
                Process(_pointerSamples[i]);
            }

            // Covers a lift that never arrived, for example after the app lost focus.
            if (IsTracking && !_source.IsDown(_pointerId))
            {
                IsTracking = false;
            }
        }

        private void Process(PointerSample sample)
        {
            if (sample.Phase == PointerPhase.Down)
            {
                if (IsTracking || IsOverUi(sample.ScreenPosition))
                {
                    return;
                }

                IsTracking = true;
                _pointerId = sample.PointerId;
            }
            else if (!IsTracking || sample.PointerId != _pointerId)
            {
                return;
            }

            _samples.Add(new BladeSample(sample.Phase, ToWorld(sample.ScreenPosition), sample.Time));
            if (sample.Phase == PointerPhase.Up)
            {
                IsTracking = false;
            }
        }

        // Where the line from the camera through this pixel meets the Z = 0 plane.
        private Vector2 ToWorld(Vector2 screenPosition)
        {
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            return ray.GetPoint(-ray.origin.z / ray.direction.z);
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem current = EventSystem.current;
            if (current == null)
            {
                return false;
            }

            if (_eventSystem != current)
            {
                _eventSystem = current;
                _uiPointer = new PointerEventData(current);
            }

            _uiPointer.position = screenPosition;
            current.RaycastAll(_uiPointer, _uiHits);
            return _uiHits.Count > 0;
        }

        private void StartListening()
        {
            _isListening = true;
            _source.Enable();
            Now = _source.Now;
        }

        private void StopListening()
        {
            IsTracking = false;
            _samples.Clear();
            if (_isListening)
            {
                _isListening = false;
                _source.Disable();
            }
        }
    }
}
