using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>Small pieces of cut geometry that don't need a scene, so they can be tested alone.</summary>
    public static class SliceGeometry
    {
        // A chord shorter than this is a point.
        private const float MinimumChordSquared = 1e-12f;

        /// <summary>
        /// How far from a fruit's centre the blade passed: the distance from the origin to the straight path between
        /// where the blade went in and where it came out. Both points are measured from the fruit's own centre at the
        /// moment each happened, so a fruit that moves while it is cut is measured as if it stood still. A path of no
        /// length is the distance to its one point. It is a distance to the path itself, not to the line through it, so a
        /// swipe that stops short of the centre doesn't count as passing through it.
        /// </summary>
        /// <param name="entryFromCenter">Where the blade went in, relative to the fruit's centre then.</param>
        /// <param name="exitFromCenter">Where the blade came out, relative to the fruit's centre then.</param>
        public static float CenterOffset(Vector2 entryFromCenter, Vector2 exitFromCenter)
        {
            Vector2 chord = exitFromCenter - entryFromCenter;
            float lengthSquared = chord.sqrMagnitude;
            if (lengthSquared <= MinimumChordSquared)
            {
                return entryFromCenter.magnitude;
            }

            float t = Mathf.Clamp01(-Vector2.Dot(entryFromCenter, chord) / lengthSquared);
            return (entryFromCenter + (chord * t)).magnitude;
        }
    }
}
