using System;
using System.Collections.Generic;
using InkBlade.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using GroundPoint = System.Numerics.Vector2;

namespace InkBlade
{
    [RequireComponent(typeof(PracticeMovement))]
    public sealed class PracticeAttack : MonoBehaviour
    {
        private static readonly float[] ChargeLevelMultipliers = { 1f, 1.2f, 1.5f };
        private static readonly Vector2 SwordQiReleaseTip = new Vector2((410f - 88f) / 193f, (650f - 322f) / 193f);

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string attackActionId;
        [SerializeField] private PracticeLoadout loadout;
        [SerializeField] private WeaponTuning longsword;
        [SerializeField] private PracticeTarget target;
        [SerializeField] private Sprite strikePose;
        [Tooltip("Left-facing source pose for each slash pose slot. Each slot plays for two fixed ticks.")]
        [SerializeField] private Sprite[] strikeFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] reverseFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite[] chopFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite chargePose;
        [SerializeField] private Sprite[] chargeReleaseFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite airSlash;
        [SerializeField] private Sprite airRecover;
        [SerializeField] private Sprite parryPose;
        [SerializeField] private Sprite counterThrust;
        [SerializeField] private Sprite counterRecover;
        [SerializeField] private Sprite hitRecoil;
        [SerializeField] private Sprite knockdown;
        [SerializeField, Min(0.01f)] private float reach = 1.52f;
        [SerializeField, Min(0f)] private float depthTolerance = 0.35f;

        [Header("Longsword Startup Advance")]
        [SerializeField, Min(0f)] private float slashAdvance = 0.08f;
        [SerializeField, Min(0f)] private float reverseSlashAdvance = 0.12f;
        [SerializeField, Min(0f)] private float heavyChopAdvance = 0.18f;

        private readonly Queue<CombatButton> buttons = new Queue<CombatButton>();
        private readonly LongswordSwordQi swordQi = new LongswordSwordQi();
        private InputAction attack;
        private InputAction parry;
        private PracticeMovement playerMovement;
        private FighterActions fighter;
        private WeaponInput input;
        private WeaponTuning weapon;
        private ArenaAttackSegment[] normals;
        private ArenaAttackSegment counter;
        private CombatStrike[] chargeProfiles;
        private ArenaAttackSegment airStrike;
        private ArenaAttackSegment[] chargedStrikes;
        private PracticeLongswordEffects effects;
        private bool discardPress;
        private CombatContact received;
        private float receivedUntil;

        public TrainingTarget Defense { get; private set; }
        public CombatContact RecentDefense => Time.time < receivedUntil ? received : default;
        internal CombatBox? AttackBox { get; private set; }
        internal CombatBox? SwordQiBox { get; private set; }
        internal float ReactionHeight => Defense?.ReactionHeight ?? 0f;
        internal CombatBox Hurtbox => PracticeTarget.BodyBox(playerMovement.Feet, playerMovement.Height);

        internal WeaponInput InputState => input;
        internal float ChargeMoveScale => weapon?.ChargeMoveScale ?? 0.5f;
        internal string WeaponName => loadout.Loadout.Weapon.DisplayName;
        private bool IsLongsword => weapon.Kind == WeaponKind.Longsword;
        internal bool TargetKnockedDown => target != null && target.State?.Actions.State == FighterAction.Knockdown;

        private void OnEnable()
        {
            attack = actions != null && !string.IsNullOrEmpty(attackActionId) ? actions.FindAction(attackActionId) : null;
            parry = actions?.FindAction("Gameplay/Parry");
            if (attack == null || parry == null || loadout == null || longsword == null || target == null)
            {
                Debug.LogError("Assign the practice attack action, parry action, loadout, longsword and target.", this);
                enabled = false;
                return;
            }

            attack.performed += PressAttack;
            attack.canceled += ReleaseAttack;
            parry.performed += PressParry;
            attack.Enable();
            parry.Enable();
        }

