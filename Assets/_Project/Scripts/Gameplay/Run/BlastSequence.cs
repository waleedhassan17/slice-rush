using System;

namespace SliceRush.Gameplay
{
    /// <summary>The kinds of blast and ending sequences, and what each plays.</summary>
    public enum BlastKind
    {
        /// <summary>A bomb that leaves the run alive: freeze, then recover.</summary>
        Survivable = 0,

        /// <summary>A bomb that takes the last Freshness: freeze, then the slow fade to the end.</summary>
        Fatal = 1,

        /// <summary>Freshness ran out from misses: just the slow fade to the end.</summary>
        GameOver = 2
    }

    /// <summary>Where a <see cref="BlastSequence"/> is.</summary>
    public enum BlastPhase
    {
        /// <summary>Nothing is playing.</summary>
        Idle = 0,

        /// <summary>The short stillness after a bomb is cut.</summary>
        Freeze = 1,

        /// <summary>Gameplay speed comes back up after a survivable blast.</summary>
        Recover = 2,

        /// <summary>The slow fade to sepia before Game Over.</summary>
        Fade = 3,

        /// <summary>It played to the end and is waiting to be cancelled by the next run.</summary>
        Done = 4
    }

    /// <summary>
    /// The timeline of a bomb blast or of the run ending, as a small state machine on real (unscaled) time. It has no
    /// Unity types and does no drawing: <c>BombBlastPlayer</c> reads the phase and plays the effects. Once begun it
    /// can't be interrupted. A second <see cref="Begin"/> is refused until it is <see cref="Cancel"/>led, so nothing
    /// the player does mid-sequence changes it.
    /// <para>Survivable: Freeze, Recover, Done. Fatal: Freeze, Fade, Done. GameOver: Fade, Done.</para>
    /// </summary>
    public sealed class BlastSequence
    {
        private readonly float _freezeSeconds;
        private readonly float _recoverSeconds;
        private readonly float _fadeSeconds;
        private float _phaseElapsed;
        private float _phaseDuration;

        /// <summary>Creates the sequence.</summary>
        /// <param name="freezeSeconds">How long the freeze lasts.</param>
        /// <param name="recoverSeconds">How long gameplay speed takes to come back after a survivable blast.</param>
        /// <param name="fadeSeconds">How long the fade to sepia lasts.</param>
        public BlastSequence(float freezeSeconds, float recoverSeconds, float fadeSeconds)
        {
            _freezeSeconds = Math.Max(0f, freezeSeconds);
            _recoverSeconds = Math.Max(0f, recoverSeconds);
            _fadeSeconds = Math.Max(0f, fadeSeconds);
        }

        /// <summary>Raised each time a phase starts, including <see cref="BlastPhase.Done"/>, exactly once each.</summary>
        public event Action<BlastPhase> PhaseEntered;

        /// <summary>What kind was begun. Only meaningful while the phase is not Idle.</summary>
        public BlastKind Kind { get; private set; }

        /// <summary>The phase now.</summary>
        public BlastPhase Phase { get; private set; }

        /// <summary>True while it is playing: Freeze, Recover or Fade.</summary>
        public bool IsBusy => Phase != BlastPhase.Idle && Phase != BlastPhase.Done;

        /// <summary>True once it has played to the end.</summary>
        public bool IsDone => Phase == BlastPhase.Done;

        /// <summary>Seconds spent in the phase so far.</summary>
        public float PhaseElapsed => _phaseElapsed;

        /// <summary>How long the phase lasts in all.</summary>
        public float PhaseDuration => _phaseDuration;

        /// <summary>How far through the phase it is, from 0 to 1. 1 when idle or done.</summary>
        public float PhaseProgress => _phaseDuration > 0f ? Math.Min(1f, _phaseElapsed / _phaseDuration) : 1f;

        /// <summary>Seconds since <see cref="Begin"/>, until it is done.</summary>
        public float TotalElapsed { get; private set; }

        /// <summary>The total length of a sequence of this kind, from begin to done.</summary>
        public float LengthOf(BlastKind kind)
        {
            switch (kind)
            {
                case BlastKind.Survivable:
                    return _freezeSeconds + _recoverSeconds;
                case BlastKind.Fatal:
                    return _freezeSeconds + _fadeSeconds;
                default:
                    return _fadeSeconds;
            }
        }

        /// <summary>Starts a sequence from the start.</summary>
        /// <returns>False, and changes nothing, if one is already playing or done and not yet cancelled.</returns>
        public bool Begin(BlastKind kind)
        {
            if (Phase != BlastPhase.Idle)
            {
                return false;
            }

            Kind = kind;
            TotalElapsed = 0f;
            Enter(kind == BlastKind.GameOver ? BlastPhase.Fade : BlastPhase.Freeze);
            Settle(0f);
            return true;
        }

        /// <summary>Moves on by real time. A long step runs through as many phases as it covers.</summary>
        /// <param name="seconds">Real seconds since the last call. Zero or less does nothing.</param>
        public void Advance(float seconds)
        {
            if (!IsBusy || !(seconds > 0f))
            {
                return;
            }

            Settle(seconds);
        }

        /// <summary>Stops and forgets the sequence, back to idle. No <see cref="PhaseEntered"/> is raised.</summary>
        public void Cancel()
        {
            Phase = BlastPhase.Idle;
            _phaseElapsed = 0f;
            _phaseDuration = 0f;
            TotalElapsed = 0f;
        }

        // Spends the given time across the phases, leaving every phase whose time is used up.
        private void Settle(float seconds)
        {
            while (IsBusy)
            {
                float left = _phaseDuration - _phaseElapsed;
                if (seconds < left)
                {
                    _phaseElapsed += seconds;
                    TotalElapsed += seconds;
                    return;
                }

                seconds -= left;
                TotalElapsed += left;
                _phaseElapsed = _phaseDuration;
                Enter(NextPhase());
            }
        }

        private BlastPhase NextPhase()
        {
            switch (Phase)
            {
                case BlastPhase.Freeze:
                    return Kind == BlastKind.Survivable ? BlastPhase.Recover : BlastPhase.Fade;
                default:
                    return BlastPhase.Done;
            }
        }

        private void Enter(BlastPhase phase)
        {
            Phase = phase;
            _phaseElapsed = 0f;
            switch (phase)
            {
                case BlastPhase.Freeze:
                    _phaseDuration = _freezeSeconds;
                    break;
                case BlastPhase.Recover:
                    _phaseDuration = _recoverSeconds;
                    break;
                case BlastPhase.Fade:
                    _phaseDuration = _fadeSeconds;
                    break;
                default:
                    _phaseDuration = 0f;
                    break;
            }

            PhaseEntered?.Invoke(phase);
        }
    }
}
