using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Draws the HUD's pictures by code: the leaf of the Freshness meter, the NEW BEST badge and a rounded panel that
    /// stretches. They are white with soft edges, so the HUD can colour them. Placeholders until the art pass.
    /// </summary>
    internal static class UiTextureGenerator
    {
        /// <summary>The leaf is this many pixels wide and tall.</summary>
        public static readonly Vector2Int LeafSize = new Vector2Int(128, 192);

        /// <summary>The badge is this many pixels across.</summary>
        public const int BadgeSize = 192;

        /// <summary>The rounded panel is this many pixels across, with a corner of <see cref="PanelCorner"/>.</summary>
        public const int PanelSize = 64;

        /// <summary>The panel's corner radius, and so its border for stretching, in pixels.</summary>
        public const int PanelCorner = 22;

        // The soft edge of a shape is about this many pixels wide.
        private const float EdgePixels = 1.6f;

        /// <summary>A leaf standing up: a short stem at the bottom, a body that widens and ends in a point, and a vein.</summary>
        public static Color32[] Leaf()
        {
            int width = LeafSize.x;
            int height = LeafSize.y;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float body = LeafHalfWidth(v);
                float stem = v < 0.14f ? 0.045f : 0f;
                float half = Mathf.Max(body, stem);
                for (int x = 0; x < width; x++)
                {
                    float u = (((x + 0.5f) / width) * 2f) - 1f;
                    float distance = (half - Mathf.Abs(u)) * (width * 0.5f);
                    float alpha = Mathf.Clamp01((distance / EdgePixels) + 0.5f);

                    // A vein down the middle, a little darker than the blade.
                    float vein = v > 0.1f && v < 0.88f ? Mathf.Clamp01(1f - (Mathf.Abs(u) / 0.035f)) : 0f;
                    byte shade = (byte)Mathf.RoundToInt(255f * (1f - (0.22f * vein)));
                    pixels[(y * width) + x] = new Color32(shade, shade, shade, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }

        /// <summary>A round badge with a wavy edge, like a seal.</summary>
        public static Color32[] Badge()
        {
            var pixels = new Color32[BadgeSize * BadgeSize];
            float centre = (BadgeSize - 1) * 0.5f;
            for (int y = 0; y < BadgeSize; y++)
            {
                for (int x = 0; x < BadgeSize; x++)
                {
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float distance = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float angle = Mathf.Atan2(dy, dx);
                    float edge = 0.86f + (0.1f * Mathf.Cos(angle * 12f));
                    float alpha = Mathf.Clamp01(((edge - distance) * centre / EdgePixels) + 0.5f);

                    // A thin darker ring inside the edge.
                    float ring = Mathf.Clamp01(1f - (Mathf.Abs(distance - 0.68f) / 0.025f));
                    byte shade = (byte)Mathf.RoundToInt(255f * (1f - (0.18f * ring)));
                    pixels[(y * BadgeSize) + x] = new Color32(shade, shade, shade, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }

        /// <summary>A white rounded square. With its border set it stretches to any size without bending the corners.</summary>
        public static Color32[] Panel()
        {
            var pixels = new Color32[PanelSize * PanelSize];
            for (int y = 0; y < PanelSize; y++)
            {
                for (int x = 0; x < PanelSize; x++)
                {
                    // The distance inside the rounded rectangle: positive inside, negative outside.
                    float px = Mathf.Abs(x + 0.5f - (PanelSize * 0.5f)) - ((PanelSize * 0.5f) - PanelCorner);
                    float py = Mathf.Abs(y + 0.5f - (PanelSize * 0.5f)) - ((PanelSize * 0.5f) - PanelCorner);
                    float outside = Mathf.Sqrt((Mathf.Max(px, 0f) * Mathf.Max(px, 0f)) + (Mathf.Max(py, 0f) * Mathf.Max(py, 0f)));
                    float inside = Mathf.Min(Mathf.Max(px, py), 0f);
                    float distance = PanelCorner - outside - inside;
                    float alpha = Mathf.Clamp01((distance / EdgePixels) + 0.5f);
                    pixels[(y * PanelSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }

            return pixels;
        }

        // How wide the body of the leaf is at a height, as a fraction of half its width: widest low down, pointed at the top.
        private static float LeafHalfWidth(float v)
        {
            const float bodyStart = 0.1f;
            if (v < bodyStart)
            {
                return 0f;
            }

            float t = (v - bodyStart) / (1f - bodyStart);
            return 0.94f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)), 0.85f);
        }
    }
}
