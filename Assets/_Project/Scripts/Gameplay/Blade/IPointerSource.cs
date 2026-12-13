using System.Collections.Generic;

namespace SliceRush.Gameplay
{
    /// <summary>Where pointer samples come from: touch, mouse, or a script in tests.</summary>
    public interface IPointerSource
    {
        /// <summary>The current time on the same clock as <see cref="PointerSample.Time"/>.</summary>
        double Now { get; }

        /// <summary>Starts listening. Contacts that began earlier are not reported as new.</summary>
        void Enable();

        /// <summary>Stops listening and releases what <see cref="Enable"/> set up.</summary>
        void Disable();

        /// <summary>
        /// Appends every sample taken since the last call, oldest first, for all pointers.
        /// Must not allocate.
        /// </summary>
        void ReadSamples(List<PointerSample> samples);

        /// <summary>Returns whether the contact is still on the screen.</summary>
        bool IsDown(int pointerId);
    }
}
