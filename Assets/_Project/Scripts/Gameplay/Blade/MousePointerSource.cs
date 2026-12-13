using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Uses the left mouse button as a finger, for the Editor and PC. Gives at most one position
    /// per frame.
    /// </summary>
    public sealed class MousePointerSource : IPointerSource
    {
        private int _pointerId;
        private bool _isDown;
        private Vector2 _position;

        /// <inheritdoc/>
        public double Now => InputState.currentTime;

        /// <inheritdoc/>
        public void Enable()
        {
            _isDown = false;
        }

        /// <inheritdoc/>
        public void Disable()
        {
            _isDown = false;
        }

        /// <inheritdoc/>
        public void ReadSamples(List<PointerSample> samples)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                _isDown = false;
                return;
            }

            Vector2 position = mouse.position.ReadValue();
            if (!_isDown && mouse.leftButton.wasPressedThisFrame)
            {
                _isDown = true;
                _pointerId++;
                Add(samples, PointerPhase.Down, position);
            }
            else if (_isDown && position != _position)
            {
                Add(samples, PointerPhase.Move, position);
            }

            if (_isDown && !mouse.leftButton.isPressed)
            {
                _isDown = false;
                Add(samples, PointerPhase.Up, position);
            }
        }

        /// <inheritdoc/>
        public bool IsDown(int pointerId)
        {
            return _isDown && pointerId == _pointerId;
        }

        private void Add(List<PointerSample> samples, PointerPhase phase, Vector2 position)
        {
            _position = position;
            samples.Add(new PointerSample(_pointerId, phase, position, Now));
        }
    }
}
