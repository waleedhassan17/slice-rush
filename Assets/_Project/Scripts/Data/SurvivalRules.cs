using System.Collections.Generic;
using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>
    /// Every number of Survival mode in one asset: how Freshness drains and refills, when bombs may appear, how long
    /// a blast and the game over take, and the look of the miss puddle. Change them here, not in code.
    /// </summary>
    [CreateAssetMenu(fileName = "SurvivalRules", menuName = "Slice Rush/Survival Rules")]
    public sealed class SurvivalRules : ScriptableObject
    {
        [Header("Freshness")]
        [Tooltip("The most Freshness there is, and what a run starts with.")]
        [SerializeField, Min(1f)] private float _maxFreshness = 100f;

        [Tooltip("What a missed small fruit costs.")]
        [SerializeField, Min(0f)] private float _drainSmall = 12f;

        [Tooltip("What a missed medium fruit costs.")]
        [SerializeField, Min(0f)] private float _drainMedium = 18f;

        [Tooltip("What a missed large fruit costs.")]
        [SerializeField, Min(0f)] private float _drainLarge = 25f;

        [Tooltip("A fruit whose radius is at most this is small. Radius is the fruit data's, before the random scale.")]
        [SerializeField, Min(0.01f)] private float _smallMaxRadius = 0.45f;

        [Tooltip("A fruit whose radius is at least this is large. Between the two is medium.")]
        [SerializeField, Min(0.01f)] private float _largeMinRadius = 0.6f;

        [Tooltip("How many fruit one swipe must cut, each soon after the one before, to make a chain.")]
        [SerializeField, Min(2)] private int _chainMinimum = 3;

        [Tooltip("What each fruit in a chain gives back. The fruit that completes the chain gives it for all before too.")]
        [SerializeField, Min(0f)] private float _chainRefill = 4f;

        [Tooltip("The longest gap between two cuts of one swipe that still counts as a chain, in seconds.")]
        [SerializeField, Min(0.05f)] private float _chainWindow = 0.6f;

        [Tooltip("What a bomb blast takes away.")]
        [SerializeField, Min(0f)] private float _bombDamage = 45f;

        [Tooltip("Below this the meter pulses and the music darkens.")]
        [SerializeField, Min(0f)] private float _lowThreshold = 25f;

        [Header("Bombs")]
        [Tooltip("The chance that a launch is a bomb, once the early gates are open.")]
        [SerializeField, Range(0f, 1f)] private float _bombChance = 0.08f;

        [Tooltip("Seconds at the start of a run with no bombs at all.")]
        [SerializeField, Min(0f)] private float _noBombSeconds = 5f;

        [Tooltip("Before this many seconds, one burst never has two bombs.")]
        [SerializeField, Min(0f)] private float _noBombPairSeconds = 30f;

        [Header("Blast")]
        [Tooltip("How long everything stands still when a bomb goes off, in real seconds.")]
        [SerializeField, Min(0f)] private float _freezeSeconds = 0.25f;

        [Tooltip("How long gameplay speed takes to come back after the freeze.")]
        [SerializeField, Min(0f)] private float _recoverSeconds = 0.4f;

        [Tooltip("How long the blade is stunned after a bomb, counted from the blast.")]
        [SerializeField, Min(0f)] private float _stunSeconds = 0.6f;

        [Header("Game over")]
        [Tooltip("How long the slow fade to sepia takes before the Game Over state.")]
        [SerializeField, Min(0f)] private float _fadeSeconds = 0.8f;

        [Tooltip("On: flying fruit hang frozen under the sepia. Off: they finish their arc while it fades.")]
        [SerializeField] private bool _freezeOnGameOver = true;

        [Tooltip("How dark the sepia overlay gets at the end of the fade, 0 to 1.")]
        [SerializeField, Range(0f, 1f)] private float _sepiaMaxAlpha = 0.75f;

        [Header("Miss puddle")]
        [Tooltip("The colour of the bruise that rises where a fruit was missed.")]
        [SerializeField] private Color _puddleColor = new Color(0.36f, 0.16f, 0.31f, 1f);

        [Tooltip("Seconds the puddle takes to rise from the bottom edge.")]
        [SerializeField, Min(0.01f)] private float _puddleRiseSeconds = 0.25f;

        [Tooltip("Seconds the puddle takes to fade away once it has risen.")]
        [SerializeField, Min(0.05f)] private float _puddleFadeSeconds = 1f;

        [Tooltip("How tall the puddle gets, in world units.")]
        [SerializeField, Min(0.1f)] private float _puddleHeight = 1.1f;

        [Tooltip("How wide the puddle is, in world units.")]
        [SerializeField, Min(0.1f)] private float _puddleWidth = 2.2f;

        [Header("Feel")]
        [Tooltip("How far the camera shakes at the start of a blast, in world units.")]
        [SerializeField, Min(0f)] private float _shakeAmplitude = 0.35f;

        [Tooltip("How long the shake takes to die away, in real seconds.")]
        [SerializeField, Min(0.05f)] private float _shakeSeconds = 0.45f;

        [Tooltip("How long the shockwave ring takes to spread and fade.")]
        [SerializeField, Min(0.05f)] private float _ringSeconds = 0.5f;

        [Tooltip("How wide the shockwave ring gets, in world units across.")]
        [SerializeField, Min(0.5f)] private float _ringSize = 9f;

        [Tooltip("Pulses a second of the meter while Freshness is low.")]
        [SerializeField, Min(0.1f)] private float _lowPulseHertz = 2.5f;

        /// <summary>The most Freshness there is.</summary>
        public float MaxFreshness => _maxFreshness;

        /// <summary>What a missed small fruit costs.</summary>
        public float DrainSmall => _drainSmall;

        /// <summary>What a missed medium fruit costs.</summary>
        public float DrainMedium => _drainMedium;

        /// <summary>What a missed large fruit costs.</summary>
        public float DrainLarge => _drainLarge;

        /// <summary>A fruit with a radius up to this is small.</summary>
        public float SmallMaxRadius => _smallMaxRadius;

        /// <summary>A fruit with a radius from this up is large.</summary>
        public float LargeMinRadius => _largeMinRadius;

        /// <summary>How many fruit make a chain.</summary>
        public int ChainMinimum => _chainMinimum;

        /// <summary>What each fruit in a chain gives back.</summary>
        public float ChainRefill => _chainRefill;

        /// <summary>The longest gap between cuts of a chain, in seconds.</summary>
        public float ChainWindow => _chainWindow;

        /// <summary>What a bomb blast takes away.</summary>
        public float BombDamage => _bombDamage;

        /// <summary>Below this Freshness is low.</summary>
        public float LowThreshold => _lowThreshold;

        /// <summary>The chance that a launch is a bomb.</summary>
        public float BombChance => _bombChance;

        /// <summary>Seconds at the start with no bombs.</summary>
        public float NoBombSeconds => _noBombSeconds;

        /// <summary>Seconds before a burst may hold two bombs.</summary>
        public float NoBombPairSeconds => _noBombPairSeconds;

        /// <summary>How long the freeze of a blast lasts.</summary>
        public float FreezeSeconds => _freezeSeconds;

        /// <summary>How long gameplay speed takes to come back after the freeze.</summary>
        public float RecoverSeconds => _recoverSeconds;

        /// <summary>How long the blade is stunned after a bomb.</summary>
        public float StunSeconds => _stunSeconds;

        /// <summary>How long the fade to sepia takes.</summary>
        public float FadeSeconds => _fadeSeconds;

        /// <summary>Whether flying fruit hang frozen after the run ends.</summary>
        public bool FreezeOnGameOver => _freezeOnGameOver;

        /// <summary>How dark the sepia gets.</summary>
        public float SepiaMaxAlpha => _sepiaMaxAlpha;

        /// <summary>The colour of the miss puddle.</summary>
        public Color PuddleColor => _puddleColor;

        /// <summary>Seconds the puddle takes to rise.</summary>
        public float PuddleRiseSeconds => _puddleRiseSeconds;

        /// <summary>Seconds the puddle takes to fade.</summary>
        public float PuddleFadeSeconds => _puddleFadeSeconds;

        /// <summary>How tall the puddle gets.</summary>
        public float PuddleHeight => _puddleHeight;

        /// <summary>How wide the puddle is.</summary>
        public float PuddleWidth => _puddleWidth;

        /// <summary>How far the camera shakes at first.</summary>
        public float ShakeAmplitude => _shakeAmplitude;

        /// <summary>How long the camera shake lasts.</summary>
        public float ShakeSeconds => _shakeSeconds;

        /// <summary>How long the shockwave ring lasts.</summary>
        public float RingSeconds => _ringSeconds;

        /// <summary>How wide the shockwave ring gets.</summary>
        public float RingSize => _ringSize;

        /// <summary>Pulses a second of the meter while Freshness is low.</summary>
        public float LowPulseHertz => _lowPulseHertz;

        /// <summary>The numbers for a <see cref="FreshnessSystem"/>.</summary>
        public FreshnessConfig CreateFreshnessConfig()
        {
            return new FreshnessConfig(
                _maxFreshness, _drainSmall, _drainMedium, _drainLarge,
                _smallMaxRadius, _largeMinRadius,
                _chainMinimum, _chainRefill, _chainWindow,
                _bombDamage, _lowThreshold);
        }

        /// <summary>The bomb rules, made from this asset's numbers.</summary>
        public BombSpawnRules CreateBombRules()
        {
            return new BombSpawnRules(_bombChance, _noBombSeconds, _noBombPairSeconds);
        }

        /// <summary>A new blast timeline with this asset's times.</summary>
        public BlastSequence CreateBlastSequence()
        {
            return new BlastSequence(_freezeSeconds, _recoverSeconds, _fadeSeconds);
        }

        /// <summary>Adds a line to <paramref name="problems"/> for each number that makes no sense together with the others.</summary>
        /// <returns>True if nothing is wrong.</returns>
        public bool Validate(List<string> problems)
        {
            int before = problems.Count;
            if (_largeMinRadius <= _smallMaxRadius)
            {
                problems.Add($"The large radius ({_largeMinRadius}) must be above the small radius ({_smallMaxRadius}).");
            }

            if (_lowThreshold >= _maxFreshness)
            {
                problems.Add($"The low threshold ({_lowThreshold}) must be under the maximum Freshness ({_maxFreshness}).");
            }

            if (_bombDamage <= 0f)
            {
                problems.Add("A bomb must take some Freshness away.");
            }

            if (_noBombPairSeconds < _noBombSeconds)
            {
                problems.Add($"Pairs of bombs ({_noBombPairSeconds} s) can't be allowed before bombs are ({_noBombSeconds} s).");
            }

            return problems.Count == before;
        }

        [ContextMenu("Validate")]
        private void ValidateFromMenu()
        {
            var problems = new List<string>();
            if (Validate(problems))
            {
                Debug.Log($"The Survival rules '{name}' are fine.", this);
                return;
            }

            for (int i = 0; i < problems.Count; i++)
            {
                Debug.LogWarning($"Survival rules '{name}': {problems[i]}", this);
            }
        }

        private void OnValidate()
        {
            _lowThreshold = Mathf.Min(_lowThreshold, _maxFreshness);
            _largeMinRadius = Mathf.Max(_largeMinRadius, _smallMaxRadius + 0.01f);
            _noBombPairSeconds = Mathf.Max(_noBombPairSeconds, _noBombSeconds);
        }
    }
}
