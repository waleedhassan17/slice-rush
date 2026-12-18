namespace SliceRush.Gameplay
{
    /// <summary>
    /// The numbers the <see cref="FreshnessSystem"/> plays by, with no Unity types so the system can be tested
    /// alone. <c>SurvivalRules</c> makes one from the asset the designer edits.
    /// </summary>
    public readonly struct FreshnessConfig
    {
        /// <summary>The numbers the game ships with. They match the defaults of the SurvivalRules asset.</summary>
        public static FreshnessConfig Default => new FreshnessConfig(
            max: 100f, drainSmall: 12f, drainMedium: 18f, drainLarge: 25f,
            smallMaxRadius: 0.45f, largeMinRadius: 0.60f,
            chainMinimum: 3, chainRefill: 4f, chainWindow: 0.6f,
            bombDamage: 45f, lowThreshold: 25f);

        /// <summary>Creates a config. Nothing is checked here: the asset checks its own numbers.</summary>
        public FreshnessConfig(
            float max, float drainSmall, float drainMedium, float drainLarge,
            float smallMaxRadius, float largeMinRadius,
            int chainMinimum, float chainRefill, float chainWindow,
            float bombDamage, float lowThreshold)
        {
            Max = max;
            DrainSmall = drainSmall;
            DrainMedium = drainMedium;
            DrainLarge = drainLarge;
            SmallMaxRadius = smallMaxRadius;
            LargeMinRadius = largeMinRadius;
            ChainMinimum = chainMinimum;
            ChainRefill = chainRefill;
            ChainWindow = chainWindow;
            BombDamage = bombDamage;
            LowThreshold = lowThreshold;
        }

        /// <summary>The most Freshness there is, and what a run starts with.</summary>
        public float Max { get; }

        /// <summary>What a missed small fruit costs.</summary>
        public float DrainSmall { get; }

        /// <summary>What a missed medium fruit costs.</summary>
        public float DrainMedium { get; }

        /// <summary>What a missed large fruit costs.</summary>
        public float DrainLarge { get; }

        /// <summary>A fruit with a radius up to this is small.</summary>
        public float SmallMaxRadius { get; }

        /// <summary>A fruit with a radius from this up is large.</summary>
        public float LargeMinRadius { get; }

        /// <summary>How many fruit one swipe must cut, one soon after the other, to make a chain.</summary>
        public int ChainMinimum { get; }

        /// <summary>How much each fruit in a chain gives back.</summary>
        public float ChainRefill { get; }

        /// <summary>The longest gap between two cuts of one swipe that still counts as a chain, in seconds.</summary>
        public float ChainWindow { get; }

        /// <summary>What a bomb blast takes away.</summary>
        public float BombDamage { get; }

        /// <summary>Freshness below this is low: the meter pulses and the music darkens.</summary>
        public float LowThreshold { get; }

        /// <summary>The size class of a fruit with this radius.</summary>
        public FruitSize Classify(float radius)
        {
            if (radius <= SmallMaxRadius)
            {
                return FruitSize.Small;
            }

            return radius >= LargeMinRadius ? FruitSize.Large : FruitSize.Medium;
        }

        /// <summary>What a missed fruit of this size costs.</summary>
        public float DrainFor(FruitSize size)
        {
            switch (size)
            {
                case FruitSize.Small:
                    return DrainSmall;
                case FruitSize.Large:
                    return DrainLarge;
                default:
                    return DrainMedium;
            }
        }
    }
}
