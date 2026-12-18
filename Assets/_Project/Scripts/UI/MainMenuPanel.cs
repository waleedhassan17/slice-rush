using SliceRush.Core;
using SliceRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.UI
{
    /// <summary>The first screen: the title, a Play button for Survival and the best score.</summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuPanel : MonoBehaviour
    {
        [SerializeField] private RunController _run;
        [SerializeField] private Button _play;
        [SerializeField] private TMP_Text _best;

        /// <summary>The Play button.</summary>
        public Button PlayButton => _play;

        /// <summary>The best score the menu shows.</summary>
        public int ShownBest { get; private set; } = -1;

        /// <summary>Starts a Survival run. What the Play button does.</summary>
        public void Play()
        {
            _run.StartRun();
        }

        private void OnEnable()
        {
            if (_play != null)
            {
                _play.onClick.AddListener(Play);
            }

            // The best score can change with every run, so it is read each time the menu appears.
            ShownBest = _run != null && _run.Score != null ? _run.Score.BestOf(_run.Mode) : 0;
            if (_best != null)
            {
                _best.text = $"BEST  {ShownBest}";
            }
        }

        private void OnDisable()
        {
            if (_play != null)
            {
                _play.onClick.RemoveListener(Play);
            }
        }
    }
}
