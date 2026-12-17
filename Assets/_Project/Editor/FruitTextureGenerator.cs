using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Draws the pictures the generated fruit use: the skin, the cut face with its seeds and grain, and the stains of
    /// juice. All of it is made from hashed noise and shapes, with no stored random state, so the same fruit always
    /// gets the same pixels.
    /// </summary>
    internal static class FruitTextureGenerator
    {
        /// <summary>Size of a skin picture. It wraps around the fruit, so it is twice as wide as tall.</summary>
        public static readonly Vector2Int SkinSize = new Vector2Int(128, 64);

        /// <summary>Size of a cut face picture.</summary>
        public const int FleshSize = 128;

        /// <summary>Size of a stain picture.</summary>
        public const int SplatterSize = 128;

        /// <summary>How many different stains there are.</summary>
        public const int SplatterVariants = 4;

        private static readonly Color StemBrown = new Color(0.36f, 0.24f, 0.12f);

        /// <summary>The skin, from the bottom left. Across is a turn round the fruit, up is from the bottom to the top.</summary>
        public static Color32[] Skin(FruitSpec spec)
        {
            uint seed = SeedOf(spec.Id);
            int width = SkinSize.x;
            int height = SkinSize.y;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    Color color = v < FruitMeshBuilder.StemStripHeight
                        ? StemColor(spec, u, v, seed)
                        : SkinColor(spec, u, (v - FruitMeshBuilder.StemStripHeight) / (1f - FruitMeshBuilder.StemStripHeight), seed);
                    pixels[(y * width) + x] = color;
                }
            }

            return pixels;
        }

        /// <summary>The cut face. The fruit's outline is the circle that touches the picture's four sides.</summary>
        public static Color32[] Flesh(FruitSpec spec)
        {
            uint seed = SeedOf(spec.Id) + 77u;
            var pixels = new Color32[FleshSize * FleshSize];
            for (int y = 0; y < FleshSize; y++)
            {
                for (int x = 0; x < FleshSize; x++)
                {
                    float fx = (((x + 0.5f) / FleshSize) * 2f) - 1f;
                    float fy = (((y + 0.5f) / FleshSize) * 2f) - 1f;
                    pixels[(y * FleshSize) + x] = FleshColor(spec, fx, fy, seed);
                }
            }

            return pixels;
        }

        /// <summary>One of the stains: white, with its shape in the alpha. It is tinted with the fruit's juice colour.</summary>
        public static Color32[] Splatter(int variant)
        {
            uint seed = 9000u + (uint)variant;
            var pixels = new Color32[SplatterSize * SplatterSize];

            // The ragged edge of the main blob: a few waves of different lengths, with their own phases.
            float[] phase = new float[8];
            for (int i = 0; i < phase.Length; i++)
            {
                phase[i] = Unit(Hash(i, 3, seed)) * 2f * Mathf.PI;
            }

            float baseRadius = 0.40f + (0.03f * variant);
            int drops = 7 + variant;
            int drips = 2 + (variant % 2);

            for (int y = 0; y < SplatterSize; y++)
            {
                for (int x = 0; x < SplatterSize; x++)
                {
                    float fx = (((x + 0.5f) / SplatterSize) * 2f) - 1f;
                    float fy = (((y + 0.5f) / SplatterSize) * 2f) - 1f;
                    float alpha = BlobAlpha(fx, fy, baseRadius, phase, seed);

                    for (int d = 0; d < drops; d++)
                    {
                        float angle = Unit(Hash(d, 11, seed)) * 2f * Mathf.PI;
                        float distance = 0.62f + (0.30f * Unit(Hash(d, 12, seed)));
                        float size = 0.02f + (0.055f * Unit(Hash(d, 13, seed)));
                        float away = Vector2.Distance(new Vector2(fx, fy), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance);
                        alpha = Mathf.Max(alpha, 1f - Mathf.SmoothStep(size * 0.6f, size, away));
                    }

                    for (int k = 0; k < drips; k++)
                    {
                        float sideways = ((Unit(Hash(k, 21, seed)) * 2f) - 1f) * 0.3f;
                        float length = 0.25f + (0.25f * Unit(Hash(k, 22, seed)));
                        alpha = Mathf.Max(alpha, DripAlpha(fx - sideways, fy, baseRadius * 0.8f, length));
                    }

                    // A little unevenness inside, so it isn't a flat stamp.
                    alpha *= 0.9f + (0.1f * Fbm(fx * 6f, fy * 6f, seed, 0));
                    pixels[(y * SplatterSize) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
                }
            }

            return pixels;
        }

        private static float BlobAlpha(float x, float y, float baseRadius, float[] phase, uint seed)
        {
            float distance = Mathf.Sqrt((x * x) + (y * y));
            float angle = Mathf.Atan2(y, x);
            float edge = 1f;
            for (int k = 2; k < phase.Length + 2; k++)
            {
                edge += (0.16f / k) * Mathf.Sin((k * angle) + phase[k - 2]) * 1.6f;
            }

            // Short sharp spikes where the noise is high.
            edge += 0.22f * Mathf.Pow(Mathf.Max(0f, Noise(angle * 2.2f, 5f, seed, 0) - 0.55f) * 2.2f, 2f);
            float radius = baseRadius * edge;
            return 1f - Mathf.SmoothStep(radius - 0.035f, radius + 0.035f, distance);
        }

        // A streak that runs down from the bottom of the blob and ends in a round drop.
        private static float DripAlpha(float x, float y, float top, float length)
        {
            float into = -y - top;
            if (into < -0.05f)
            {
                return 0f;
            }

            float along = Mathf.Clamp01(into / length);
            float width = Mathf.Lerp(0.045f, 0.022f, along);
            float streak = (1f - Mathf.SmoothStep(width * 0.5f, width, Mathf.Abs(x))) * (into <= length ? 1f : 0f);
            float bulb = 1f - Mathf.SmoothStep(0.03f, 0.055f, Vector2.Distance(new Vector2(x, y), new Vector2(0f, -top - length)));
            return Mathf.Max(streak, bulb);
        }

        private static Color StemColor(FruitSpec spec, float u, float v, uint seed)
        {
            // An orange has a small green button instead of a brown stem.
            Color baseColor = spec.Shape == FruitShape.Orange ? spec.SkinC : StemBrown;
            float grain = Noise(u * 20f, v * 40f, seed + 5u, 20);
            return Shade(baseColor, 0.85f + (0.3f * grain));
        }

        private static Color SkinColor(FruitSpec spec, float u, float height, uint seed)
        {
            // Height is 0 at the bottom of the fruit and 1 at the top. Noise is told how many cells it has
            // across, so the picture meets itself where it wraps around.
            switch (spec.Skin)
            {
                case SkinStyle.Apple:
                {
                    float shade = Mathf.SmoothStep(0.1f, 0.8f, height);
                    Color color = Color.Lerp(spec.SkinB, spec.SkinA, shade);

                    // Long streaks of yellow, running from the stem down.
                    float streak = Fbm(u * 18f, height * 2.5f, seed, 18);
                    color = Color.Lerp(color, spec.SkinC, Mathf.SmoothStep(0.52f, 0.78f, streak) * 0.55f);

                    // Small pale dots.
                    float dot = Noise(u * 70f, height * 35f, seed + 3u, 70);
                    return Shade(color, dot > 0.86f ? 1.25f : 0.95f + (0.1f * streak));
                }

                case SkinStyle.Pitted:
                {
                    Color color = Color.Lerp(spec.SkinB, spec.SkinA, Fbm(u * 14f, height * 7f, seed, 14));
                    float pit = Noise(u * 64f, height * 32f, seed + 9u, 64);
                    return Shade(color, pit > 0.78f ? 0.82f : 1f + (0.06f * (pit - 0.4f)));
                }

                case SkinStyle.Stripes:
                {
                    // Wavy bands from one end to the other.
                    float wave = (u * 8f) + (0.7f * Fbm(u * 4f, height * 3f, seed, 4));
                    float band = 0.5f + (0.5f * Mathf.Sin(2f * Mathf.PI * wave));
                    float light = Mathf.SmoothStep(0.35f, 0.65f, band);
                    Color color = Color.Lerp(spec.SkinB, spec.SkinA, light);
                    color = Color.Lerp(color, spec.SkinC, light * 0.35f * Fbm(u * 24f, height * 12f, seed + 1u, 24));
                    return Shade(color, 0.94f + (0.12f * Noise(u * 80f, height * 40f, seed + 2u, 80)));
                }

                case SkinStyle.Fuzzy:
                {
                    Color color = Color.Lerp(spec.SkinB, spec.SkinA, Fbm(u * 24f, height * 12f, seed, 24));
                    float fuzz = Noise(u * 96f, height * 48f, seed + 4u, 96);
                    return Color.Lerp(color, spec.SkinC, fuzz * fuzz * 0.5f);
                }

                case SkinStyle.Bloom:
                {
                    Color color = Color.Lerp(spec.SkinB, spec.SkinA, height);
                    float bloom = Fbm(u * 10f, height * 5f, seed, 10);
                    return Color.Lerp(color, spec.SkinC, Mathf.SmoothStep(0.4f, 0.9f, bloom) * 0.45f);
                }

                case SkinStyle.Blush:
                {
                    float blush = Mathf.SmoothStep(0.3f, 0.8f, (Fbm(u * 4f, height * 3f, seed, 4) * 0.7f) + ((1f - height) * 0.35f));
                    Color color = Color.Lerp(spec.SkinA, spec.SkinB, blush * 0.85f);
                    float fuzz = Noise(u * 80f, height * 40f, seed + 6u, 80);
                    return Color.Lerp(color, spec.SkinC, fuzz * 0.25f);
                }

                default:
                    return spec.SkinA;
            }
        }

        private static Color FleshColor(FruitSpec spec, float x, float y, uint seed)
        {
            float distance = Mathf.Sqrt((x * x) + (y * y));
            float angle = Mathf.Atan2(y, x);

            // Outside the circle isn't shown, but it must not be black at the edge when the picture is filtered.
            if (distance > 0.965f)
            {
                return Shade(spec.Rim, 0.92f + (0.16f * Noise(x * 12f, y * 12f, seed, 0)));
            }

            float grain = Noise(x * 40f, y * 40f, seed + 1u, 0);
            switch (spec.Flesh)
            {
                case FleshStyle.Apple:
                    return AppleFlesh(spec, x, y, distance, angle, grain, seed);
                case FleshStyle.Citrus:
                    return CitrusFlesh(spec, distance, angle, grain, seed);
                case FleshStyle.Watermelon:
                    return WatermelonFlesh(spec, x, y, distance, grain, seed);
                case FleshStyle.Kiwi:
                    return KiwiFlesh(spec, distance, angle, grain, seed);
                case FleshStyle.StoneFruit:
                    return StoneFruitFlesh(spec, x, y, distance, angle, grain, seed);
                case FleshStyle.Plain:
                    return PlainFlesh(spec, x, y, distance, grain, seed);
                default:
                    return spec.FleshA;
            }
        }

        private static Color AppleFlesh(FruitSpec spec, float x, float y, float distance, float angle, float grain, uint seed)
        {
            // Pale flesh that gets a little darker toward the middle, with a star-shaped core.
            Color color = Color.Lerp(spec.FleshA, spec.FleshB, Mathf.SmoothStep(0.9f, 0.2f, distance) * 0.7f);
            color = Shade(color, 0.96f + (0.08f * grain));
            float coreEdge = 0.27f + (0.05f * Mathf.Cos(5f * angle));
            if (distance < coreEdge)
            {
                color = Color.Lerp(spec.FleshB, new Color(0.8f, 0.72f, 0.45f), 0.5f);
                color = Shade(color, 0.92f + (0.1f * grain));
            }

            if (Mathf.Abs(distance - coreEdge) < 0.018f)
            {
                color = Shade(color, 0.8f);
            }

            // Five seeds in the core, pointing outward.
            for (int k = 0; k < 5; k++)
            {
                float seedAngle = ((k + 0.25f) * 2f * Mathf.PI / 5f);
                var centre = new Vector2(Mathf.Cos(seedAngle), Mathf.Sin(seedAngle)) * 0.13f;
                Vector2 toSeed = new Vector2(x, y) - centre;
                float along = Vector2.Dot(toSeed, new Vector2(Mathf.Cos(seedAngle), Mathf.Sin(seedAngle)));
                float across = (toSeed - (new Vector2(Mathf.Cos(seedAngle), Mathf.Sin(seedAngle)) * along)).magnitude;
                float inside = ((along * along) / (0.065f * 0.065f)) + ((across * across) / (0.034f * 0.034f));
                if (inside < 1f)
                {
                    color = Color.Lerp(spec.FleshC, spec.FleshC * 1.5f, 0.3f * grain);
                }
            }

            return color;
        }

        private static Color CitrusFlesh(FruitSpec spec, float distance, float angle, float grain, uint seed)
        {
            // Rind, a ring of pith, then wedges separated by thin walls and a pale middle.
            if (distance > 0.915f)
            {
                return Shade(spec.Rim, 0.9f + (0.2f * grain));
            }

            if (distance > 0.865f)
            {
                return Shade(spec.FleshB, 0.96f + (0.06f * grain));
            }

            float turn = Mathf.Repeat((angle / (2f * Mathf.PI)) + 1f, 1f) * spec.Segments;
            float fromWall = Mathf.Min(Mathf.Repeat(turn, 1f), 1f - Mathf.Repeat(turn, 1f));
            float wall = 0.05f / Mathf.Max(distance, 0.2f);
            if (distance < 0.09f || fromWall < wall)
            {
                return Shade(spec.FleshB, 0.97f + (0.05f * grain));
            }

            // Juice sacs: small cells of brighter and duller colour, longer toward the middle.
            float sacs = Noise(Mathf.Cos(angle) * distance * 55f, Mathf.Sin(angle) * distance * 55f, seed + 2u, 0);
            Color color = Color.Lerp(spec.FleshA, spec.FleshC, 0.35f * sacs);
            color = Color.Lerp(color, spec.FleshB, Mathf.SmoothStep(0.5f, 0.1f, distance) * 0.4f);
            return Shade(color, 0.93f + (0.14f * grain));
        }

        private static Color WatermelonFlesh(FruitSpec spec, float x, float y, float distance, float grain, uint seed)
        {
            // From the outside: dark rind, a light green band, a white band, and then red flesh, paler in the middle.
            if (distance > 0.915f)
            {
                return Shade(spec.Rim, 0.95f + (0.1f * grain));
            }

            if (distance > 0.88f)
            {
                return Shade(new Color(0.55f, 0.78f, 0.4f), 0.95f + (0.1f * grain));
            }

            if (distance > 0.84f)
            {
                return Shade(new Color(0.96f, 0.98f, 0.9f), 0.97f + (0.06f * grain));
            }

            Color color = Color.Lerp(spec.FleshA, spec.FleshB, Mathf.SmoothStep(0.45f, 0.0f, distance) * 0.55f);
            color = Shade(color, 0.94f + (0.12f * grain));

            // Black seeds scattered over the flesh, all pointing toward the middle.
            for (int k = 0; k < 16; k++)
            {
                float seedAngle = Unit(Hash(k, 31, seed)) * 2f * Mathf.PI;
                float seedDistance = 0.22f + (0.5f * Unit(Hash(k, 32, seed)));
                var centre = new Vector2(Mathf.Cos(seedAngle), Mathf.Sin(seedAngle)) * seedDistance;
                var toMiddle = new Vector2(-Mathf.Cos(seedAngle), -Mathf.Sin(seedAngle));
                Vector2 offset = new Vector2(x, y) - centre;
                float along = Vector2.Dot(offset, toMiddle);
                float across = (offset - (toMiddle * along)).magnitude;
                if (((along * along) / (0.05f * 0.05f)) + ((across * across) / (0.022f * 0.022f)) < 1f)
                {
                    return Shade(spec.FleshC, 1f + (0.5f * (grain - 0.5f)));
                }
            }

            return color;
        }

        private static Color KiwiFlesh(FruitSpec spec, float distance, float angle, float grain, uint seed)
        {
            // A pale middle with rays running out of it, and a ring of small dark seeds.
            if (distance < 0.17f)
            {
                return Shade(spec.FleshB, 0.96f + (0.08f * grain));
            }

            float rays = 0.5f + (0.5f * Mathf.Sin((angle * 44f) + (6f * Noise(angle * 3f, 1f, seed, 0))));
            Color color = Color.Lerp(spec.FleshA, spec.FleshB, Mathf.SmoothStep(0.65f, 0.18f, distance) * 0.8f);
            color = Shade(color, 0.9f + (0.16f * rays) + (0.06f * (grain - 0.5f)));

            const int SeedCount = 34;
            float step = 2f * Mathf.PI / SeedCount;
            float nearest = Mathf.Round(angle / step) * step;
            var seedPosition = new Vector2(Mathf.Cos(nearest), Mathf.Sin(nearest)) * 0.3f;
            var point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
            if (Vector2.Distance(point, seedPosition) < 0.024f)
            {
                return spec.FleshC;
            }

            return color;
        }

        private static Color StoneFruitFlesh(FruitSpec spec, float x, float y, float distance, float angle, float grain, uint seed)
        {
            // The stone: an oval in the middle, rough and a darker brown at its edge.
            float stone = ((x * x) / (0.30f * 0.30f)) + ((y * y) / (0.2f * 0.2f));
            if (stone < 1f)
            {
                float ridges = 0.5f + (0.5f * Mathf.Sin((x * 40f) + (4f * Noise(x * 8f, y * 8f, seed, 0))));
                Color color = Shade(spec.FleshC, 0.85f + (0.2f * ridges));
                return stone > 0.8f ? Shade(color, 0.8f) : color;
            }

            // Flesh, redder close to the stone and with a fine grain.
            float near = Mathf.SmoothStep(0.62f, 0.3f, distance);
            Color flesh = Color.Lerp(spec.FleshA, spec.FleshB, near * 0.85f);
            float fibres = Noise(Mathf.Cos(angle) * 6f, distance * 14f, seed + 3u, 0);
            return Shade(flesh, 0.92f + (0.1f * grain) + (0.08f * fibres));
        }

        private static Color PlainFlesh(FruitSpec spec, float x, float y, float distance, float grain, uint seed)
        {
            Color color = Color.Lerp(spec.FleshA, spec.FleshB, Mathf.SmoothStep(0.9f, 0.1f, distance) * 0.5f);
            color = Shade(color, 0.93f + (0.14f * grain));

            // A handful of small seeds, put in the same places every time.
            for (int k = 0; k < 8; k++)
            {
                float seedAngle = Unit(Hash(k, 41, seed)) * 2f * Mathf.PI;
                float seedDistance = 0.15f + (0.45f * Unit(Hash(k, 42, seed)));
                var centre = new Vector2(Mathf.Cos(seedAngle), Mathf.Sin(seedAngle)) * seedDistance;
                if (Vector2.Distance(new Vector2(x, y), centre) < 0.03f)
                {
                    return spec.FleshC;
                }
            }

            return color;
        }

        private static Color Shade(Color color, float factor)
        {
            return new Color(Mathf.Clamp01(color.r * factor), Mathf.Clamp01(color.g * factor), Mathf.Clamp01(color.b * factor), 1f);
        }

        /// <summary>A number from a name, the same on every run and machine.</summary>
        private static uint SeedOf(string text)
        {
            uint hash = 2166136261u;
            unchecked
            {
                for (int i = 0; i < text.Length; i++)
                {
                    hash = (hash ^ text[i]) * 16777619u;
                }
            }

            return hash;
        }

        private static uint Hash(int x, int y, uint seed)
        {
            unchecked
            {
                uint h = ((uint)x * 374761393u) + ((uint)y * 668265263u) + (seed * 2246822519u);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        private static float Unit(uint hash)
        {
            return (hash & 0xFFFFFFu) / 16777215f;
        }

        // Smooth noise from 0 to 1. If wrap is above zero, the pattern repeats after that many cells across.
        private static float Noise(float x, float y, uint seed, int wrap)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = Mathf.SmoothStep(0f, 1f, x - x0);
            float ty = Mathf.SmoothStep(0f, 1f, y - y0);
            float a = Cell(x0, y0, seed, wrap);
            float b = Cell(x0 + 1, y0, seed, wrap);
            float c = Cell(x0, y0 + 1, seed, wrap);
            float d = Cell(x0 + 1, y0 + 1, seed, wrap);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        private static float Cell(int x, int y, uint seed, int wrap)
        {
            int column = wrap > 0 ? ((x % wrap) + wrap) % wrap : x;
            return Unit(Hash(column, y, seed));
        }

        // Three layers of noise, each twice as fine and half as strong as the one before.
        private static float Fbm(float x, float y, uint seed, int wrap)
        {
            float total = 0f;
            float strength = 0.5f;
            float scale = 1f;
            float sum = 0f;
            for (int octave = 0; octave < 3; octave++)
            {
                total += strength * Noise(x * scale, y * scale, seed + (uint)octave, wrap > 0 ? wrap * (int)scale : 0);
                sum += strength;
                strength *= 0.5f;
                scale *= 2f;
            }

            return total / sum;
        }
    }
}
