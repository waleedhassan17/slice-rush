using PrimeTween;
using SliceRush.Core;
using SliceRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.UI
{
    /// <summary>
    /// The score and the best score at the top left of the screen. The score gives a little punch every time it grows.
    /// The pause button at the top right pauses the run. The Freshness leaf is a sibling that
    /// <see cref="Gameplay.FreshnessPresenter"/> drives.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudView : MonoBehaviour
    {
        // How much the score swells at the top of a punch, as a fraction of its size, and for how long.
        private const float PunchStrength = 0.28f;
        private const float PunchSeconds = 0.28f;

        [SerializeField] private RunController _run;

        [Tooltip("The score number. It is punched when the score grows.")]
        [SerializeField] private TMP_Text _score;

        [Tooltip("The best score of the mode, under the score.")]
        [SerializeField] private TMP_Text _best;

        [Tooltip("Pauses the run.")]
        [SerializeField] private Button _pause;

        private readonly char[] _digits = new char[DigitBuffer.Capacity];

        // A hidden text isn't worth updating: TextMeshPro makes a little garbage on every change of text. It is caught
        // up when it comes back.
        private bool _scoreStale;
        private bool _bestStale;

        /// <summary>The score the HUD shows.</summary>
        public int ShownScore { get; private set; } = -1;

        /// <summary>The best score the HUD shows.</summary>
        public int ShownBest { get; private set; } = -1;

        /// <summary>The size of the score now, 1 at rest.</summary>
        public float ScoreScale => _score != null ? _score.rectTransform.localScale.x : 1f;

        /// <summary>The pause button.</summary>
        public Button PauseButton => _pause;

        /// <summary>Pauses the run. What the pause button does.</summary>
        public void PausePressed()
        {
            if (_run != null)
            {
                _run.Pause();
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ScoreChanged>(OnScoreChanged);
            if (_pause != null)
            {
                _pause.onClick.AddListener(PausePressed);
            }

            ShowScore(_run != null && _run.Score != null ? _run.Score.Total : 0);
            ShowBest();
            ResetPunch();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ScoreChanged>(OnScoreChanged);
            if (_pause != null)
            {
                _pause.onClick.RemoveListener(PausePressed);
            }

            if (_score != null)
            {
                Tween.StopAll(_score.rectTransform);
            }
        }

        private void Update()
        {
            if (_scoreStale)
            {
                WriteScore();
            }

            if (_bestStale)
            {
                WriteBest();
            }
        }

        private void OnScoreChanged(ScoreChanged changed)
        {
            ShowScore(changed.NewScore);

            // A score that isn't on screen isn't worth animating.
            if (changed.NewScore > changed.OldScore && _score != null && _score.isActiveAndEnabled)
            {
                ResetPunch();
                Tween.PunchScale(_score.rectTransform, new Vector3(PunchStrength, PunchStrength, 0f), PunchSeconds, frequency: 2);
            }
        }

        private void ResetPunch()
        {
            if (_score != null)
            {
                Tween.StopAll(_score.rectTransform);
                _score.rectTransform.localScale = Vector3.one;
            }
        }

        private void ShowScore(int score)
        {
            if (score == ShownScore)
            {
                return;
            }

            ShownScore = score;
            WriteScore();
        }

        private void WriteScore()
        {
            if (_score == null)
            {
                return;
            }

            _scoreStale = !_score.isActiveAndEnabled;
            if (!_scoreStale)
            {
                _score.SetCharArray(_digits, 0, DigitBuffer.Write(ShownScore, _digits));
            }
        }

        private void WriteBest()
        {
            if (_best == null)
            {
                return;
            }

            _bestStale = !_best.isActiveAndEnabled;
            if (!_bestStale)
            {
                _best.SetCharArray(_digits, 0, DigitBuffer.Write(ShownBest, _digits));
            }
        }

        private void ShowBest()
        {
            int best = _run != null && _run.Score != null ? _run.Score.BestOf(_run.Mode) : 0;
            if (best == ShownBest && ShownBest >= 0)
            {
                return;
            }

            ShownBest = best;
            WriteBest();
        }
    }
}
