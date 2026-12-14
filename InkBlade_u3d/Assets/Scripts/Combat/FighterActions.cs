using System;

namespace InkBlade.Combat
{
    public enum FighterAction
    {
        Idle,
        Moving,
        Jumping,
        AirNormal,
        GroundNormal,
        Charging,
        ChargeRelease,
        Parry,
        ParryCounter,
        Dodge,
        Skill,
        Ultimate,
        Hitstun,
        Knockdown,
        Finished
    }

    public enum ActionPhase { None, Startup, Active, Recovery }

    public readonly struct ActionTiming
    {
        public ActionTiming(int startup, int active, int recovery)
        {
            long total = (long)startup + active + recovery;
            if (startup < 0 || active < 0 || recovery < 0 || total <= 0 || total > int.MaxValue)
            {
                throw new ArgumentException("An action needs a positive total duration and non-negative phase lengths.");
            }

            Startup = startup;
            LastActiveFrame = startup + active;
            Total = (int)total;
        }

        public int Startup { get; }
        public int LastActiveFrame { get; }
        public int Total { get; }

        internal ActionPhase PhaseAt(int frame)
        {
            if (frame <= Startup) return ActionPhase.Startup;
            return frame <= LastActiveFrame ? ActionPhase.Active : ActionPhase.Recovery;
        }
    }

    public sealed class FighterActions
    {
        private static readonly ActionTiming LandingTiming = new ActionTiming(0, 0, ArenaJump.LandingFrames);
        private ActionTiming timing;

        public FighterAction State { get; private set; }
        // Action frames are one-based. Before the first tick, the fighter is at idle frame zero.
        public int Frame { get; private set; }
        internal long Version { get; private set; }
        public bool IsTerminal => State == FighterAction.Knockdown || State == FighterAction.Finished;
        public bool IsLocomotion => State == FighterAction.Idle || State == FighterAction.Moving ||
            State == FighterAction.Jumping || State == FighterAction.Dodge;
        private bool IsGroundedFree => State == FighterAction.Idle || State == FighterAction.Moving ||
            (State == FighterAction.Jumping && Phase == ActionPhase.Recovery);

        public ActionPhase Phase => timing.Total > 0 ? timing.PhaseAt(Frame) : ActionPhase.None;

        // Call once at the start of a fixed tick, before processing any newly sampled input.
        public void Advance()
        {
            if (IsTerminal) return;
            if (timing.Total > 0 && Frame == timing.Total)
            {
                Enter(FighterAction.Idle);
                return;
            }

            if (Frame < int.MaxValue) Frame++;
        }

        // The movement controllers supply their own one-based frames. Zero means inactive.
        public void SyncLocomotion(bool moving, int jumpFrame, int dodgeFrame, int landingFrame = 0)
        {
            if (!IsLocomotion) return;
            if (dodgeFrame > 0)
            {
                if (State != FighterAction.Dodge || (dodgeFrame == 1 && Frame != 1)) Enter(FighterAction.Dodge);
                Frame = dodgeFrame;
            }
            else if (jumpFrame > 0)
            {
                if (State != FighterAction.Jumping || Phase == ActionPhase.Recovery) Enter(FighterAction.Jumping);
                Frame = jumpFrame;
            }
            else if (landingFrame > 0)
            {
                if (State != FighterAction.Jumping || Phase != ActionPhase.Recovery)
                    Enter(FighterAction.Jumping, LandingTiming);
                Frame = landingFrame;
            }
            else
            {
                FighterAction grounded = moving ? FighterAction.Moving : FighterAction.Idle;
                if (State != grounded) Enter(grounded);
            }
        }

        public bool TryBeginCharge()
        {
            if (!IsGroundedFree) return false;
            Enter(FighterAction.Charging);
            return true;
        }

        public bool TryStart(FighterAction next, ActionTiming duration)
        {
            bool allowed;
            switch (next)
            {
                case FighterAction.GroundNormal:
                    allowed = IsGroundedFree || State == FighterAction.Charging;
                    break;
                case FighterAction.AirNormal:
                    allowed = State == FighterAction.Jumping && Phase != ActionPhase.Recovery;
                    break;
                case FighterAction.ChargeRelease:
                    allowed = State == FighterAction.Charging;
                    break;
                case FighterAction.ParryCounter:
                    allowed = State == FighterAction.Parry && Phase == ActionPhase.Active;
                    break;
                case FighterAction.Parry:
                case FighterAction.Skill:
                case FighterAction.Ultimate:
                    allowed = IsGroundedFree;
                    break;
                default:
                    return false;
            }

            if (!allowed) return false;
            if (duration.Total == 0) throw new ArgumentException("Supply the action duration.", nameof(duration));
            Enter(next, duration);
            return true;
        }

        public void CancelCharge()
        {
            if (State == FighterAction.Charging) Enter(FighterAction.Idle);
        }

        public bool TryCancelRecovery(FighterAction next, bool longswordFinisher, ActionTiming nextTiming = default)
        {
            bool canCancel = State == FighterAction.GroundNormal || State == FighterAction.AirNormal ||
                State == FighterAction.ChargeRelease || State == FighterAction.Jumping;
            if (!canCancel || Phase != ActionPhase.Recovery) return false;

            if (next == FighterAction.Dodge)
            {
                Enter(next);
                return true;
            }

            if (next != FighterAction.Skill && (next != FighterAction.Ultimate || longswordFinisher)) return false;
            if (nextTiming.Total == 0) throw new ArgumentException("Supply the action duration.", nameof(nextTiming));

            Enter(next, nextTiming);
            return true;
        }

        public void ApplyHit(int hitstunFrames, bool lethal)
        {
            if (IsTerminal) return;
            if (lethal)
            {
                Enter(FighterAction.Knockdown);
                return;
            }

            if (hitstunFrames <= 0) throw new ArgumentOutOfRangeException(nameof(hitstunFrames));
            Enter(FighterAction.Hitstun, new ActionTiming(0, 0, hitstunFrames));
        }

        public void EndRound()
        {
            if (!IsTerminal) Enter(FighterAction.Finished);
        }

        public void ResetForNextRound()
        {
            Enter(FighterAction.Idle);
            Frame = 0;
        }

        private void Enter(FighterAction state, ActionTiming duration = default)
        {
            State = state;
            timing = duration;
            Frame = 1;
            Version++;
        }
    }
}
