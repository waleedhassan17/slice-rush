using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Shakes the camera it is on. It moves the camera a little off its resting place and settles back, on real time
    /// so a freeze doesn't stop it. The resting place is remembered when the scene loads, so the camera always ends
    /// where it began. The play area's bounds are worked out when the screen changes, not by the shake.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraShake : MonoBehaviour
    {
        // How quickly the shake wobbles, in noise steps a second.
        private const float Speed = 55f;

        private Transform _transform;
        private Vector3 _restingPosition;
        private float _amplitude;
        private float _duration;
        private float _age;
        private float _seedX;
        private float _seedY;

        /// <summary>True while the camera is being shaken.</summary>
        public bool IsShaking { get; private set; }

        /// <summary>How far the camera is from its resting place now.</summary>
        public Vector3 Offset => _transform != null ? _transform.localPosition - _restingPosition : Vector3.zero;

        /// <summary>Starts a shake. A new shake while one is running replaces it only if it is stronger.</summary>
        /// <param name="amplitude">How far it moves at first, in world units.</param>
        /// <param name="seconds">How long it takes to die away, in real seconds.</param>
        public void Shake(float amplitude, float seconds)
        {
            if (!(amplitude > 0f) || !(seconds > 0f))
            {
                return;
            }

            if (IsShaking && amplitude * (1f - (_age / _duration)) < CurrentStrength())
            {
                return;
            }

            _amplitude = amplitude;
            _duration = seconds;
            _age = 0f;
            _seedX = Random.value * 100f;
            _seedY = Random.value * 100f;
            IsShaking = true;
        }

        /// <summary>Stops the shake and puts the camera back at once.</summary>
        public void Clear()
        {
            IsShaking = false;
            _age = 0f;
            if (_transform != null)
            {
                _transform.localPosition = _restingPosition;
            }
        }

        private void Awake()
        {
            _transform = transform;
            _restingPosition = _transform.localPosition;
        }

        private void OnDisable()
        {
            Clear();
        }

        private void LateUpdate()
        {
            if (!IsShaking)
            {
                return;
            }

            _age += FrameTime.UnscaledDelta;
            if (_age >= _duration)
            {
                Clear();
                return;
            }

            float strength = CurrentStrength();
            float t = _age * Speed;
            var offset = new Vector3(
                (Mathf.PerlinNoise(_seedX + t, 0.5f) - 0.5f) * 2f * strength,
                (Mathf.PerlinNoise(0.5f, _seedY + t) - 0.5f) * 2f * strength,
                0f);
            _transform.localPosition = _restingPosition + offset;
        }

        // Dies away fast at first and gently at the end.
        private float CurrentStrength()
        {
            float remaining = 1f - Mathf.Clamp01(_age / _duration);
            return _amplitude * remaining * remaining;
        }
    }
}
