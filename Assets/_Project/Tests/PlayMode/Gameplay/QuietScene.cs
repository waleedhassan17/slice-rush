using SliceRush.Gameplay;
using SliceRush.UI;
using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>
    /// Makes the Game scene quiet for a test that is not about runs: it puts the scene back as before a run and leaves it
    /// with no run going, so nothing is counted, no bomb is launched and the clock is never frozen by the rules. A run
    /// ends when enough fruit are missed, which freezes the game, so a test that lets fruit fall would otherwise stop
    /// part way. It also takes the panels off the screen: a swipe that starts on a button is a press, not a cut, so
    /// a menu in the middle of the screen would swallow some of a test's swipes.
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
                run.ResetRun();
            }

            HideUi();
            HideEffects();
            return run;
        }

        /// <summary>
        /// Stops the popups and the cut glints. A test that is not about them would otherwise see text appear over each
        /// cut, and the text's allocations would be counted in the tests that check for none. A test that is about them
        /// turns them back on.
        /// </summary>
        public static void HideEffects()
        {
            foreach (PopupSystem popups in Object.FindObjectsByType<PopupSystem>(FindObjectsInactive.Include))
            {
                popups.enabled = false;
            }

            foreach (CleanCutShineSystem shine in Object.FindObjectsByType<CleanCutShineSystem>(FindObjectsInactive.Include))
            {
                shine.enabled = false;
            }
        }

        /// <summary>Stops the router and hides every panel. A UI test brings them back with the router's Refresh.</summary>
        public static void HideUi()
        {
            var router = Object.FindAnyObjectByType<UIRouter>();
            if (router != null)
            {
                router.enabled = false;
            }

            foreach (MainMenuPanel panel in Object.FindObjectsByType<MainMenuPanel>(FindObjectsInactive.Include))
            {
                panel.gameObject.SetActive(false);
            }

            foreach (HudView panel in Object.FindObjectsByType<HudView>(FindObjectsInactive.Include))
            {
                panel.gameObject.SetActive(false);
            }

            foreach (GameOverPanel panel in Object.FindObjectsByType<GameOverPanel>(FindObjectsInactive.Include))
            {
                panel.gameObject.SetActive(false);
            }

            foreach (PausePanel panel in Object.FindObjectsByType<PausePanel>(FindObjectsInactive.Include))
            {
                panel.gameObject.SetActive(false);
            }
        }
    }
}
