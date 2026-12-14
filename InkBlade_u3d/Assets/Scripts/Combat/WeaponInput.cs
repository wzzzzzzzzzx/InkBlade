using System;

namespace InkBlade.Combat
{
    public enum WeaponKind { Longsword, Broadsword, DualBlades }
    public enum CombatButton { AttackPressed, AttackReleased, ParryPressed }

    public sealed class WeaponInputProfile
    {
        private readonly ActionTiming[] normals;
        private readonly int[] chargeThresholds;

        public WeaponInputProfile(WeaponKind kind, int comboWindow, ActionTiming[] normalTimings,
            int[] chargeThresholds, ActionTiming airNormal, ActionTiming chargeRelease,
            ActionTiming parry, ActionTiming counter)
        {
            if (comboWindow <= 0) throw new ArgumentOutOfRangeException(nameof(comboWindow));
            if (normalTimings == null || normalTimings.Length == 0 ||
                Array.Exists(normalTimings, timing => timing.Total == 0))
                throw new ArgumentException("Assign normal action timings.", nameof(normalTimings));
            if (chargeThresholds == null || chargeThresholds.Length != 3 || chargeThresholds[0] <= 0 ||
                chargeThresholds[1] <= chargeThresholds[0] || chargeThresholds[2] <= chargeThresholds[1])
                throw new ArgumentException("Assign three increasing charge thresholds.", nameof(chargeThresholds));
            if (airNormal.Total == 0 || chargeRelease.Total == 0 || parry.Total == 0 || counter.Total == 0)
                throw new ArgumentException("Assign the air, charge, parry and counter timings.");

            Kind = kind;
            ComboWindow = comboWindow;
            normals = (ActionTiming[])normalTimings.Clone();
            this.chargeThresholds = (int[])chargeThresholds.Clone();
            AirNormal = airNormal;
            ChargeRelease = chargeRelease;
            Parry = parry;
            Counter = counter;
        }

        public WeaponKind Kind { get; }
        public int ComboWindow { get; }
        public int NormalCount => normals.Length;
        public ActionTiming AirNormal { get; }
        public ActionTiming ChargeRelease { get; }
        public ActionTiming Parry { get; }
        public ActionTiming Counter { get; }

        public ActionTiming NormalTiming(int stage) => normals[stage - 1];
        public int ChargeThreshold(int tier) => chargeThresholds[tier - 1];
        public int ChargeLevel(int heldFrames)
        {
            if (heldFrames >= chargeThresholds[2]) return 3;
            if (heldFrames >= chargeThresholds[1]) return 2;
            return heldFrames >= chargeThresholds[0] ? 1 : 0;
        }
    }

    public class WeaponInput
    {
        private readonly FighterActions actions;
        private bool holdingAttack;
        private bool followupPressed;
        private bool followupBuffered;

        public WeaponInput(FighterActions actions, WeaponInputProfile profile)
        {
            this.actions = actions ?? throw new ArgumentNullException(nameof(actions));
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        public WeaponInputProfile Profile { get; }
        // Stage is one-based. The combo window starts on the tick after a completed stage.
        public int Stage { get; private set; }
        public int ComboFramesLeft { get; private set; }
        public int ReleasedChargeLevel { get; private set; }
        public int HeldFrames => actions.State == FighterAction.Charging ? actions.Frame - 1 : 0;
        public int ChargeLevel => Profile.ChargeLevel(HeldFrames);

        public void Advance()
        {
            bool canBuffer = CanBufferFollowup;
            bool completedNormal = HasNextNormal && actions.Frame == Profile.NormalTiming(Stage).Total;
            bool completedStarter = CanBufferStarter && actions.Frame ==
                (actions.State == FighterAction.ParryCounter ? Profile.Counter.Total : Profile.ChargeRelease.Total);
            bool completedStage = completedNormal || completedStarter;
            if (completedStage)
            {
                if (completedStarter) Stage = 0;
                ComboFramesLeft = Profile.ComboWindow;
            }
            else if (ComboFramesLeft > 0)
            {
                ComboFramesLeft--;
            }

            actions.Advance();
            if (completedStage && followupBuffered)
            {
                StartGroundNormal();
            }
            else if (completedStage && followupPressed)
            {
                holdingAttack = actions.TryBeginCharge();
            }

            if (completedStage || !canBuffer) ClearFollowup();
        }

        public void Handle(CombatButton button)
        {
            switch (button)
            {
                case CombatButton.AttackPressed:
                    if (CanBufferFollowup)
                    {
                        if (!followupBuffered) followupPressed = true;
                    }
                    else if (actions.TryStart(FighterAction.AirNormal, Profile.AirNormal))
                    {
                        ComboFramesLeft = 0;
                    }
                    else if (!holdingAttack)
                    {
                        holdingAttack = actions.TryBeginCharge();
                    }
                    break;
                case CombatButton.AttackReleased:
                    if (followupPressed)
                    {
                        followupBuffered = CanBufferFollowup;
                        followupPressed = false;
                        break;
                    }

                    if (!holdingAttack) break;
                    holdingAttack = false;
                    if (actions.State != FighterAction.Charging) break;

                    ReleasedChargeLevel = ChargeLevel;
                    if (ReleasedChargeLevel > 0)
                    {
                        actions.TryStart(FighterAction.ChargeRelease, Profile.ChargeRelease);
                    }
                    else
                    {
                        StartGroundNormal();
                    }

                    ComboFramesLeft = 0;
                    break;
                case CombatButton.ParryPressed:
                    if (actions.TryStart(FighterAction.Parry, Profile.Parry)) ComboFramesLeft = 0;
                    break;
            }
        }

        public bool TryCancelRecovery(FighterAction next, ActionTiming nextTiming = default)
        {
            bool longswordFinisher = Profile.Kind == WeaponKind.Longsword &&
                actions.State == FighterAction.GroundNormal && Stage == 3;
            if (!actions.TryCancelRecovery(next, longswordFinisher, nextTiming)) return false;

            ComboFramesLeft = 0;
            ClearFollowup();
            return true;
        }

        public void ObserveLocomotion()
        {
            if (actions.State == FighterAction.Jumping || actions.State == FighterAction.Dodge ||
                actions.State == FighterAction.Hitstun || actions.IsTerminal)
            {
                ComboFramesLeft = 0;
                ClearFollowup();
            }

            if (actions.State != FighterAction.Charging)
            {
                holdingAttack = false;
            }
        }

        public void DiscardAttackPress()
        {
            holdingAttack = false;
            ClearFollowup();
            actions.CancelCharge();
        }

        private bool HasNextNormal => actions.State == FighterAction.GroundNormal &&
            Stage > 0 && Stage < Profile.NormalCount;
        private bool CanBufferStarter => Profile.Kind == WeaponKind.DualBlades &&
            (actions.State == FighterAction.ParryCounter ||
            (actions.State == FighterAction.ChargeRelease && ReleasedChargeLevel == 3));
        private bool CanBufferFollowup => HasNextNormal || CanBufferStarter;

        private void ClearFollowup()
        {
            followupPressed = false;
            followupBuffered = false;
        }

        private void StartGroundNormal()
        {
            Stage = ComboFramesLeft > 0 ? Stage + 1 : 1;
            ComboFramesLeft = 0;
            ReleasedChargeLevel = 0;
            actions.TryStart(FighterAction.GroundNormal, Profile.NormalTiming(Stage));
        }

    }
}
