using PrimeTween;
using SliceRush.Core;
using SliceRush.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.UI
{
    /// <summary>
    /// The screen after a run. When it is shown it reads the run's result and plays in: the card scales and fades in,
    /// the final score counts up, a "NEW BEST" badge pops if the score beat the best, and the stats are listed. Retry
    /// starts a new run; Menu goes back to the main menu. The buttons wake up a moment after the screen appears, so a
    /// swipe that was still going when the run ended can't press one by accident.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameOverPanel : MonoBehaviour
    {
        // The card starts this much smaller than it ends, and takes this long to arrive.
        private const float CardStartScale = 0.82f;
        private const float CardSeconds = 0.32f;

        // How long the final score takes to count up, and how long the badge takes to pop in.
        private const float CountSeconds = 1.1f;
        private const float BadgeSeconds = 0.35f;

        [SerializeField] private RunController _run;

        [Tooltip("The card that scales and fades in.")]
        [SerializeField] private RectTransform _card;

        [SerializeField] private CanvasGroup _cardGroup;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _best;
        [SerializeField] private RectTransform _badge;
        [SerializeField] private TMP_Text _stats;

        [Tooltip("Where the score came from, one line each: the names. Left-aligned, beside the numbers.")]
        [SerializeField] private TMP_Text _breakdownLabels;

        [Tooltip("The points of each line of the breakdown. Right-aligned.")]
        [SerializeField] private TMP_Text _breakdownValues;

        [SerializeField] private Button _retry;
        [SerializeField] private Button _menu;

        [Tooltip("The buttons can't be pressed for this long after the screen appears.")]
        [SerializeField] private float _buttonDelaySeconds = 0.5f;

        private readonly CountUp _count = new CountUp();
        private readonly char[] _digits = new char[DigitBuffer.Capacity];

        private RunResult _result;
        private float _shownAt;
        private bool _badgeShown;

        /// <summary>The score the screen is showing now. It rises to the final score.</summary>
        public int ShownScore => _count.Value;

        /// <summary>True when the final score has finished counting up.</summary>
        public bool CountFinished => _count.IsDone;

        /// <summary>True when the NEW BEST badge is on show.</summary>
        public bool BadgeVisible => _badge != null && _badge.gameObject.activeSelf;

        /// <summary>The result the screen shows.</summary>
        public RunResult Result => _result;

        /// <summary>The names of the score's parts, one on each line.</summary>
        public string BreakdownLabels => _breakdownLabels != null ? _breakdownLabels.text : string.Empty;

        /// <summary>The points of each part, one on each line, in the order of the names.</summary>
        public string BreakdownValues => _breakdownValues != null ? _breakdownValues.text : string.Empty;

        /// <summary>The Retry button.</summary>
        public Button RetryButton => _retry;

        /// <summary>The Menu button.</summary>
        public Button MenuButton => _menu;

        /// <summary>The card's alpha, from 0 to 1.</summary>
        public float CardAlpha => _cardGroup != null ? _cardGroup.alpha : 1f;

        /// <summary>The size of the card, 1 at rest.</summary>
        public float CardScale => _card != null ? _card.localScale.x : 1f;

        /// <summary>Starts a new run. What the Retry button does.</summary>
        public void Retry()
        {
            _run.StartRun();
        }

        /// <summary>Goes back to the main menu. What the Menu button does.</summary>
        public void ReturnToMenu()
        {
            _run.ReturnToMenu();
        }

        private void OnEnable()
        {
            if (_retry != null)
            {
                _retry.onClick.AddListener(Retry);
            }

            if (_menu != null)
            {
                _menu.onClick.AddListener(ReturnToMenu);
            }

            Show(_run != null ? _run.LastResult : default);
        }

        private void OnDisable()
        {
            if (_retry != null)
            {
                _retry.onClick.RemoveListener(Retry);
            }

            if (_menu != null)
            {
                _menu.onClick.RemoveListener(ReturnToMenu);
            }

            StopTweens();
        }

        private void Update()
        {
            if (!_count.IsDone && _count.Advance(FrameTime.UnscaledDelta))
            {
                WriteScore(_count.Value);
            }

            if (_count.IsDone && !_badgeShown)
            {
                ShowBadge();
            }

            bool ready = FrameTime.UnscaledNow - _shownAt >= _buttonDelaySeconds;
            if (_retry != null && _retry.interactable != ready)
            {
                _retry.interactable = ready;
            }

            if (_menu != null && _menu.interactable != ready)
            {
                _menu.interactable = ready;
            }
        }

        private void Show(RunResult result)
        {
            _result = result;
            _shownAt = FrameTime.UnscaledNow;
            _badgeShown = false;
            if (_badge != null)
            {
                _badge.gameObject.SetActive(false);
            }

            if (_retry != null)
            {
                _retry.interactable = false;
            }

            if (_menu != null)
            {
                _menu.interactable = false;
            }

            WriteStats(result);
            _count.Begin(result.Score, CountSeconds);
            WriteScore(_count.Value);
            PlayIn();
        }

        private void PlayIn()
        {
            StopTweens();
            if (_card != null)
            {
                Tween.Scale(_card, CardStartScale, 1f, CardSeconds, Ease.OutBack);
            }

            if (_cardGroup != null)
            {
                Tween.Alpha(_cardGroup, 0f, 1f, CardSeconds * 0.8f);
            }
        }

        private void StopTweens()
        {
            if (_card != null)
            {
                Tween.StopAll(_card);
                _card.localScale = Vector3.one;
            }

            if (_cardGroup != null)
            {
                Tween.StopAll(_cardGroup);
                _cardGroup.alpha = 1f;
            }

            if (_badge != null)
            {
                Tween.StopAll(_badge);
            }
        }

        private void ShowBadge()
        {
            _badgeShown = true;
            if (!_result.IsNewBest || _badge == null)
            {
                return;
            }

            _badge.gameObject.SetActive(true);
            Tween.Scale(_badge, 0f, 1f, BadgeSeconds, Ease.OutBack);
        }

        private void WriteScore(int score)
        {
            if (_score != null)
            {
                _score.SetCharArray(_digits, 0, DigitBuffer.Write(score, _digits));
            }
        }

        // These change once, when the screen opens, so ordinary formatting is fine here.
        private void WriteStats(RunResult result)
        {
            if (_title != null)
            {
                _title.text = result.Cause == RunEndCause.Bomb ? "BOOM!" : result.Cause == RunEndCause.FreshnessEmpty ? "WILTED" : "GAME OVER";
            }

            if (_best != null)
            {
                _best.text = result.IsNewBest ? "A NEW PERSONAL BEST" : $"BEST {result.Best}";
            }

            WriteBreakdown(result.Breakdown);

            if (_stats != null)
            {
                int seconds = Mathf.FloorToInt(result.DurationSeconds);
                _stats.text = $"Fruit sliced  {result.FruitsSliced}\nAccuracy  {Mathf.RoundToInt(result.Accuracy * 100f)}%\nTime  {seconds / 60}:{seconds % 60:00}";
            }
        }

        // Where the points came from. The four parts add up to the score, so no part is left out.
        private void WriteBreakdown(ScoreBreakdown parts)
        {
            if (_breakdownLabels != null)
            {
                _breakdownLabels.text = "Fruit\nSlice chains\nClean cuts\nStreak bonus";
            }

            if (_breakdownValues != null)
            {
                _breakdownValues.text = $"{parts.Fruit}\n{parts.Chains}\n{parts.CleanCuts}\n{parts.MultiplierBonus}";
            }
        }
    }
}
