using System;
using SliceRush.Core;
using SliceRush.Data;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// What a fruit needs to fall apart when it is cut: where the halves come from, how they should fly, and the
    /// clock to pause. The slice detector owns one and hands it to <see cref="Fruit.Slice"/>.
    /// </summary>
    public sealed class SliceKit
    {
        /// <summary>Creates the kit.</summary>
        public SliceKit(
            ObjectPool<FruitHalf> halves, SliceSettings settings, GameplayClock clock, CameraBounds bounds, Random random)
        {
            Halves = halves ?? throw new ArgumentNullException(nameof(halves));
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Bounds = bounds ?? throw new ArgumentNullException(nameof(bounds));
            Random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>The pool the halves come from.</summary>
        public ObjectPool<FruitHalf> Halves { get; }

        /// <summary>How the halves fly.</summary>
        public SliceSettings Settings { get; }

        /// <summary>The clock whose hit stop is asked for.</summary>
        public GameplayClock Clock { get; }

        /// <summary>Tells the halves where the bottom of the screen is.</summary>
        public CameraBounds Bounds { get; }

        /// <summary>The source of the halves' random spin. Seed it for repeatable tests.</summary>
        public Random Random { get; set; }
    }
}
