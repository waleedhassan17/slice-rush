using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Published when a fruit is launched. This is the hook for the launch sound and effects:
    /// nothing plays yet, because audio comes later.
    /// </summary>
    public readonly struct FruitLaunched
    {
        /// <summary>Creates the event.</summary>
        public FruitLaunched(int spawnId, Vector2 position, Vector2 velocity, string fruitId = "", int burstId = 0)
        {
            BurstId = burstId;
            FruitId = fruitId;
            SpawnId = spawnId;
            Position = position;
            Velocity = velocity;
        }

        /// <summary>Which kind of fruit it is, as in <c>FruitData.Id</c>. Empty if the spawner doesn't say.</summary>
        public string FruitId { get; }

        /// <summary>Which burst it was launched in. Things launched together share a number. 0 if the spawner doesn't say.</summary>
        public int BurstId { get; }

        /// <summary>The fruit's number, counting up from 1 for each spawner. It is not reused while the game runs.</summary>
        public int SpawnId { get; }

        /// <summary>Where it starts, below the screen.</summary>
        public Vector2 Position { get; }

        /// <summary>How fast it starts.</summary>
        public Vector2 Velocity { get; }
    }

    /// <summary>
    /// Published when a fruit falls back off the bottom of the screen without being cut. The fruit has
    /// already gone back to its pool, so only its number and last position are given.
    /// </summary>
    public readonly struct FruitMissed
    {
        /// <summary>Creates the event.</summary>
        public FruitMissed(int spawnId, Vector2 position, string fruitId = "", float dataRadius = 0f)
        {
            SpawnId = spawnId;
            Position = position;
            FruitId = fruitId;
            DataRadius = dataRadius;
        }

        /// <summary>Which kind of fruit it was. Empty if the sender doesn't say.</summary>
        public string FruitId { get; }

        /// <summary>The radius of its kind, before the random scale, which decides how big it counts as. 0 if not said.</summary>
        public float DataRadius { get; }

        /// <summary>The number the fruit had when it was launched.</summary>
        public int SpawnId { get; }

        /// <summary>Where it was when it went below the screen.</summary>
        public Vector2 Position { get; }
    }

    /// <summary>
    /// Published when the blade cuts a fruit, at the moment the halves are made. Scoring, combos, juice and
    /// splatters listen to this. The fruit has already gone back to its pool, so everything they need is here.
    /// </summary>
    public readonly struct FruitSliced
    {
        /// <summary>Creates the event.</summary>
        public FruitSliced(
            string fruitId, int spawnId, Vector2 position, Vector2 direction, int swipeId, double time,
            Color juiceColor, float juiceAmount, float radius, Sprite splatter, int points = 0,
            float centerOffset = -1f, Vector2 velocity = default, float gravity = 0f)
        {
            CenterOffset = centerOffset;
            Velocity = velocity;
            Gravity = gravity;
            Points = points;
            Splatter = splatter;
            FruitId = fruitId;
            SpawnId = spawnId;
            Position = position;
            Direction = direction;
            SwipeId = swipeId;
            Time = time;
            JuiceColor = juiceColor;
            JuiceAmount = juiceAmount;
            Radius = radius;
        }

        /// <summary>Which kind of fruit it was.</summary>
        public string FruitId { get; }

        /// <summary>The number the fruit had when it was launched.</summary>
        public int SpawnId { get; }

        /// <summary>Where the fruit was when it was cut.</summary>
        public Vector2 Position { get; }

        /// <summary>The way the blade went, as a unit vector.</summary>
        public Vector2 Direction { get; }

        /// <summary>The swipe that made the cut. Fruit with the same number were cut by one swipe.</summary>
        public int SwipeId { get; }

        /// <summary>When the blade came out of the fruit, on the blade's clock.</summary>
        public double Time { get; }

        /// <summary>The colour of its juice.</summary>
        public Color JuiceColor { get; }

        /// <summary>How much juice it gives, as a multiplier. 1 is normal.</summary>
        public float JuiceAmount { get; }

        /// <summary>The fruit's radius, scale included.</summary>
        public float Radius { get; }

        /// <summary>The stain to leave on the background. May be null for a fruit that leaves none.</summary>
        public Sprite Splatter { get; }

        /// <summary>The points the fruit is worth before any score rule changes them: its <c>basePoints</c>.</summary>
        public int Points { get; }

        /// <summary>
        /// How far from the fruit's centre the blade passed, in world units. Negative if the cutter didn't measure it.
        /// Compare it with <see cref="Radius"/> to tell a Clean Cut.
        /// </summary>
        public float CenterOffset { get; }

        /// <summary>How fast the fruit was moving when it was cut. The cut's effects fly along with it.</summary>
        public Vector2 Velocity { get; }

        /// <summary>The fruit's downward acceleration, in world units a second a second.</summary>
        public float Gravity { get; }
    }
}
