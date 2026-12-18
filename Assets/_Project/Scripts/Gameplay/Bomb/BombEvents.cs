using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Published when the blade cuts a bomb. The bomb has already gone back to its pool. The run controller and
    /// the blast listen.
    /// </summary>
    public readonly struct BombHit
    {
        /// <summary>Creates the event.</summary>
        public BombHit(int spawnId, Vector2 position, int swipeId)
        {
            SpawnId = spawnId;
            Position = position;
            SwipeId = swipeId;
        }

        /// <summary>The number the bomb had when it was launched.</summary>
        public int SpawnId { get; }

        /// <summary>Where it was when it was cut.</summary>
        public Vector2 Position { get; }

        /// <summary>The swipe that cut it.</summary>
        public int SwipeId { get; }
    }

    /// <summary>
    /// Published when a bomb starts flying with its fuse lit. This is the hook for the ticking loop: audio will start
    /// it here and stop it on <see cref="BombDisarmed"/>. Nothing plays yet, because audio comes later.
    /// </summary>
    public readonly struct BombArmed
    {
        /// <summary>Creates the event.</summary>
        public BombArmed(int spawnId, Vector2 position)
        {
            SpawnId = spawnId;
            Position = position;
        }

        /// <summary>The bomb's number.</summary>
        public int SpawnId { get; }

        /// <summary>Where it starts.</summary>
        public Vector2 Position { get; }
    }

    /// <summary>Published when a bomb stops being live, whether it was cut, fell off screen or was cleared.</summary>
    public readonly struct BombDisarmed
    {
        /// <summary>Creates the event.</summary>
        public BombDisarmed(int spawnId)
        {
            SpawnId = spawnId;
        }

        /// <summary>The bomb's number.</summary>
        public int SpawnId { get; }
    }
}
