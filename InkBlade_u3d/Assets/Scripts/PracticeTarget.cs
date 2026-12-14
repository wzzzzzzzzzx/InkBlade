using InkBlade.Combat;
using UnityEngine;
using GroundPoint = System.Numerics.Vector2;
using Outcome = InkBlade.Combat.ArenaNormalAttack.Outcome;

namespace InkBlade
{
    public enum TrainingMode { Passive, Normal, Charge, Parry, Dodge }

    public sealed class PracticeTarget : MonoBehaviour
    {
        internal const float HurtHalfWidth = 0.20f;
        internal const float HurtHalfDepth = 0.10f;
        private const float HurtHeight = 1.70f;
        private const int RepeatDelay = 45;
        private const int ChargeHoldFrames = 24;
        private const float FeedbackSeconds = 0.80f;
        private const float FlashSeconds = 0.16f;

        [SerializeField, Min(1)] private int maxHealth = 1000;
        [SerializeField] private bool refillAfterKnockdown;
        [SerializeField] private TrainingMode mode;
        [SerializeField, Range(1, 3)] private int chargeTier = 1;
        [SerializeField] private SpriteRenderer targetBody;

        private ArenaDodge dodge = new ArenaDodge(11, 7, 0.65f);
        private ArenaAttackSegment normal;
        private ArenaAttackSegment[] charged;
        private ArenaAttackSegment counter;
        private Color restColor;
        private float feedbackUntil;
        private int delay;
        private TrainingMode lastMode;
        private bool facesLeft;
        private ContactKind lastContact;
        private Outcome lastOutcome;
        private GroundPoint renderOffset;

        public TrainingTarget State { get; private set; }
        public TrainingMode Mode
        {
            get => mode;
            set => mode = value;
        }

        public float LastDamage { get; private set; }
        public Outcome RecentOutcome => Time.time < feedbackUntil ? lastOutcome : Outcome.None;
        public ContactKind RecentContact => Time.time < feedbackUntil ? lastContact : ContactKind.None;
        internal CombatBox? AttackBox { get; private set; }
        internal GroundPoint Feet => new GroundPoint(transform.position.x, transform.position.y) - renderOffset;
        internal CombatBox Hurtbox => BodyBox(Feet, State.ReactionHeight);

        internal static CombatBox BodyBox(GroundPoint feet, float height) =>
            CombatBox.Hurtbox(feet, height, HurtHalfWidth, HurtHalfDepth, HurtHeight);

        private void Awake()
        {
            State = new TrainingTarget(maxHealth);
            if (targetBody == null) targetBody = GetComponent<SpriteRenderer>();
            if (targetBody != null) restColor = targetBody.color;

            normal = MakeStrike(FighterAction.GroundNormal, LongswordInput.TimingForStage(1),
                new CombatStrike(85f, push: 0.18f), 1.52f);
            charged = new[]
            {
                MakeStrike(FighterAction.ChargeRelease, LongswordInput.ChargeRelease, new CombatStrike(127.5f, StrikeKind.Charged, 0.45f), 1.52f),
                MakeStrike(FighterAction.ChargeRelease, LongswordInput.ChargeRelease, new CombatStrike(204f, StrikeKind.Charged, 0.60f), 1.52f),
                MakeStrike(FighterAction.ChargeRelease, LongswordInput.ChargeRelease, new CombatStrike(382.5f, StrikeKind.Charged, 0.75f, 0.90f), 1.52f)
            };
            counter = MakeStrike(FighterAction.ParryCounter, LongswordInput.Counter,
                new CombatStrike(102f, StrikeKind.Counter, 0.35f), 2.10f);
        }

        private void Update()
        {
            if (targetBody == null) return;

            bool flash = (lastContact == ContactKind.Hit || lastContact == ContactKind.Armored) &&
                Time.time < feedbackUntil - (FeedbackSeconds - FlashSeconds);
            targetBody.color = flash ? restColor * new Color(1f, 0.50f, 0.42f, 1f) : restColor;
            if (State.Actions.State == FighterAction.Parry || State.Actions.State == FighterAction.ParryCounter)
                targetBody.color *= new Color(0.66f, 0.89f, 1f, 1f);
            if (State.IsInvulnerable) targetBody.color *= new Color(1f, 1f, 1f, 0.55f);
            if (State.Actions.State == FighterAction.Knockdown)
                targetBody.color *= new Color(0.52f, 0.52f, 0.52f, 1f);
        }

        internal void RefillIfKnockedDown()
        {
            if (refillAfterKnockdown && State.Actions.State == FighterAction.Knockdown)
            {
                State.ResetForNextRound();
                dodge = new ArenaDodge(11, 7, 0.65f);
                delay = RepeatDelay;
            }
        }

