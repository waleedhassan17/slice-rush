using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Services;
using SliceRush.UI;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Connects the Freshness rules to the game: it owns the <see cref="FreshnessSystem"/>, feeds it what happens
    /// (fruit missed, fruit cut, a bomb) and hands the result to the HUD's <see cref="LeafMeter"/>, which draws it. While the run is going it listens to
    /// <see cref="FruitMissed"/> and <see cref="FruitSliced"/> on the event bus; at any other time it ignores them, so
    /// nothing counts after a run ends. It publishes <see cref="FreshnessChanged"/> and <see cref="FreshnessEmpty"/>.
    /// <para>
    /// Below the low threshold the meter pulses and the music darkens. The pulse is a change of size and the number
    /// stays on screen, so the warning doesn't depend on seeing colour. Drawing is the meter's job, not this class's.
    /// </para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FreshnessPresenter : MonoBehaviour
    {
        // How fast the music darkens and brightens again, in darkness units a second.
        private const float DarknessRate = 2.5f;

        [SerializeField] private SurvivalRules _rules;

        [Tooltip("Only counts while this run is going. Optional: without it the presenter always counts.")]
        [SerializeField] private RunController _run;

        [Tooltip("Draws the meter on the HUD. Optional: without it Freshness still works, it just isn't shown.")]
        [SerializeField] private LeafMeter _meter;

        private FreshnessSystem _system;
        private FreshnessReason _lastReason;
        private int _shownNumber = -1;
        private float _darkness;

        /// <summary>The rules' state. Null before the scene has loaded.</summary>
        public FreshnessSystem Meter => _system;

        /// <summary>Freshness now, 0 to its maximum.</summary>
        public float Value => _system != null ? _system.Value : 0f;

        /// <summary>True while it is low and the meter is pulsing.</summary>
        public bool IsLow => _system != null && _system.IsLow;

        /// <summary>The number the HUD shows.</summary>
        public int DisplayedNumber => _shownNumber;

        /// <summary>The scale the meter has now, 1 at rest and larger at the top of a pulse.</summary>
        public float BarScale => _meter != null ? _meter.Scale : 1f;

        /// <summary>How dark the music is asked to be, from 0 to 1.</summary>
        public float MusicDarkness => _darkness;

        /// <summary>How much of the meter is filled, from 0 to 1, as drawn.</summary>
        public float FillFraction => _meter != null ? _meter.FillFraction : 0f;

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
            if (_meter != null)
            {
                _meter.StopPulse();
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
            if (_meter != null)
            {
                _meter.Pulse(low, _rules.LowPulseHertz, FrameTime.UnscaledNow);
            }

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

            // Rounded up, so a sliver of Freshness never reads as 0 while the run goes on.
            _shownNumber = Mathf.CeilToInt(_system.Value);
            if (_meter != null)
            {
                _meter.Show(_system.Fraction, _shownNumber);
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
