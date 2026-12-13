using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>The geometry behind <see cref="CameraBounds"/>, kept free of scene objects.</summary>
    public static class CameraBoundsMath
    {
        /// <summary>
        /// The part of a plane a perspective camera sees when it looks at it straight on.
        /// </summary>
        /// <param name="verticalFov">Vertical field of view in degrees.</param>
        /// <param name="aspect">Width divided by height.</param>
        /// <param name="distance">Distance from the camera to the plane.</param>
        /// <param name="centre">Where the camera's centre line meets the plane.</param>
        public static Rect VisibleRect(float verticalFov, float aspect, float distance, Vector2 centre)
        {
            float height = 2f * distance * Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            var size = new Vector2(height * aspect, height);
            return new Rect(centre - (size * 0.5f), size);
        }

        /// <summary>
        /// Shrinks a visible world rect to the part inside the device's safe area, away from
        /// notches and rounded corners.
        /// </summary>
        /// <param name="visible">World rect covering the whole screen.</param>
        /// <param name="safeArea">Safe area in pixels, as given by Screen.safeArea.</param>
        /// <param name="screenSize">Screen size in pixels.</param>
        public static Rect SafeRect(Rect visible, Rect safeArea, Vector2 screenSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f)
            {
                return visible;
            }

            return Rect.MinMaxRect(
                Mathf.Lerp(visible.xMin, visible.xMax, safeArea.xMin / screenSize.x),
                Mathf.Lerp(visible.yMin, visible.yMax, safeArea.yMin / screenSize.y),
                Mathf.Lerp(visible.xMin, visible.xMax, safeArea.xMax / screenSize.x),
                Mathf.Lerp(visible.yMin, visible.yMax, safeArea.yMax / screenSize.y));
        }
    }
}
