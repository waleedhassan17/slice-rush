using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Connects the Freshness rules to the game: it owns the <see cref="FreshnessSystem"/>, feeds it what happens
    /// (fruit missed, fruit cut, a bomb) and shows the result on the HUD meter. While the run is going it listens to
    /// <see cref="FruitMissed"/> and <see cref="FruitSliced"/> on the event bus; at any other time it ignores them, so
    /// nothing counts after a run ends. It publishes <see cref="FreshnessChanged"/> and <see cref="FreshnessEmpty"/>.
    /// <para>
    /// Below the low threshold the meter pulses and the music darkens. The pulse is a change of size and the number
    /// stays on screen, so the warning doesn't depend on seeing colour.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FreshnessPresenter : MonoBehaviour
    {
        // How fast the music darkens and brightens again, in darkness units a second.
        private const float DarknessRate = 2.5f;

        // The meter swells by this much of its size at the top of a pulse.
        private const float PulseSwell = 0.07f;

        [SerializeField] private SurvivalRules _rules;

        [Tooltip("Only counts while this run is going. Optional: without it the presenter always counts.")]
        [SerializeField] private RunController _run;

        [Header("HUD")]
        [Tooltip("The whole meter. It swells while Freshness is low.")]
        [SerializeField] private RectTransform _bar;

        [Tooltip("The bar that fills. Its width is Freshness: it is stretched by its right anchor.")]
        [SerializeField] private RectTransform _fill;

        [SerializeField] private Image _fillImage;

        [Tooltip("The number shown on the meter.")]
        [SerializeField] private TMP_Text _label;

        [SerializeField] private Color _freshColor = new Color(0.55f, 0.82f, 0.3f, 1f);
        [SerializeField] private Color _lowColor = new Color(1f, 0.42f, 0.2f, 1f);

        // The number as characters, three is enough for 0 to 100.
        private readonly char[] _digits = new char[3];

        private FreshnessSystem _system;
        private FreshnessReason _lastReason;
        private int _shownNumber = -1;
        private float _darkness;
        private bool _pulsing;

        /// <summary>The rules' state. Null before the scene has loaded.</summary>
        public FreshnessSystem Meter => _system;

        /// <summary>Freshness now, 0 to its maximum.</summary>
        public float Value => _system != null ? _system.Value : 0f;

        /// <summary>True while it is low and the meter is pulsing.</summary>
        public bool IsLow => _system != null && _system.IsLow;

        /// <summary>The number the HUD shows.</summary>
        public int DisplayedNumber => _shownNumber;

        /// <summary>The scale the meter has now, 1 at rest and larger at the top of a pulse.</summary>
        public float BarScale => _bar != null ? _bar.localScale.x : 1f;

        /// <summary>How dark the music is asked to be, from 0 to 1.</summary>
        public float MusicDarkness => _darkness;

        /// <summary>How much of the meter is filled, from 0 to 1, as drawn.</summary>
        public float FillFraction => _fill != null ? _fill.anchorMax.x : 0f;

        private bool IsCounting => _run == null || _run.State == RunState.Running;

        /// <summary>
        /// A bomb blast. Takes the bomb's Freshness. Called by the run controller when a bomb is cut.
        /// </summary>
        /// <returns>True if that emptied it.</returns>
        public bool ApplyBomb()
        {
            if (_system == null)
            {
                return false;
            }

            _lastReason = FreshnessReason.Bomb;
            _system.ApplyBomb();
            return _system.IsEmpty;
        }

        /// <summary>Back to full for a new run. The meter, the pulse and the music go back to normal at once.</summary>
        public void ResetFreshness()
        {
            if (_system == null)
            {
                return;
            }

            _system.Reset();
            _pulsing = false;
            if (_bar != null)
            {
                _bar.localScale = Vector3.one;
            }

            SetDarkness(0f);
            RefreshHud();
        }

        private void Awake()
        {
            if (_rules == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The freshness presenter has no Survival Rules. Run Slice Rush > Setup > Day 6.", this);
                enabled = false;
                return;
            }

            _system = new FreshnessSystem(_rules.CreateFreshnessConfig());
            _system.Changed += OnSystemChanged;
            _system.Emptied += OnSystemEmptied;
            RefreshHud();
        }

        private void OnDestroy()
        {
            if (_system != null)
            {
                _system.Changed -= OnSystemChanged;
                _system.Emptied -= OnSystemEmptied;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<FruitMissed>(OnMissed);
            EventBus.Subscribe<FruitSliced>(OnSliced);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FruitMissed>(OnMissed);
            EventBus.Unsubscribe<FruitSliced>(OnSliced);
        }

        private void Update()
        {
            bool low = _system.IsLow;
            AnimatePulse(low);
            float target = low ? 1f : 0f;
            if (!Mathf.Approximately(_darkness, target))
            {
                SetDarkness(Mathf.MoveTowards(_darkness, target, DarknessRate * FrameTime.UnscaledDelta));
            }
        }

        private void OnMissed(FruitMissed missed)
        {
            if (!IsCounting)
            {
                return;
            }

            // A miss that doesn't say what it was counts as a medium fruit.
            FreshnessConfig config = _system.Config;
            FruitSize size = missed.DataRadius > 0f ? config.Classify(missed.DataRadius) : FruitSize.Medium;
            _lastReason = FreshnessReason.Miss;
            _system.DrainMiss(size);
        }

        private void OnSliced(FruitSliced sliced)
        {
            if (!IsCounting)
            {
                return;
            }

            _lastReason = FreshnessReason.Chain;
            _system.RegisterSlice(sliced.SwipeId, sliced.Time);
        }

        private void OnSystemChanged(float oldValue, float newValue, FreshnessReason reason)
        {
            RefreshHud();
            EventBus.Publish(new FreshnessChanged(oldValue, newValue, _system.Max, reason));
        }

        private void OnSystemEmptied()
        {
            EventBus.Publish(new FreshnessEmpty(_lastReason));
        }

        private void RefreshHud()
        {
            if (_system == null)
            {
                return;
            }

            float fraction = _system.Fraction;
            if (_fill != null)
            {
                _fill.anchorMax = new Vector2(fraction, 1f);
            }

            if (_fillImage != null)
            {
                _fillImage.color = _system.IsLow || _system.IsEmpty ? _lowColor : _freshColor;
            }

            // Rounded up, so a sliver of Freshness never reads as 0 while the run goes on.
            int number = Mathf.CeilToInt(_system.Value);
            if (number != _shownNumber)
            {
                _shownNumber = number;
                // A hidden label isn't worth updating: TextMeshPro makes a little garbage on every change of text.
                if (_label != null && _label.isActiveAndEnabled)
                {
                    ShowNumber(number);
                }
            }
        }

        // TextMeshPro's SetText with a format allocates every time it is called. Setting the characters from an array
        // made once does not.
        private void ShowNumber(int number)
        {
            int clamped = Mathf.Clamp(number, 0, 999);
            int length = clamped >= 100 ? 3 : clamped >= 10 ? 2 : 1;
            for (int i = length - 1; i >= 0; i--)
            {
                _digits[i] = (char)('0' + (clamped % 10));
                clamped /= 10;
            }

            _label.SetCharArray(_digits, 0, length);
        }

        private void AnimatePulse(bool low)
        {
            if (_bar == null)
            {
                return;
            }

            if (low)
            {
                _pulsing = true;
                float wave = 0.5f + (0.5f * Mathf.Sin(FrameTime.UnscaledNow * _rules.LowPulseHertz * Mathf.PI * 2f));
                float scale = 1f + (PulseSwell * wave);
                _bar.localScale = new Vector3(scale, scale, 1f);
            }
            else if (_pulsing)
            {
                _pulsing = false;
                _bar.localScale = Vector3.one;
            }
        }

        private void SetDarkness(float value)
        {
            _darkness = Mathf.Clamp01(value);
            if (ServiceLocator.TryGet(out IAudioService audio))
            {
                audio.MusicDarkness = _darkness;
            }
        }
    }
}