        private void Start()
        {
            weapon = loadout.EquippedWeapon;
            if (weapon == null || loadout.Loadout == null ||
                (!weapon.UseCombatProfile && !loadout.UsesWeapon(longsword))) return;

            playerMovement = GetComponent<PracticeMovement>();
            fighter = playerMovement.Actions;
            effects = GetComponent<PracticeLongswordEffects>();
            int count = weapon.NormalCount;
            if (!weapon.UseCombatProfile && (reverseFrames.Length == 0 || chopFrames.Length == 0))
                count = 1;

            input = new WeaponInput(fighter, weapon.CreateInputProfile(count));
            Defense = new TrainingTarget(loadout.Loadout.Character.MaxHealth, actions: fighter, counterTiming: input.Profile.Counter);
            normals = new ArenaAttackSegment[count];
            for (int stage = 1; stage <= count; stage++)
            {
                var move = weapon.Normal(stage);
                normals[stage - 1] = CreateStrike(FighterAction.GroundNormal, move,
                    new CombatStrike(DamageFor(weapon.NormalMultiplier(stage)), push: move.push));
            }

            airStrike = CreateStrike(FighterAction.AirNormal, weapon.AirNormal,
                new CombatStrike(DamageFor(weapon.NormalMultiplier(1)), push: weapon.AirNormal.push));
            counter = CreateStrike(FighterAction.ParryCounter, weapon.Counter,
                new CombatStrike(DamageFor(weapon.CounterMultiplier), StrikeKind.Counter, weapon.Counter.push));

            chargeProfiles = new CombatStrike[ChargeLevelMultipliers.Length];
            chargedStrikes = new ArenaAttackSegment[chargeProfiles.Length];
            for (int index = 0; index < chargeProfiles.Length; index++)
            {
                var tier = weapon.Tier(index + 1);
                chargeProfiles[index] = new CombatStrike(DamageFor(tier.weaponMultiplier * ChargeLevelMultipliers[index]),
                    StrikeKind.Charged, tier.push, tier.launch);
                chargedStrikes[index] = CreateStrike(FighterAction.ChargeRelease, weapon.ChargeRelease, chargeProfiles[index]);
            }
        }

        private void OnDisable()
        {
            if (attack != null)
            {
                attack.performed -= PressAttack;
                attack.canceled -= ReleaseAttack;
                attack.Disable();
                attack = null;
            }

            if (parry != null)
            {
                parry.performed -= PressParry;
                parry.Disable();
                parry = null;
            }

            buttons.Clear();
            input?.DiscardAttackPress();
            swordQi.Stop();
            AttackBox = null;
            SwordQiBox = null;
            if (effects != null) effects.Hide();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            buttons.Clear();
            discardPress = true;
        }

        private void PressAttack(InputAction.CallbackContext context) => buttons.Enqueue(CombatButton.AttackPressed);
        private void ReleaseAttack(InputAction.CallbackContext context) => buttons.Enqueue(CombatButton.AttackReleased);
        private void PressParry(InputAction.CallbackContext context) => buttons.Enqueue(CombatButton.ParryPressed);

        internal void AdvanceActions(FighterActions player)
        {
            if (isActiveAndEnabled && input != null)
            {
                target.RefillIfKnockedDown();
                if (discardPress || TargetKnockedDown)
                {
                    input.DiscardAttackPress();
                    discardPress = false;
                }

                input.Advance();
            }
            else player.Advance();
        }

        internal float AdvanceReaction() => Defense?.AdvanceReaction() ?? 0f;

        internal void TickEffects(bool facesLeft)
        {
            if (isActiveAndEnabled && fighter != null && IsLongsword && effects != null && effects.isActiveAndEnabled)
            {
                effects.Tick(fighter, input, swordQi, facesLeft);
            }
        }

        internal bool TryCancelIntoDodge()
        {
            return isActiveAndEnabled && !TargetKnockedDown &&
                input != null && input.TryCancelRecovery(FighterAction.Dodge);
        }

