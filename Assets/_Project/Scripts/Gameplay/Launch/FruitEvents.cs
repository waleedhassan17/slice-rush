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
        public FruitLaunched(int spawnId, Vector2 position, Vector2 velocity)
        {
            SpawnId = spawnId;
            Position = position;
            Velocity = velocity;
        }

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
        public FruitMissed(int spawnId, Vector2 position)
        {
            SpawnId = spawnId;
            Position = position;
        }

        /// <summary>The number the fruit had when it was launched.</summary>
        public int SpawnId { get; }

        /// <summary>Where it was when it went below the screen.</summary>
        public Vector2 Position { get; }
    }
}
