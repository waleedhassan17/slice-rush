using UnityEngine;

namespace SliceRush.EditorTools
{
    /// <summary>The shape of a fruit's body. Each is a sphere pushed and pulled into the fruit's outline.</summary>
    internal enum FruitShape
    {
        Apple,
        Orange,
        Lemon,
        Lime,
        Watermelon,
        Kiwi,
        Plum,
        Peach
    }

    /// <summary>How a fruit's skin is drawn.</summary>
    internal enum SkinStyle
    {
        /// <summary>Red with streaks of yellow.</summary>
        Apple,

        /// <summary>One colour with small pits, like citrus peel.</summary>
        Pitted,

        /// <summary>Bands from stem to end, like a watermelon.</summary>
        Stripes,

        /// <summary>Brown and fuzzy.</summary>
        Fuzzy,

        /// <summary>Dark with a pale dusty bloom, like a plum.</summary>
        Bloom,

        /// <summary>A soft blush of red on a lighter colour, like a peach.</summary>
        Blush
    }

    /// <summary>How a fruit's cut face is drawn.</summary>
    internal enum FleshStyle
    {
        /// <summary>A core with seeds in the middle.</summary>
        Apple,

        /// <summary>Rind, pith and wedge-shaped segments.</summary>
        Citrus,

        /// <summary>Thin rind, red flesh and black seeds.</summary>
        Watermelon,

        /// <summary>Green with rays from a pale centre and a ring of small seeds.</summary>
        Kiwi,

        /// <summary>Flesh around a stone.</summary>
        StoneFruit,

        /// <summary>Plain flesh with a fine grain and a few small seeds. For models that aren't one of the eight.</summary>
        Plain
    }

    /// <summary>Describes one fruit that the factory can make from nothing: its shape, colours and play numbers.</summary>
    internal sealed class FruitSpec
    {
        public string Id;
        public string DisplayName;
        public FruitShape Shape;
        public SkinStyle Skin;
        public FleshStyle Flesh;

        /// <summary>Half the fruit's size at scale 1, in world units.</summary>
        public float Radius;

        /// <summary>The length of the stem relative to the body, or 0 for none.</summary>
        public float StemLength;

        /// <summary>For citrus: how many segments the cut face shows.</summary>
        public int Segments;

        public Color SkinA;
        public Color SkinB;
        public Color SkinC;
        public Color FleshA;
        public Color FleshB;
        public Color FleshC;
        public Color Rim;
        public Color Juice;
        public float JuiceAmount = 1f;
        public float Weight = 1f;
        public int Points = 1;
        public float SkinSmoothness = 0.4f;
        public Vector2 ScaleRange = new Vector2(0.9f, 1.15f);
        public Vector2 SpinRange = new Vector2(90f, 360f);
        public float SpeedMultiplier = 1f;

        /// <summary>Which of the four splatter pictures it leaves, from 0.</summary>
        public int SplatterIndex;
    }

    /// <summary>The eight fruit the factory makes when there are no models to import.</summary>
    internal static class FruitSpecs
    {
        /// <summary>The chance of a common fruit, which the weights of the others are measured against.</summary>
        public const float CommonWeight = 1f;

        /// <summary>A watermelon is big and heavy, so it comes up half as often.</summary>
        public const float WatermelonWeight = 0.5f;