        internal void Tick(ArenaMovement movement, float height)
        {
            if (!isActiveAndEnabled || input == null)
            {
                buttons.Clear();
                return;
            }

            input.ObserveLocomotion();
            while (buttons.Count > 0) input.Handle(buttons.Dequeue());
            Defense.IsInvulnerable = fighter.State == FighterAction.Dodge && playerMovement.IsDodgeInvulnerable;
            int tier = fighter.State == FighterAction.ChargeRelease ? input.ReleasedChargeLevel : input.ChargeLevel;
            Defense.SyncChargeArmor(tier > 0 ? weapon.Tier(tier).armorLayers : 0);

            AttackBox = null;
            SwordQiBox = null;
            target.PrepareTick(movement, Defense, movement.Position);
            if (Defense.CanReceiveHit && target.isActiveAndEnabled && target.State.CanReceiveHit)
            {
                Defense.AdvanceEnergy();
                target.State.AdvanceEnergy();
            }

            if (!Defense.CanReceiveHit)
            {
                swordQi.Stop();
                return;
            }
            ApplyStartupAdvance(movement, target.Feet - movement.Position);
            bool inArena = target.isActiveAndEnabled && movement.Contains(target.Feet);
            CombatContact contact = ResolveStrike(movement, height, inArena, out bool missed);
            var chargedContact = ResolveChargedHit(movement, height, inArena, out bool chargedMiss);
            if (chargedContact.Kind != ContactKind.None) contact = chargedContact;
            target.Report(contact, contact.Kind == ContactKind.None && (missed || chargedMiss));

            var incoming = target.ResolveStrike(movement, Defense, Hurtbox, movement.Position);
            if (incoming.Kind == ContactKind.None) return;
            received = incoming;
            receivedUntil = Time.time + 0.80f;
            if (incoming.Kind == ContactKind.Parried)
                movement.FaceHorizontally(target.Feet.X - movement.Position.X);
        }

        private void ApplyStartupAdvance(ArenaMovement movement, GroundPoint targetOffset)
        {
            if (fighter.State != FighterAction.GroundNormal || fighter.Phase != ActionPhase.Startup) return;

            var move = weapon.Normal(input.Stage);
            float distance = move.advance;
            if (distance < 0f)
            {
                distance = input.Stage == 2 ? reverseSlashAdvance : input.Stage == 3 ? heavyChopAdvance : slashAdvance;
            }

            float distancePerFrame = distance / input.Profile.NormalTiming(input.Stage).Startup;
            float facing = movement.FacesLeft ? -1f : 1f;
            float forwardGap = targetOffset.X * facing;
            if (forwardGap >= 0f && Mathf.Abs(targetOffset.Y) <= DepthFor(move))
            {
                distancePerFrame = Mathf.Min(distancePerFrame, forwardGap);
            }

            movement.ApplyDisplacement(new GroundPoint(distancePerFrame * facing, 0f));
        }

        internal Sprite GetPose(out bool facesLeft)
        {
            facesLeft = true;
            if (!isActiveAndEnabled || fighter == null) return null;

            switch (fighter.State)
            {
                case FighterAction.GroundNormal:
                    var configured = weapon.Normal(input.Stage).PoseAt(fighter.Frame);
                    if (configured != null || !IsLongsword) return configured;

                    int pose = (fighter.Frame - 1) / ArenaNormalAttack.TicksPerGroundPose;
                    Sprite[] poses = input.Stage == 2 ? reverseFrames : input.Stage == 3 ? chopFrames : strikeFrames;
                    if (poses.Length != 0) return poses[Mathf.Min(pose, poses.Length - 1)];

                    facesLeft = false;
                    return fighter.Phase == ActionPhase.Startup ? null : strikePose;
                case FighterAction.AirNormal:
                    if (fighter.Phase == ActionPhase.Startup) return null;
                    return weapon.AirNormal.PoseAt(fighter.Frame) ??
                        (IsLongsword ? (fighter.Phase == ActionPhase.Active ? airSlash : airRecover) : null);
                case FighterAction.Charging:
                    return weapon.ChargingPose(input.HeldFrames) ?? (IsLongsword ? chargePose : weapon.ReadyPose);
                case FighterAction.ChargeRelease:
                    var releasePose = weapon.ChargeRelease.PoseAt(fighter.Frame);
                    if (releasePose != null || !IsLongsword) return releasePose;
                    return chargeReleaseFrames.Length == 0
                        ? chargePose : chargeReleaseFrames[Mathf.Min(fighter.Frame - 1, chargeReleaseFrames.Length - 1)];
                case FighterAction.Parry:
                    return weapon.Parry.PoseAt(fighter.Frame) ?? (IsLongsword ? parryPose : weapon.ReadyPose);
                case FighterAction.ParryCounter:
                    var counterPose = weapon.Counter.PoseAt(fighter.Frame);
                    if (counterPose != null || !IsLongsword) return counterPose;
                    if (fighter.Phase == ActionPhase.Startup) return parryPose;
                    return fighter.Frame <= input.Profile.Counter.LastActiveFrame + 3 ? counterThrust : counterRecover;
                case FighterAction.Hitstun:
                    return hitRecoil;
                case FighterAction.Knockdown:
                    return knockdown;
                default:
                    return null;
            }
        }

