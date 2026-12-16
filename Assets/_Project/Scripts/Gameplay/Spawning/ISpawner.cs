using System.Collections.Generic;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Something that throws things into the play area. The temporary spawner implements it now, and the
    /// wave designer will later, so everything else talks to this and doesn't care which is in the scene.
    /// </summary>
    public interface ISpawner
    {
        /// <summary>Whether it is launching things.</summary>
        bool IsSpawning { get; }

        /// <summary>How many of the things it launched are still in play.</summary>
        int ActiveCount { get; }

        /// <summary>The things it launched that are still in play. Read it with an index loop, not foreach.</summary>
        IReadOnlyList<Launchable> Active { get; }

        /// <summary>Starts launching. Starting again while running does nothing.</summary>
        void StartSpawning();

        /// <summary>Stops launching. What is already in the air carries on.</summary>
        void StopSpawning();

        /// <summary>Returns everything in play to its pool, without raising any miss or slice events.</summary>
        void ClearAll();
    }
}
