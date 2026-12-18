using System;
using SliceRush.Core;
using SliceRush.Data;
using SliceRush.Services;
using UnityEngine;

namespace SliceRush.Gameplay
{
    /// <summary>
    /// Plays a bomb blast and the end of a run. It runs a <see cref="BlastSequence"/> on real time and shows what each
    /// phase needs:
    /// <list type="bullet">
    /// <item><description>A survivable blast: gameplay freezes and eases back, a shockwave ring spreads, the camera
    /// shakes, an explosion bursts and the blade is stunned.</description></item>
    /// <item><description>A fatal blast: the same freeze, then the slow fade to sepia.</description></item>
    /// <item><description>Game over from misses: just the fade to sepia.</description></item>
    /// </list>
    /// Nothing the player does changes a sequence once it has begun: the blade is stunned for all of it, and a second
    /// request waits its turn. When a game over has played to the end, <see cref="SequenceFinished"/> is raised.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BombBlastPlayer : MonoBehaviour
    {
        // The sound a blast makes. The audio system will know it by this name.
        private const string BlastKey = "sfx_bomb_blast";

        [SerializeField] private SurvivalRules _rules;
        [SerializeField] private GameplayClock _clock;
        [SerializeField] private BladeStun _stun;
        [SerializeField] private CameraShake _shake;
        [SerializeField] private ShockwaveRing _ring;
        [SerializeField] private SepiaFade _sepia;
        [SerializeField] private PoolRegistry _pools;
        [SerializeField] private ExplosionBurst _explosionPrefab;

        private BlastSequence _sequence;
        private ObjectPool<ExplosionBurst> _explosions;
        private bool _hasPending;
        private bool _pendingWithBlast;
        private Vector2 _pendingPosition;

        /// <summary>Raised when a sequence has played to its end: after a survivable blast or after a game over.</summary>
        public event Action<BlastKind> SequenceFinished;

        /// <summary>The phase the sequence is in.</summary>
        public BlastPhase Phase => _sequence != null ? _sequence.Phase : BlastPhase.Idle;

        /// <summary>The kind of the sequence that was begun last.</summary>
        public BlastKind Kind => _sequence != null ? _sequence.Kind : BlastKind.Survivable;

        /// <summary>True while a sequence plays, or one is waiting for it to end.</summary>
        public bool IsBusy => _sequence != null && (_sequence.IsBusy || _hasPending);

        /// <summary>True once a game over has played to its end and not been cancelled.</summary>
        public bool IsGameOverDone => _sequence != null && _sequence.IsDone && _sequence.Kind != BlastKind.Survivable;

        /// <summary>Seconds since the sequence began.</summary>
        public float SequenceSeconds => _sequence != null ? _sequence.TotalElapsed : 0f;

        /// <summary>The pool the explosions come from, for checking how it is doing.</summary>
        public ObjectPool<ExplosionBurst> Explosions => _explosions;

        /// <summary>
        /// Plays a blast that the run survives. Refused if a sequence is already playing.
        /// </summary>
        /// <param name="position">Where the bomb was.</param>
        /// <returns>True if it started.</returns>
        public bool PlayBlast(Vector2 position)
        {
            if (_sequence == null || _sequence.Phase != BlastPhase.Idle)
            {
                return false;
            }

            Begin(BlastKind.Survivable, position);
            return true;
        }

        /// <summary>
        /// Plays the end of a run. If a blast is still playing, it waits for the blast to end and then plays.
        /// </summary>
        /// <param name="withBlast">True when a bomb ended it: the blast plays first. False when misses did.</param>
        /// <param name="position">Where the bomb was. Not used without a blast.</param>
        public void PlayGameOver(bool withBlast, Vector2 position)
        {
            if (_sequence == null)
            {
                return;
            }

            if (_sequence.Phase == BlastPhase.Idle)
            {
                Begin(withBlast ? BlastKind.Fatal : BlastKind.GameOver, position);
                return;
            }

            if (_sequence.IsBusy && _sequence.Kind == BlastKind.Survivable)
            {
                _hasPending = true;
                _pendingWithBlast = withBlast;
                _pendingPosition = position;
            }
        }

        /// <summary>
        /// Stops everything at once and puts the screen back: the sequence, the ring, the shake and the sepia. The
        /// clock and the blade stun are the run controller's to put back.
        /// </summary>
        public void CancelAll()
        {
            if (_sequence != null)
            {
                _sequence.Cancel();
            }

            _hasPending = false;
            _ring.Hide();
            _shake.Clear();
            _sepia.Clear();
        }

        private void Awake()
        {
            if (_rules == null || _clock == null || _stun == null || _shake == null || _ring == null || _sepia == null
                || _pools == null || _explosionPrefab == null)
            {
                GameLog.Error(LogCategory.Gameplay, "The bomb blast player is missing a reference. Run Slice Rush > Setup > Day 6.", this);
                enabled = false;
                return;
            }

            _sequence = _rules.CreateBlastSequence();
            _sequence.PhaseEntered += OnPhaseEntered;
            _explosions = _pools.GetPool(_explosionPrefab);
        }

        private void OnDestroy()
        {
            if (_sequence != null)
            {
                _sequence.PhaseEntered -= OnPhaseEntered;
            }
        }

        private void Update()
        {
            _sequence.Advance(FrameTime.UnscaledDelta);

            if (_sequence.Phase == BlastPhase.Fade)
            {
                _sepia.SetAmount(Mathf.SmoothStep(0f, 1f, _sequence.PhaseProgress), _rules.SepiaMaxAlpha);
            }
            else if (_sequence.IsDone && _sequence.Kind != BlastKind.Survivable)
            {
                _sepia.SetAmount(1f, _rules.SepiaMaxAlpha);
            }

            if (_sequence.IsDone && _sequence.Kind == BlastKind.Survivable)
            {
                // A survivable blast is over: ready for the next one, or for the game over that was waiting.
                _sequence.Cancel();
                if (_hasPending)
                {
                    _hasPending = false;
                    Begin(_pendingWithBlast ? BlastKind.Fatal : BlastKind.GameOver, _pendingPosition);
                }
            }
        }

        private void Begin(BlastKind kind, Vector2 position)
        {
            _sequence.Begin(kind);
            ApplyClock(kind);
            _stun.Stun(kind == BlastKind.Survivable ? _rules.StunSeconds : float.PositiveInfinity);

            if (kind != BlastKind.GameOver)
            {
                _ring.Play(position, _rules.RingSize, _rules.RingSeconds);
                _shake.Shake(_rules.ShakeAmplitude, _rules.ShakeSeconds);
                ExplosionBurst explosion = _explosions.Get();
                if (explosion != null)
                {
                    explosion.Bind(_explosions);
                    explosion.Play(position, 1f);
                }

                if (ServiceLocator.TryGet(out IAudioService audio))
                {
                    audio.PlaySfx(BlastKey);
                }
            }
        }

        // The clock stops for the freeze and then, depending on the kind, comes back or stays stopped.
        private void ApplyClock(BlastKind kind)
        {
            float freeze = _rules.FreezeSeconds;
            float recover = _rules.RecoverSeconds;
            float fade = _rules.FadeSeconds;
            bool hold = _rules.FreezeOnGameOver;
            switch (kind)
            {
                case BlastKind.Survivable:
                    _clock.SlowMo(0f, freeze + recover, 0f, recover);
                    break;
                case BlastKind.Fatal:
                    if (hold)
                    {
                        _clock.SlowMo(0f, float.PositiveInfinity, 0f, 0f);
                    }
                    else
                    {
                        _clock.SlowMo(0f, freeze + fade, 0f, fade);
                    }

                    break;
                default:
                    if (hold)
                    {
                        // Everything slows to a stop as the colour drains away.
                        _clock.SlowMo(0f, float.PositiveInfinity, fade, 0f);
                    }

                    break;
            }
        }

        private void OnPhaseEntered(BlastPhase phase)
        {
            if (phase == BlastPhase.Done)
            {
                SequenceFinished?.Invoke(_sequence.Kind);
            }
        }
    }
}