        private CombatContact ResolveStrike(ArenaMovement movement, float height, bool inArena, out bool missed)
        {
            missed = false;
            ArenaAttackSegment segment;
            switch (fighter.State)
            {
                case FighterAction.GroundNormal:
                    segment = normals[input.Stage - 1];
                    break;
                case FighterAction.AirNormal:
                    segment = airStrike;
                    break;
                case FighterAction.ParryCounter:
                    segment = counter;
                    break;
                default:
                    return default;
            }

            var contact = ResolveSegment(segment, movement, height, inArena);
            missed = segment.IsActive && fighter.Frame == segment.LastFrame && !segment.HasHit(target.State) &&
                contact.Kind == ContactKind.None;
            return contact;
        }

        private CombatContact ResolveChargedHit(ArenaMovement movement, float height, bool inArena, out bool missed)
        {
            missed = false;
            if (!IsLongsword)
            {
                if (fighter.State != FighterAction.ChargeRelease) return default;
                var strike = chargedStrikes[input.ReleasedChargeLevel - 1];
                var melee = ResolveSegment(strike, movement, height, inArena);
                missed = fighter.Frame == strike.LastFrame && !strike.HasHit(target.State) && melee.Kind == ContactKind.None;
                return melee;
            }

            swordQi.Advance();
            if (fighter.State == FighterAction.ChargeRelease &&
                fighter.Frame == input.Profile.ChargeRelease.Startup + 1)
            {
                int tier = input.ReleasedChargeLevel;
                Vector2 offset = SwordQiReleaseTip;
                if (movement.FacesLeft) offset.x = -offset.x;
                offset = playerMovement.BodyOffsetInWorld(offset);
                swordQi.Launch(tier, movement.Position, new GroundPoint(offset.x, offset.y), movement.FacesLeft,
                    chargeProfiles[tier - 1]);
            }

            if (!swordQi.IsFlying || swordQi.HasHit) return default;
            float depth = DepthFor(weapon.ChargeRelease);
            float flightDepth = Mathf.Max(0f, depth - PracticeTarget.HurtHalfDepth);
            SwordQiBox = swordQi.Hitbox(flightDepth);

            if (fighter.State == FighterAction.ChargeRelease)
            {
                var blade = chargedStrikes[swordQi.Tier - 1];
                var near = ResolveSegment(blade, movement, height, inArena);
                if (near.ConsumesStrike)
                {
                    swordQi.RecordHit();
                    if (near.Kind == ContactKind.Parried) swordQi.Stop();
                    return near;
                }
                if (near.Kind == ContactKind.Evaded) return near;
            }

            bool aligned = Mathf.Abs(target.Feet.Y - swordQi.GroundDepth) <= depth;
            var contact = swordQi.Resolve(Defense, target.State, target.Hurtbox, flightDepth, inArena && aligned);
            missed = swordQi.IsLastTick && contact.Kind == ContactKind.None;
            return contact;
        }

        private CombatContact ResolveSegment(ArenaAttackSegment segment, ArenaMovement movement, float height, bool inArena)
        {
            if (!segment.IsActive) return default;
            AttackBox = segment.Hitbox(movement.Position, movement.FacesLeft, height);
            return segment.Resolve(Defense, movement.Position, movement.FacesLeft, height, target.State,
                target.Feet, target.Hurtbox, inArena);
        }

        private ArenaAttackSegment CreateStrike(FighterAction action, WeaponTuning.Move move, CombatStrike strike)
        {
            float depth = DepthFor(move);
            ActionTiming timing = move.Timing;
            return new ArenaAttackSegment(fighter, action, timing.Startup + 1, timing.LastActiveFrame,
                move.reach > 0f ? move.reach : reach, Mathf.Max(0f, depth - PracticeTarget.HurtHalfDepth), strike,
                move.around, depth);
        }

        private float DepthFor(WeaponTuning.Move move) => move.depth >= 0f ? move.depth : depthTolerance;

        private float DamageFor(float multiplier) =>
            (float)Math.Min(100d * multiplier * loadout.Loadout.Character.AttackMultiplier, float.MaxValue);

    }
}