        internal void PrepareTick(ArenaMovement arena, TrainingTarget player, GroundPoint playerFeet)
        {
            AttackBox = null;
            if (!isActiveAndEnabled) return;
            State.Actions.Advance();
            MoveWithReaction(arena);
            FighterActions actions = State.Actions;
            if (mode != lastMode)
            {
                delay = 0;
                lastMode = mode;
                if (mode != TrainingMode.Charge) actions.CancelCharge();
            }
            if (delay > 0) delay--;

            bool canReact = arena.Contains(Feet) && player.CanReceiveHit && State.CanReceiveHit;
            bool ready = canReact && delay == 0 && Mathf.Abs(playerFeet.X - Feet.X) <= 2.10f;
            bool free = actions.State == FighterAction.Idle || actions.State == FighterAction.Moving;
            bool requestDodge = ready && free && mode == TrainingMode.Dodge && dodge.CanStartOnNextTick;
            if (ready && free && mode != TrainingMode.Passive)
            {
                facesLeft = playerFeet.X < Feet.X;
                if (mode == TrainingMode.Normal) actions.TryStart(FighterAction.GroundNormal, LongswordInput.TimingForStage(1));
                if (mode == TrainingMode.Charge) actions.TryBeginCharge();
                if (mode == TrainingMode.Parry) actions.TryStart(FighterAction.Parry, LongswordInput.Parry);
                if (mode != TrainingMode.Dodge || requestDodge) delay = RepeatDelay;
            }

            if (actions.State == FighterAction.Charging && actions.Frame - 1 >= ChargeThreshold + ChargeHoldFrames)
                actions.TryStart(FighterAction.ChargeRelease, LongswordInput.ChargeRelease);

            if (!canReact && actions.State == FighterAction.Charging) actions.CancelCharge();

            if (actions.State == FighterAction.Hitstun || actions.IsTerminal) dodge.Interrupt();
            GroundPoint? request = requestDodge ? GroundPoint.Zero : (GroundPoint?)null;
            GroundPoint displacement = dodge.Tick(request, facesLeft);
            if (canReact && actions.IsLocomotion)
            {
                if (dodge.IsDodging) Place(arena.Clamp(Feet + displacement));
                actions.SyncLocomotion(false, 0, dodge.Frame);
            }

            State.IsInvulnerable = actions.State == FighterAction.Dodge && dodge.IsInvulnerable;
            int tier = actions.State == FighterAction.ChargeRelease ? chargeTier : LongswordInput.GetChargeLevel(actions.Frame - 1);
            State.SyncChargeArmor(tier);
        }

        internal CombatContact ResolveStrike(ArenaMovement arena, TrainingTarget player, CombatBox playerBox, GroundPoint playerFeet)
        {
            if (!isActiveAndEnabled || !State.CanReceiveHit || !player.CanReceiveHit) return default;
            ArenaAttackSegment attack;
            switch (State.Actions.State)
            {
                case FighterAction.GroundNormal: attack = normal; break;
                case FighterAction.ChargeRelease: attack = charged[chargeTier - 1]; break;
                case FighterAction.ParryCounter:
                    facesLeft = playerFeet.X < Feet.X;
                    attack = counter;
                    break;
                default: return default;
            }

            if (!attack.IsActive) return default;
            AttackBox = attack.Hitbox(Feet, facesLeft, State.ReactionHeight);
            return attack.Resolve(State, Feet, facesLeft, State.ReactionHeight, player, playerFeet,
                playerBox, arena.Contains(Feet) && arena.Contains(playerFeet));
        }

        internal void Report(CombatContact contact, bool missed)
        {
            if (contact.Kind == ContactKind.None && !missed) return;
            lastContact = contact.Kind;
            lastOutcome = missed ? Outcome.Miss : contact.Kind == ContactKind.Hit || contact.Kind == ContactKind.Armored
                ? Outcome.Hit : Outcome.None;
            LastDamage = contact.Damage;
            feedbackUntil = Time.time + FeedbackSeconds;
        }

        private int ChargeThreshold => chargeTier == 3 ? LongswordInput.ThirdChargeFrame :
            chargeTier == 2 ? LongswordInput.SecondChargeFrame : LongswordInput.FirstChargeFrame;

        private void MoveWithReaction(ArenaMovement arena)
        {
            GroundPoint feet = Feet;
            float push = State.AdvanceReaction();
            if (arena.Contains(feet)) feet = arena.Clamp(feet + new GroundPoint(push, 0f));
            Place(feet);
        }

        private void Place(GroundPoint feet)
        {
            renderOffset = GroundPoint.Zero;
            if (targetBody != null && targetBody.transform == transform)
                renderOffset.Y = State.ReactionHeight;

            transform.position = new Vector3(feet.X, feet.Y + renderOffset.Y, transform.position.z);
            if (targetBody != null && targetBody.transform != transform)
            {
                Vector3 position = targetBody.transform.position;
                targetBody.transform.position = new Vector3(position.x, feet.Y + State.ReactionHeight, position.z);
            }
        }

        private ArenaAttackSegment MakeStrike(FighterAction action, ActionTiming timing, CombatStrike strike, float reach)
        {
            return new ArenaAttackSegment(State.Actions, action, timing.Startup + 1, timing.LastActiveFrame,
                reach, 0.35f - HurtHalfDepth, strike);
        }
    }
}
