using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Draws the bomb's pictures by code: the skin that is dark in the valleys and pale at the spike tips, and the glowing
    /// core. The skin is drawn for a mesh whose V runs from the valley (low) to the tip (high), with the fuse's colour in
    /// the strip at the bottom. Nothing here is random.
    /// </summary>
    internal static class BombTextureGenerator
    {
        /// <summary>Size of the skin picture in pixels.</summary>
        public static readonly Vector2Int SkinSize = new Vector2Int(64, 128);

        /// <summary>Size of the core picture, which is square.</summary>
        public const int CoreSize = 128;

        /// <summary>The body's colour in the valleys, between the spikes. Nearly black, with a hint of purple.</summary>
        public static readonly Color Valley = new Color(0.17f, 0.11f, 0.21f);

        /// <summary>The colour of a spike's tip. A pale bone.</summary>
        public static readonly Color Tip = new Color(0.93f, 0.87f, 0.7f);

        /// <summary>The fuse's colour. A mid brown, lighter than the body.</summary>
        public static readonly Color Fuse = new Color(0.62f, 0.45f, 0.28f);

        /// <summary>The glow of the core. A hot yellow: the brightest thing on the bomb.</summary>
        public static readonly Color Glow = new Color(1f, 0.86f, 0.36f);

        // How strongly the valley colour holds along a spike before the pale takes over. Above 1 keeps the base dark.
        private const float TipCurve = 1.1f;

        // How many faint streaks run down the pod, and how strong they are. A whole number, so the picture wraps.
        private const int Streaks = 9;
        private const float StreakStrength = 0.1f;

        /// <summary>The skin picture, row by row from the bottom left.</summary>
        public static Color32[] Skin()
        {
            int width = SkinSize.x;
            int height = SkinSize.y;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    Color color;
                    if (v < 0.1f)
                    {
                        color = Fuse;
                    }
                    else
                    {
                        float t = Mathf.Pow(Mathf.Clamp01((v - 0.1f) / 0.9f), TipCurve);
                        color = Color.Lerp(Valley, Tip, t);
                        float streak = 1f + (StreakStrength * Mathf.Sin((u * Streaks * 2f * Mathf.PI) + (t * 3f)));
                        color = new Color(color.r * streak, color.g * streak, color.b * streak, 1f);
                    }

                    pixels[(y * width) + x] = color;
                }
            }

            return pixels;
        }

        /// <summary>The glowing core: white, solid in the middle and soft at the edge, to be tinted yellow.</summary>
        public static Color32[] Core()
        {
            var pixels = new Color32[CoreSize * CoreSize];
            float centre = (CoreSize - 1) * 0.5f;
            for (int y = 0; y < CoreSize; y++)
            {
                for (int x = 0; x < CoreSize; x++)
                {
                    float distance = Mathf.Sqrt(((x - centre) * (x - centre)) + ((y - centre) * (y - centre))) / centre;
                    float alpha = 1f - Mathf.SmoothStep(0.5f, 1f, distance);
                    pixels[(y * CoreSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }

        /// <summary>
        /// How bright a colour is, from 0 (black) to 1 (white), as the eye sees it: the relative luminance of the
        /// colour, worked out the way contrast checks do.
        /// </summary>
        public static float Luminance(Color color)
        {
            return (0.2126f * Linear(color.r)) + (0.7152f * Linear(color.g)) + (0.0722f * Linear(color.b));
        }

        /// <summary>
        /// The grey a colour becomes on a greyscale screen: the usual weights of red, green and blue on the colour as it
        /// is drawn. 0 is black and 1 is white.
        /// </summary>
        public static float Grey(Color color)
        {
            return (0.299f * color.r) + (0.587f * color.g) + (0.114f * color.b);
        }

        /// <summary>
        /// The contrast of one brightness against another, from 1 (the same) up to 21 (black and white). The same
        /// measure that accessibility checks use.
        /// </summary>
        public static float ContrastRatio(float luminanceA, float luminanceB)
        {
            float lighter = Mathf.Max(luminanceA, luminanceB);
            float darker = Mathf.Min(luminanceA, luminanceB);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        private static float Linear(float channel)
        {
            return channel <= 0.04045f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }
    }
}
