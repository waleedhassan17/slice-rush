using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Draws the Clean Cut's glint by code: a long, thin white streak with a shorter one across it and a soft glow where
    /// they cross. It is white with a soft edge, so it shows on any fruit. A placeholder until the art pass.
    /// </summary>
    internal static class ScoringTextureGenerator
    {
        /// <summary>The glint is this many pixels across and tall. One world unit when imported at this many pixels per unit.</summary>
        public const int GlintSize = 256;

        // How thin the streaks are, as a fraction of the picture, and how much shorter the crosswise one is.
        private const float Thickness = 0.035f;
        private const float CrossLength = 2.2f;
        private const float GlowSize = 0.09f;

        /// <summary>The glint.</summary>
        public static Color32[] Glint()
        {
            var pixels = new Color32[GlintSize * GlintSize];
            float centre = (GlintSize - 1) * 0.5f;
            for (int y = 0; y < GlintSize; y++)
            {
                float ny = (y - centre) / centre;
                for (int x = 0; x < GlintSize; x++)
                {
                    float nx = (x - centre) / centre;
                    float along = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(nx)), 2.2f) * Gauss(ny, Thickness);
                    float across = 0.8f * Mathf.Pow(Mathf.Max(0f, 1f - (Mathf.Abs(ny) * CrossLength)), 2.2f) * Gauss(nx, Thickness);
                    float glow = 0.9f * Gauss(nx, GlowSize) * Gauss(ny, GlowSize);
                    float alpha = Mathf.Clamp01(along + across + glow);
                    pixels[(y * GlintSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }

        private static float Gauss(float value, float sigma)
        {
            return Mathf.Exp(-(value * value) / (2f * sigma * sigma));
        }
    }
}
