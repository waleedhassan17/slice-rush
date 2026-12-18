using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Makes the Game scene quiet for a test that is not about runs. The scene starts a run by itself, and a run ends when
    /// enough fruit are missed, which freezes the game. A test that lets fruit fall would then stop part way. This
    /// stops the run from starting, puts the scene back as before a run and leaves it with no run going, so nothing is
    /// counted, no bomb is launched and the clock is never frozen by the rules.
    /// </summary>
    internal static class QuietScene
    {
        /// <summary>Quiets the scene that is loaded. Call it once the scene's first frame has run.</summary>
        /// <returns>The run controller, or null if the scene has none.</returns>
        public static RunController Apply()
        {
            var run = Object.FindAnyObjectByType<RunController>();
            if (run != null)
            {
                run.CancelAutoStart();
                run.ResetRun();
            }

            return run;
        }
    }
}
