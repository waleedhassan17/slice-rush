using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace SliceRush.Core
{
    /// <summary>The part of the game a log message comes from.</summary>
    public enum LogCategory
    {
        /// <summary>Boot, state and events.</summary>
        Core = 0,

        /// <summary>Slicing, spawning and scoring.</summary>
        Gameplay = 1,

        /// <summary>Menus and HUD.</summary>
        UI = 2,

        /// <summary>Music and sound effects.</summary>
        Audio = 3,

        /// <summary>Saving and loading.</summary>
        Save = 4,

        /// <summary>Haptics and other platform services.</summary>
        Services = 5
    }

    /// <summary>
    /// Logging with categories. Info, Warning and Error calls, including the building of their
    /// message text, are removed by the compiler in release builds. Exception is kept so that
    /// real faults still reach crash reports.
    /// </summary>
    public static class GameLog
    {
        // A call is kept when either symbol is defined. The first covers the Editor and Unity's
        // instrumented builds. The second covers the Development Build option, which does not define
        // the first. Release builds define neither.
        private const string InstrumentationSymbol = "UNITY_INCLUDE_INSTRUMENTATION";
        private const string DevelopmentSymbol = "DEBUG";

        // Same order as LogCategory. Avoids allocating in Enum.ToString.
        private static readonly string[] Prefixes =
        {
            "[Core] ", "[Gameplay] ", "[UI] ", "[Audio] ", "[Save] ", "[Services] "
        };

        /// <summary>Logs a message in the Editor and development builds only.</summary>
        [Conditional(InstrumentationSymbol)]
        [Conditional(DevelopmentSymbol)]
        public static void Info(LogCategory category, string message, Object context = null)
        {
            Debug.Log(Prefixes[(int)category] + message, context);
        }

        /// <summary>Logs a warning in the Editor and development builds only.</summary>
        [Conditional(InstrumentationSymbol)]
        [Conditional(DevelopmentSymbol)]
        public static void Warning(LogCategory category, string message, Object context = null)
        {
            Debug.LogWarning(Prefixes[(int)category] + message, context);
        }

        /// <summary>Logs an error in the Editor and development builds only.</summary>
        [Conditional(InstrumentationSymbol)]
        [Conditional(DevelopmentSymbol)]
        public static void Error(LogCategory category, string message, Object context = null)
        {
            Debug.LogError(Prefixes[(int)category] + message, context);
        }

        /// <summary>Logs an exception in every build, including release.</summary>
        public static void Exception(Exception exception, Object context = null)
        {
            Debug.LogException(exception, context);
        }
    }
}
