using SliceRush.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.UI
{
    /// <summary>
    /// The screen of a paused run: a dim sheet over the frozen game with Resume and Menu. Resume carries the run on where it
    /// stopped; Menu leaves it, and the run is scored as quit, so a best score reached before leaving is kept.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PausePanel : MonoBehaviour
    {
        [SerializeField] private RunController _run;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _menu;

        /// <summary>The Resume button.</summary>
        public Button ResumeButton => _resume;

        /// <summary>The Menu button.</summary>
        public Button MenuButton => _menu;

        /// <summary>Carries the run on. What the Resume button does.</summary>
        public void Resume()
        {
            if (_run != null)
            {
                _run.Resume();
            }
        }

        /// <summary>Leaves the run for the main menu. What the Menu button does.</summary>
        public void ReturnToMenu()
        {
            if (_run != null)
            {
                _run.ReturnToMenu();
            }
        }

        private void OnEnable()
        {
            if (_resume != null)
            {
                _resume.onClick.AddListener(Resume);
            }

            if (_menu != null)
            {
                _menu.onClick.AddListener(ReturnToMenu);
            }
        }

        private void OnDisable()
        {
            if (_resume != null)
            {
                _resume.onClick.RemoveListener(Resume);
            }

            if (_menu != null)
            {
                _menu.onClick.RemoveListener(ReturnToMenu);
            }
        }
    }
}