        /// <summary>Makes the list. A new one each time, so no state is shared.</summary>
        public static FruitSpec[] All()
        {
            return new[]
            {
                new FruitSpec
                {
                    Id = "apple", DisplayName = "Apple", Shape = FruitShape.Apple, Skin = SkinStyle.Apple, Flesh = FleshStyle.Apple,
                    Radius = 0.50f, StemLength = 0.32f,
                    SkinA = Rgb(0.80f, 0.10f, 0.10f), SkinB = Rgb(0.60f, 0.05f, 0.08f), SkinC = Rgb(0.88f, 0.72f, 0.22f),
                    FleshA = Rgb(0.98f, 0.94f, 0.76f), FleshB = Rgb(0.90f, 0.84f, 0.58f), FleshC = Rgb(0.35f, 0.18f, 0.08f),
                    Rim = Rgb(0.75f, 0.12f, 0.12f), Juice = Rgb(0.96f, 0.84f, 0.50f), Weight = CommonWeight, SkinSmoothness = 0.55f,
                    SplatterIndex = 0
                },
                new FruitSpec
                {
                    Id = "orange", DisplayName = "Orange", Shape = FruitShape.Orange, Skin = SkinStyle.Pitted, Flesh = FleshStyle.Citrus,
                    Radius = 0.52f, StemLength = 0.08f, Segments = 10,
                    SkinA = Rgb(0.98f, 0.55f, 0.08f), SkinB = Rgb(0.90f, 0.42f, 0.04f), SkinC = Rgb(0.45f, 0.62f, 0.15f),
                    FleshA = Rgb(1.00f, 0.62f, 0.12f), FleshB = Rgb(1.00f, 0.90f, 0.70f), FleshC = Rgb(0.96f, 0.50f, 0.05f),
                    Rim = Rgb(0.96f, 0.50f, 0.05f), Juice = Rgb(1.00f, 0.56f, 0.10f), Weight = CommonWeight, SkinSmoothness = 0.35f,
                    SplatterIndex = 1
                },
                new FruitSpec
                {
                    Id = "lemon", DisplayName = "Lemon", Shape = FruitShape.Lemon, Skin = SkinStyle.Pitted, Flesh = FleshStyle.Citrus,
                    Radius = 0.46f, Segments = 9,
                    SkinA = Rgb(0.99f, 0.89f, 0.16f), SkinB = Rgb(0.92f, 0.78f, 0.10f), SkinC = Rgb(0.5f, 0.55f, 0.15f),
                    FleshA = Rgb(1.00f, 0.94f, 0.45f), FleshB = Rgb(1.00f, 0.98f, 0.80f), FleshC = Rgb(0.95f, 0.85f, 0.20f),
                    Rim = Rgb(0.95f, 0.82f, 0.14f), Juice = Rgb(1.00f, 0.93f, 0.32f), Weight = CommonWeight, SkinSmoothness = 0.4f,
                    SplatterIndex = 2
                },
                new FruitSpec
                {
                    Id = "lime", DisplayName = "Lime", Shape = FruitShape.Lime, Skin = SkinStyle.Pitted, Flesh = FleshStyle.Citrus,
                    Radius = 0.41f, Segments = 10, SpeedMultiplier = 1.05f,
                    SkinA = Rgb(0.40f, 0.72f, 0.12f), SkinB = Rgb(0.30f, 0.58f, 0.08f), SkinC = Rgb(0.5f, 0.6f, 0.2f),
                    FleshA = Rgb(0.70f, 0.88f, 0.34f), FleshB = Rgb(0.90f, 0.97f, 0.65f), FleshC = Rgb(0.45f, 0.72f, 0.14f),
                    Rim = Rgb(0.32f, 0.60f, 0.10f), Juice = Rgb(0.55f, 0.86f, 0.20f), Weight = CommonWeight, SkinSmoothness = 0.4f,
                    SplatterIndex = 3
                },
                new FruitSpec
                {
                    Id = "watermelon", DisplayName = "Watermelon", Shape = FruitShape.Watermelon, Skin = SkinStyle.Stripes, Flesh = FleshStyle.Watermelon,
                    Radius = 0.75f, StemLength = 0.10f, Points = 2, SpeedMultiplier = 0.9f,
                    ScaleRange = new Vector2(0.9f, 1.1f), SpinRange = new Vector2(45f, 180f),
                    SkinA = Rgb(0.20f, 0.52f, 0.24f), SkinB = Rgb(0.06f, 0.28f, 0.12f), SkinC = Rgb(0.45f, 0.72f, 0.30f),
                    FleshA = Rgb(0.95f, 0.22f, 0.27f), FleshB = Rgb(1.00f, 0.50f, 0.50f), FleshC = Rgb(0.08f, 0.05f, 0.05f),
                    Rim = Rgb(0.10f, 0.36f, 0.16f), Juice = Rgb(0.96f, 0.26f, 0.32f), JuiceAmount = 1.3f,
                    Weight = WatermelonWeight, SkinSmoothness = 0.5f,
                    SplatterIndex = 0
                },
                new FruitSpec
                {
                    Id = "kiwi", DisplayName = "Kiwi", Shape = FruitShape.Kiwi, Skin = SkinStyle.Fuzzy, Flesh = FleshStyle.Kiwi,
                    Radius = 0.41f, StemLength = 0.05f,
                    SkinA = Rgb(0.58f, 0.42f, 0.24f), SkinB = Rgb(0.42f, 0.30f, 0.16f), SkinC = Rgb(0.72f, 0.58f, 0.36f),
                    FleshA = Rgb(0.48f, 0.78f, 0.20f), FleshB = Rgb(0.95f, 0.95f, 0.72f), FleshC = Rgb(0.08f, 0.06f, 0.04f),
                    Rim = Rgb(0.50f, 0.36f, 0.20f), Juice = Rgb(0.52f, 0.82f, 0.22f), Weight = CommonWeight, SkinSmoothness = 0.1f,
                    SplatterIndex = 1
                },
                new FruitSpec
                {
                    Id = "plum", DisplayName = "Plum", Shape = FruitShape.Plum, Skin = SkinStyle.Bloom, Flesh = FleshStyle.StoneFruit,
                    Radius = 0.43f, StemLength = 0.20f,
                    SkinA = Rgb(0.36f, 0.11f, 0.40f), SkinB = Rgb(0.22f, 0.06f, 0.28f), SkinC = Rgb(0.70f, 0.62f, 0.78f),
                    FleshA = Rgb(0.96f, 0.72f, 0.22f), FleshB = Rgb(0.88f, 0.45f, 0.18f), FleshC = Rgb(0.45f, 0.28f, 0.14f),
                    Rim = Rgb(0.28f, 0.08f, 0.32f), Juice = Rgb(0.72f, 0.22f, 0.52f), Weight = CommonWeight, SkinSmoothness = 0.6f,
                    SplatterIndex = 2
                },
                new FruitSpec
                {
                    Id = "peach", DisplayName = "Peach", Shape = FruitShape.Peach, Skin = SkinStyle.Blush, Flesh = FleshStyle.StoneFruit,
                    Radius = 0.48f, StemLength = 0.12f,
                    SkinA = Rgb(1.00f, 0.72f, 0.42f), SkinB = Rgb(0.95f, 0.36f, 0.30f), SkinC = Rgb(0.98f, 0.85f, 0.60f),
                    FleshA = Rgb(1.00f, 0.80f, 0.34f), FleshB = Rgb(0.92f, 0.36f, 0.24f), FleshC = Rgb(0.50f, 0.30f, 0.16f),
                    Rim = Rgb(0.96f, 0.50f, 0.34f), Juice = Rgb(1.00f, 0.70f, 0.36f), Weight = CommonWeight, SkinSmoothness = 0.15f,
                    SplatterIndex = 3
                }
            };
        }

        private static Color Rgb(float r, float g, float b)
        {
            return new Color(r, g, b, 1f);
        }
    }
}
