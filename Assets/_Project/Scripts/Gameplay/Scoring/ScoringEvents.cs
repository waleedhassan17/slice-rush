using SliceRush.Services;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Published when a Slice Chain closes with enough fruit to count: three or more cut by one swipe, each soon after
    /// the one before. The popup shows it, and audio and haptics will play it.
    /// </summary>
    public readonly struct ChainCompleted
    {
        /// <summary>Creates the event.</summary>
        public ChainCompleted(int count, Vector2 centroid, int swipeId, int bonus = 0)
        {
            Count = count;
            Centroid = centroid;
            SwipeId = swipeId;
            Bonus = bonus;
        }

        /// <summary>How many fruit the chain cut.</summary>
        public int Count { get; }

        /// <summary>The average place of its cuts.</summary>
        public Vector2 Centroid { get; }

        /// <summary>The swipe that made it.</summary>
        public int SwipeId { get; }

        /// <summary>What the chain's length earns in the bonus table, before the streak multiplier.</summary>
        public int Bonus { get; }
    }

    /// <summary>
    /// Published for each cut that makes a Slice Chain longer once it has three fruit or more. This is the hook for the
    /// chain's rising sound and its haptic tick: audio and haptics will play it, and nothing plays yet.
    /// </summary>
    public readonly struct ChainExtended
    {
        /// <summary>Creates the event.</summary>
        public ChainExtended(int swipeId, int length, Vector2 position)
        {
            SwipeId = swipeId;
            Length = length;
            Position = position;
        }

        /// <summary>The swipe the chain belongs to.</summary>
        public int SwipeId { get; }

        /// <summary>How many fruit the chain has now.</summary>
        public int Length { get; }

        /// <summary>Where the newest fruit was cut.</summary>
        public Vector2 Position { get; }

        /// <summary>How many semitones above the chain's first note this cut's sound should be.</summary>
        public int PitchSemitones => ChainFeedback.PitchSemitones(Length);

        /// <summary>How hard this cut's vibration should be.</summary>
        public HapticStrength Haptic => ChainFeedback.Strength(Length);
    }

    /// <summary>
    /// Published after every cut that scored, with what it was worth and what it was: the popups and the Clean Cut
    /// shine listen to it.
    /// </summary>
    public readonly struct SliceScored
    {
        /// <summary>Creates the event.</summary>
        public SliceScored(
            Vector2 position, Vector2 direction, int swipeId, int points, ScoreFlags flags, float radius,
            Vector2 velocity, float gravity, int chainLength, float multiplier)
        {
            Position = position;
            Direction = direction;
            SwipeId = swipeId;
            Points = points;
            Flags = flags;
            Radius = radius;
            Velocity = velocity;
            Gravity = gravity;
            ChainLength = chainLength;
            Multiplier = multiplier;
        }

        /// <summary>Where the fruit was cut.</summary>
        public Vector2 Position { get; }

        /// <summary>The way the blade went, as a unit vector.</summary>
        public Vector2 Direction { get; }

        /// <summary>The swipe that made the cut.</summary>
        public int SwipeId { get; }

        /// <summary>The points the cut added to the score.</summary>
        public int Points { get; }

        /// <summary>Whether it was a Clean Cut, a PERFECT EDGE, part of a chain.</summary>
        public ScoreFlags Flags { get; }

        /// <summary>The fruit's radius.</summary>
        public float Radius { get; }

        /// <summary>How fast the fruit was moving when it was cut.</summary>
        public Vector2 Velocity { get; }

        /// <summary>The fruit's downward acceleration, in world units a second a second.</summary>
        public float Gravity { get; }

        /// <summary>How long the swipe's chain was at this cut.</summary>
        public int ChainLength { get; }

        /// <summary>The streak multiplier the cut was scored with.</summary>
        public float Multiplier { get; }

        /// <summary>True if the cut was a Clean Cut.</summary>
        public bool IsCleanCut => (Flags & ScoreFlags.CleanCut) != 0;

        /// <summary>True if the cut completed a PERFECT EDGE.</summary>
        public bool IsPerfectEdge => (Flags & ScoreFlags.PerfectEdge) != 0;
    }

    /// <summary>Published when the No-Drop Streak moves to another step.</summary>
    public readonly struct StreakChanged
    {
        /// <summary>Creates the event.</summary>
        public StreakChanged(int oldStep, int newStep, float multiplier, StreakChangeReason reason)
        {
            OldStep = oldStep;
            NewStep = newStep;
            Multiplier = multiplier;
            Reason = reason;
        }

        /// <summary>The step before.</summary>
        public int OldStep { get; }

        /// <summary>The step now.</summary>
        public int NewStep { get; }

        /// <summary>The multiplier now.</summary>
        public float Multiplier { get; }

        /// <summary>Why it moved.</summary>
        public StreakChangeReason Reason { get; }

        /// <summary>True if the step went up.</summary>
        public bool IsUp => NewStep > OldStep;
    }

    /// <summary>What the sound and the vibration of a growing chain should be. Pure: Phase 3 plays it.</summary>
    public static class ChainFeedback
    {
        /// <summary>The first cut of a chain that counts sounds at the chain's base note.</summary>
        public const int FirstCountedLength = 3;

        /// <summary>The note stops climbing here, in semitones above the base note.</summary>
        public const int MaxSemitones = 12;

        /// <summary>A chain of this many fruit or more feels medium.</summary>
        public const int MediumFrom = 5;

        /// <summary>A chain of this many fruit or more feels heavy.</summary>
        public const int HeavyFrom = 7;

        /// <summary>How many semitones above the base note a cut of a chain this long sounds: one more for every fruit.</summary>
        public static int PitchSemitones(int length)
        {
            int steps = length - FirstCountedLength;
            return steps < 0 ? 0 : steps > MaxSemitones ? MaxSemitones : steps;
        }

        /// <summary>How hard a cut of a chain this long vibrates.</summary>
        public static HapticStrength Strength(int length)
        {
            return length >= HeavyFrom ? HapticStrength.Heavy : length >= MediumFrom ? HapticStrength.Medium : HapticStrength.Light;
        }
    }
}
