using System;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// The world area the player can see on the Z = 0 plane, for a perspective camera looking
    /// down +Z. The result is cached and recalculated only when the screen changes.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraBounds : MonoBehaviour
    {
        // Runs before other scripts, so they can already read the bounds in their own Awake.
        private const int ExecutionOrder = -100;

        private Camera _camera;
        private int _screenWidth;
        private int _screenHeight;
        private Rect _safeArea;

        /// <summary>Raised after the bounds change, for example when the device rotates.</summary>
        public event Action Changed;

        /// <summary>Everything the camera sees on the Z = 0 plane.</summary>
        public Rect Visible { get; private set; }

        /// <summary>The part of <see cref="Visible"/> inside the device's safe area.</summary>
        public Rect Safe { get; private set; }

        /// <summary>
        /// Recalculates now. Needed only after moving the camera or changing its field of view;
        /// screen changes are picked up automatically.
        /// </summary>
        public void Refresh()
        {
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _safeArea = Screen.safeArea;

            Vector3 position = transform.position;
            Visible = CameraBoundsMath.VisibleRect(_camera.fieldOfView, _camera.aspect, -position.z, position);
            Safe = CameraBoundsMath.SafeRect(Visible, _safeArea, new Vector2(_screenWidth, _screenHeight));
            Changed?.Invoke();
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            Refresh();
        }

        private void Update()
        {
            if (Screen.width != _screenWidth || Screen.height != _screenHeight || Screen.safeArea != _safeArea)
            {
                Refresh();
            }
        }
    }
}
