using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Draws the pictures Survival mode uses, by code: the ring of the shockwave and the miss puddle. Both are white so
    /// the game can tint them. Nothing here is random.
    /// </summary>
    internal static class SurvivalTextureGenerator
    {
        /// <summary>Size of the ring picture, which is square.</summary>
        public const int RingSize = 256;

        /// <summary>Size of the puddle picture in pixels.</summary>
        public static readonly Vector2Int PuddleSize = new Vector2Int(256, 128);

        /// <summary>The ring picture is this many world units across at scale 1, which <c>ShockwaveRing</c> assumes.</summary>
        public const float RingWorldSize = 2f;

        /// <summary>The puddle picture is this many world units wide and tall at scale 1.</summary>
        public static readonly Vector2 PuddleWorldSize = new Vector2(2f, 1f);

        /// <summary>A thin ring, soft on both edges, in the outer part of the picture.</summary>
        public static Color32[] Ring()
        {
            var pixels = new Color32[RingSize * RingSize];
            float centre = (RingSize - 1) * 0.5f;
            for (int y = 0; y < RingSize; y++)
            {
                for (int x = 0; x < RingSize; x++)
                {
                    float distance = Mathf.Sqrt(((x - centre) * (x - centre)) + ((y - centre) * (y - centre))) / centre;
                    float offset = (distance - 0.84f) / 0.08f;
                    float alpha = Mathf.Exp(-(offset * offset));
                    pixels[(y * RingSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }

        /// <summary>
        /// A puddle seen from the side: flat along the bottom, which sits on the screen's edge, with a rounded and wavy
        /// top that has a few drips. Solid below that line and soft at it.
        /// </summary>
        public static Color32[] Puddle()
        {
            int width = PuddleSize.x;
            int height = PuddleSize.y;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (((x + 0.5f) / width) * 2f) - 1f;
                    float dome = Mathf.Pow(Mathf.Max(0f, 1f - (u * u)), 0.55f);
                    float ripple = 1f + (0.12f * Mathf.Sin(u * 9f)) + (0.07f * Mathf.Sin((u * 17f) + 1.3f));
                    float top = dome * ripple * 0.92f;
                    float alpha = Mathf.Clamp01(((top - v) / 0.10f) + 0.5f);
                    pixels[(y * width) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }
    }
}
