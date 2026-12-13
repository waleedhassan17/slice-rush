using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace SliceRush.Core
{
    /// <summary>
    /// Type-safe messages between systems. Events are structs and publishing allocates nothing.
    /// Main thread only. Every Subscribe needs a matching Unsubscribe.
    /// </summary>
    /// <remarks>
    /// The statics are not reset by Unity when Play mode starts: each channel registers itself only
    /// once, so the channels must stay. <see cref="ResetOnPlay"/> empties them instead.
    /// </remarks>
    [NoAutoStaticsCleanup]
    public static partial class EventBus
    {
        // One entry per event type that has been used, so ClearAll can reach every channel.
        private static readonly List<Action> ChannelClearers = new List<Action>();

        /// <summary>
        /// Adds a handler. Adding the same handler twice has no effect, so nothing is delivered
        /// twice. A handler added while its event is being published first runs on the next publish.
        /// </summary>
        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Channel<T>.Add(handler);
        }

        /// <summary>
        /// Removes a handler. Safe during a publish: a handler removed before its turn is not called.
        /// Removing a handler that was never added has no effect.
        /// </summary>
        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler != null)
            {
                Channel<T>.Remove(handler);
            }
        }

        /// <summary>
        /// Calls every handler in the order they subscribed. If one throws, the exception is
        /// logged and the rest still run.
        /// </summary>
        public static void Publish<T>(T message) where T : struct
        {
            Channel<T>.Publish(message);
        }

        /// <summary>Removes every handler of every event type.</summary>
        public static void ClearAll()
        {
            for (int i = 0; i < ChannelClearers.Count; i++)
            {
                ChannelClearers[i]();
            }
        }

        [OnEnteringPlayMode]
        private static void ResetOnPlay()
        {
            ClearAll();
        }

        [NoAutoStaticsCleanup]
        private static class Channel<T> where T : struct
        {
            // Doubles when full. Most events have only a few listeners.
            private const int InitialCapacity = 8;

            private static Action<T>[] _handlers = new Action<T>[InitialCapacity];
            private static int _count;
            private static int _publishDepth;
            private static bool _hasGaps;

            static Channel()
            {
                ChannelClearers.Add(Clear);
            }

            public static void Add(Action<T> handler)
            {
                if (IndexOf(handler) >= 0)
                {
                    GameLog.Warning(LogCategory.Core, $"Duplicate EventBus subscription to {typeof(T).Name} ignored.");
                    return;
                }

                if (_count == _handlers.Length)
                {
                    Array.Resize(ref _handlers, _count * 2);
                }

                _handlers[_count++] = handler;
            }

            public static void Remove(Action<T> handler)
            {
                int index = IndexOf(handler);
                if (index < 0)
                {
                    return;
                }

                // Never shift entries here: a publish may be walking the array right now.
                _handlers[index] = null;
                _hasGaps = true;
                CompactIfIdle();
            }

            public static void Publish(T message)
            {
                // Handlers added from now on sit at or after "end", so this publish skips them.
                int end = _count;
                _publishDepth++;
                try
                {
                    for (int i = 0; i < end; i++)
                    {
                        Action<T> handler = _handlers[i];
                        if (handler == null)
                        {
                            continue;
                        }

                        try
                        {
                            handler(message);
                        }
                        catch (Exception exception)
                        {
                            GameLog.Exception(exception);
                        }
                    }
                }
                finally
                {
                    _publishDepth--;
                    CompactIfIdle();
                }
            }

            private static void Clear()
            {
                Array.Clear(_handlers, 0, _count);
                _hasGaps = true;
                CompactIfIdle();
            }

            private static int IndexOf(Action<T> handler)
            {
                for (int i = 0; i < _count; i++)
                {
                    if (_handlers[i] == handler)
                    {
                        return i;
                    }
                }

                return -1;
            }

            // Closes the gaps left by Remove, keeping the order, once no publish is running.
            private static void CompactIfIdle()
            {
                if (!_hasGaps || _publishDepth > 0)
                {
                    return;
                }

                int kept = 0;
                for (int i = 0; i < _count; i++)
                {
                    if (_handlers[i] != null)
                    {
                        _handlers[kept++] = _handlers[i];
                    }
                }

                Array.Clear(_handlers, kept, _count - kept);
                _count = kept;
                _hasGaps = false;
            }
        }
    }
}
