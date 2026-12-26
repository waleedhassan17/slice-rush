using System;
using System.Collections.Generic;
using SliceRush.Core;
using SliceRush.Data;
using UnityEngine;
using Random = System.Random;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Finds out which fruit the blade cut. Every frame it takes the blade's segments and tests each against every
    /// fruit in play as a segment against a circle, with no physics engine. A fruit counts as cut when the blade goes in
    /// and comes out, or when the swipe ends inside it after going in, so a tap never cuts. A fruit that has been
    /// cut can't be cut again, and halves can't be cut at all. Anything that can be cut is cut through
    /// <see cref="Launchable.TryCut"/>, so a bomb goes off where a fruit would fall apart. While the blade is
    /// stunned it cuts nothing.
    /// </summary>
    /// <remarks>
    /// The detector runs after the fruit has moved for the frame. It knows where each fruit was at the start and
    /// at the end of the frame, and the blade segments carry the time they were made, so the fruit's position is
    /// worked out for the moment of each segment. A fast blade and a fast fruit therefore can't pass through each other
    /// between two frames.
    /// </remarks>
    [DefaultExecutionOrder(ExecutionOrder)]
    [DisallowMultipleComponent]
    public sealed class SliceDetector : MonoBehaviour
    {
        // After the Blade (-50), which publishes the segments, and after the fruit has stepped (-40).
        private const int ExecutionOrder = -30;

        // Doubles when a frame ever holds more.
        private const int InitialRecordCapacity = 64;
        private const int InitialContactCapacity = 16;

        [SerializeField] private Blade _blade;
        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private GameplayClock _clock;
        [SerializeField] private CameraBounds _bounds;
        [SerializeField] private SliceSettings _settings;
        [SerializeField] private FruitHalf _halfPrefab;

        [Tooltip("While this says the blade is stunned, nothing is cut. Optional.")]
        [SerializeField] private BladeStun _stun;

        [Tooltip("The spawners whose fruit can be cut. Each must be a component that implements ISpawner.")]
        [SerializeField] private Component[] _spawners = Array.Empty<Component>();

        private readonly List<ISpawner> _sources = new List<ISpawner>();
        private Record[] _records = new Record[InitialRecordCapacity];
        private Contact[] _contacts = new Contact[InitialContactCapacity];
        private int _recordCount;
        private int _contactCount;
        private double _previousNow;
        private bool _hasPreviousNow;
        private ObjectPool<FruitHalf> _halves;
        private SliceKit _kit;

        /// <summary>How many fruit have been cut since the scene loaded. Bombs are not counted.</summary>
        public int SliceCount { get; private set; }

        /// <summary>The pool the halves come from, for checking how it is doing.</summary>
        public ObjectPool<FruitHalf> Halves => _halves;

        /// <summary>What a cut fruit falls apart with.</summary>
        public SliceKit Kit => _kit;

        /// <summary>Starts looking for cuts among the fruit of another spawner. Adding one twice does nothing.</summary>
        public void AddSource(ISpawner source)
        {
            if (source != null && !_sources.Contains(source))
            {
                _sources.Add(source);
            }
        }

        /// <summary>Stops looking at a spawner's fruit.</summary>
        public void RemoveSource(ISpawner source)
        {
            _sources.Remove(source);
        }

        /// <summary>
        /// Forgets what the blade did, and every cut that was in progress. A run that is reset calls it so nothing from
        /// the last run can finish a cut in the next.
        /// </summary>
        public void ClearState()
        {
            _recordCount = 0;
            _contactCount = 0;
            _hasPreviousNow = false;
        }

        /// <summary>Replaces the random numbers that decide the halves' spin, so a test can repeat a run.</summary>
        public void Reseed(int seed)
        {
            if (_kit != null)
            {
                _kit.Random = new Random(seed);
            }
        }

        private void Awake()
        {
            if (_blade == null || _pools == null || _clock == null || _bounds == null || _settings == null || _halfPrefab == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The slice detector is missing a reference. Run Slice Rush > Setup > Day 4.", this);
                enabled = false;
                return;
            }

            foreach (Component component in _spawners)
            {
                if (component is ISpawner spawner)
                {
                    AddSource(spawner);
                }
                else if (component != null)
                {
                    GameLog.Error(LogCategory.Gameplay, $"'{component.name}' is listed as a spawner but does not implement ISpawner.", this);
                }
            }

            // Asking for the pool here makes the prewarm happen while the scene loads.
            _halves = _pools.GetPool(_halfPrefab);
            _kit = new SliceKit(_halves, _settings, _clock, _bounds, new Random(Environment.TickCount));
        }

        private void OnEnable()
        {
            _recordCount = 0;
            _contactCount = 0;
            _hasPreviousNow = false;
            EventBus.Subscribe<BladeSegments>(OnSegments);
            EventBus.Subscribe<BladeEnded>(OnEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BladeSegments>(OnSegments);
            EventBus.Unsubscribe<BladeEnded>(OnEnded);
            _recordCount = 0;
            _contactCount = 0;
        }

        // The segments are only valid during this call, so they are copied.
        private void OnSegments(BladeSegments segments)
        {
            if (IsStunned)
            {
                return;
            }

            for (int i = 0; i < segments.Count; i++)
            {
                AddRecord(new Record(segments[i]));
            }
        }

        private void OnEnded(BladeEnded ended)
        {
            if (IsStunned)
            {
                return;
            }

            AddRecord(new Record(ended.SwipeId));
        }

        private void Update()
        {
            double now = _blade.Now;
            double start = _hasPreviousNow ? _previousNow : now - FrameTime.UnscaledDelta;
            double span = now - start;

            if (IsStunned)
            {
                // Whatever the blade did before the stun, and any cut it had begun, doesn't count.
                _recordCount = 0;
                _contactCount = 0;
            }

            if (_recordCount > 0)
            {
                for (int s = 0; s < _sources.Count; s++)
                {
                    IReadOnlyList<Launchable> active = _sources[s].Active;

                    // Backwards, because a cut fruit goes back to its pool and the pool moves its last one into the gap.
                    for (int i = active.Count - 1; i >= 0; i--)
                    {
                        if (IsStunned)
                        {
                            // A bomb cut earlier in this very frame stunned the blade: nothing else is cut.
                            break;
                        }

                        if (i < active.Count && active[i].CanBeSliced)
                        {
                            Test(active[i], start, span);
                        }
                    }
                }
            }

            _recordCount = 0;
            DropStaleContacts();
            _previousNow = now;
            _hasPreviousNow = true;
        }

        // Runs one fruit through everything the blade did this frame, in the order it happened.
        private void Test(Launchable fruit, double windowStart, double windowSpan)
        {
            int contact = FindContact(fruit);
            for (int r = 0; r < _recordCount; r++)
            {
                if (IsStunned)
                {
                    return;
                }

                Record record = _records[r];
                if (record.IsSwipeEnd)
                {
                    if (contact >= 0 && _contacts[contact].SwipeId == record.SwipeId)
                    {
                        // The swipe stopped with the blade still inside the fruit, which cuts it.
                        Contact inside = _contacts[contact];
                        Cut(fruit, contact, SliceResult.Create(
                            inside.Entry, inside.Last, inside.Heading, inside.SwipeId, inside.LastTime,
                            SliceGeometry.CenterOffset(inside.EntryFromCenter, inside.LastFromCenter)));
                        return;
                    }

                    continue;
                }

                BladeSegment segment = record.Segment;
                int swipeId = segment.From.SwipeId;
                if (contact >= 0 && _contacts[contact].SwipeId != swipeId)
                {
                    RemoveContact(contact);
                    contact = -1;
                }

                Vector2 fruitAtFrom = FruitAt(fruit, segment.From.Time, windowStart, windowSpan);
                Vector2 fruitAtTo = FruitAt(fruit, segment.To.Time, windowStart, windowSpan);
                SegmentCircleHit hit = SegmentCircle.TestSwept(
                    segment.From.Position, segment.To.Position, fruitAtFrom, fruitAtTo, fruit.Radius);
                Vector2 heading = segment.To.Position - segment.From.Position;

                if (!hit.Intersects)
                {
                    if (contact >= 0)
                    {
                        // The blade was inside and now it is not, without a segment that shows it leaving. That only
                        // happens through rounding at the very edge: count it as leaving where it was last inside.
                        Contact inside = _contacts[contact];
                        Cut(fruit, contact, SliceResult.Create(
                            inside.Entry, inside.Last, inside.Heading, inside.SwipeId, inside.LastTime,
                            SliceGeometry.CenterOffset(inside.EntryFromCenter, inside.LastFromCenter)));
                        return;
                    }

                    continue;
                }

                // Where the blade went in, in the world and from the fruit's own centre at that moment. The fruit moves while
                // it is cut, so how close to the centre the blade passed is only fair measured from the centre.
                Vector2 entry;
                Vector2 entryFromCenter;
                if (contact >= 0)
                {
                    entry = _contacts[contact].Entry;
                    entryFromCenter = _contacts[contact].EntryFromCenter;
                }
                else if (hit.StartsInside)
                {
                    // The swipe began on the fruit, or the fruit was thrown into the blade's path.
                    entry = segment.From.Position;
                    entryFromCenter = entry - fruitAtFrom;
                }
                else
                {
                    entry = Vector2.Lerp(segment.From.Position, segment.To.Position, (float)hit.EntryT);
                    double entryTime = segment.From.Time + (hit.EntryT * (segment.To.Time - segment.From.Time));
                    entryFromCenter = entry - FruitAt(fruit, entryTime, windowStart, windowSpan);
                }

                if (hit.EndsInside)
                {
                    if (contact < 0)
                    {
                        contact = AddContact(fruit, swipeId, entry, entryFromCenter);
                    }

                    _contacts[contact].Last = segment.To.Position;
                    _contacts[contact].LastFromCenter = segment.To.Position - fruitAtTo;
                    _contacts[contact].LastTime = segment.To.Time;
                    _contacts[contact].Heading = heading;
                    continue;
                }

                Vector2 exit = Vector2.Lerp(segment.From.Position, segment.To.Position, (float)hit.ExitT);
                double exitTime = segment.From.Time + (hit.ExitT * (segment.To.Time - segment.From.Time));
                Vector2 exitFromCenter = exit - FruitAt(fruit, exitTime, windowStart, windowSpan);
                Cut(fruit, contact, SliceResult.Create(
                    entry, exit, heading, swipeId, exitTime, SliceGeometry.CenterOffset(entryFromCenter, exitFromCenter)));
                return;
            }
        }

        private void Cut(Launchable fruit, int contact, in SliceResult result)
        {
            if (contact >= 0)
            {
                RemoveContact(contact);
            }

            bool isFruit = fruit is Fruit;
            if (fruit.TryCut(result, _kit) && isFruit)
            {
                SliceCount++;
            }
        }

        private bool IsStunned => _stun != null && _stun.IsStunned;

        // Where the fruit was at a moment of the frame, on the blade's clock.
        private static Vector2 FruitAt(Launchable fruit, double time, double windowStart, double windowSpan)
        {
            float u = windowSpan > 0d ? Mathf.Clamp01((float)((time - windowStart) / windowSpan)) : 1f;
            return Vector2.Lerp(fruit.PreviousPosition, fruit.Position, u);
        }

        private int FindContact(Launchable fruit)
        {
            for (int i = 0; i < _contactCount; i++)
            {
                if (ReferenceEquals(_contacts[i].Fruit, fruit) && _contacts[i].SpawnId == fruit.SpawnId)
                {
                    return i;
                }
            }

            return -1;
        }

        private int AddContact(Launchable fruit, int swipeId, Vector2 entry, Vector2 entryFromCenter)
        {
            if (_contactCount == _contacts.Length)
            {
                Array.Resize(ref _contacts, _contactCount * 2);
            }

            _contacts[_contactCount] = new Contact
            {
                Fruit = fruit,
                SpawnId = fruit.SpawnId,
                SwipeId = swipeId,
                Entry = entry,
                EntryFromCenter = entryFromCenter,
                Last = entry,
                LastFromCenter = entryFromCenter
            };
            return _contactCount++;
        }

        private void RemoveContact(int index)
        {
            _contactCount--;
            _contacts[index] = _contacts[_contactCount];
            _contacts[_contactCount] = default;
        }

        // A fruit that was missed, cleared or cut some other way can't be cut by a swipe that was inside it.
        private void DropStaleContacts()
        {
            for (int i = _contactCount - 1; i >= 0; i--)
            {
                Launchable fruit = _contacts[i].Fruit;
                if (fruit == null || !fruit.CanBeSliced || fruit.SpawnId != _contacts[i].SpawnId)
                {
                    RemoveContact(i);
                }
            }
        }

        private void AddRecord(in Record record)
        {
            if (_recordCount == _records.Length)
            {
                Array.Resize(ref _records, _recordCount * 2);
            }

            _records[_recordCount++] = record;
        }

        // One thing the blade did this frame: a piece of its path, or the end of a swipe.
        private readonly struct Record
        {
            public Record(BladeSegment segment)
            {
                Segment = segment;
                SwipeId = segment.From.SwipeId;
                IsSwipeEnd = false;
            }

            public Record(int endedSwipeId)
            {
                Segment = default;
                SwipeId = endedSwipeId;
                IsSwipeEnd = true;
            }

            public BladeSegment Segment { get; }

            public int SwipeId { get; }

            public bool IsSwipeEnd { get; }
        }

        // A swipe that has gone into a fruit and not come out yet.
        private struct Contact
        {
            public Launchable Fruit;
            public int SpawnId;
            public int SwipeId;
            public Vector2 Entry;
            public Vector2 EntryFromCenter;
            public Vector2 Last;
            public Vector2 LastFromCenter;
            public double LastTime;
            public Vector2 Heading;
        }
    }
}
