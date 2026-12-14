using System;
using System.Collections.Generic;
using System.Numerics;

namespace InkBlade.Combat
{
    // Each segment tracks its targets for the current action.
    public sealed class ArenaAttackSegment
    {
        private readonly FighterActions attacker;
        private readonly FighterAction state;
        private readonly int firstFrame;
        private readonly float reach;
        private readonly float depth;
        private readonly CombatStrike strike;
        private readonly bool around;
        private readonly float centerDepth;
        private readonly HashSet<TrainingTarget> resolvedTargets = new HashSet<TrainingTarget>();
        private long actionVersion = -1;

        public ArenaAttackSegment(FighterActions attacker, FighterAction state, int firstFrame, int lastFrame,
            float reach, float depth, float damage)
            : this(attacker, state, firstFrame, lastFrame, reach, depth, new CombatStrike(damage))
        {
        }

        public ArenaAttackSegment(FighterActions attacker, FighterAction state, int firstFrame, int lastFrame,
            float reach, float depth, CombatStrike strike, bool around = false, float centerDepth = float.PositiveInfinity)
        {
            this.attacker = attacker ?? throw new ArgumentNullException(nameof(attacker));
            if (firstFrame <= 0 || lastFrame < firstFrame) throw new ArgumentOutOfRangeException(nameof(lastFrame));
            if (!(reach > 0f) || float.IsInfinity(reach)) throw new ArgumentOutOfRangeException(nameof(reach));
            if (!(depth >= 0f) || float.IsInfinity(depth)) throw new ArgumentOutOfRangeException(nameof(depth));

            this.state = state;
            this.firstFrame = firstFrame;
            LastFrame = lastFrame;
            this.reach = reach;
            this.depth = depth;
            this.strike = strike;
            this.around = around;
            this.centerDepth = centerDepth;
        }

        public int LastFrame { get; }
        public bool IsActive => attacker.State == state && attacker.Phase == ActionPhase.Active &&
            attacker.Frame >= firstFrame && attacker.Frame <= LastFrame;

        public CombatBox Hitbox(Vector2 feet, bool facesLeft, float height)
        {
            float bottom = state == FighterAction.AirNormal ? Math.Max(0f, height - 0.7f) : height + 0.25f;
            if (around)
            {
                var radius = new Vector2(reach, depth);
                return new CombatBox(feet - radius, feet + radius, bottom, height + 1.45f);
            }

            return CombatBox.Forward(feet, facesLeft, reach, depth, bottom, height + 1.45f);
        }

        public bool HasHit(TrainingTarget target)
        {
            return actionVersion == attacker.Version && resolvedTargets.Contains(target);
        }

        public CombatContact Resolve(TrainingTarget source, Vector2 feet, bool facesLeft, float height,
            TrainingTarget target, Vector2 targetFeet, CombatBox hurtbox, bool inArena)
        {
            if (!IsActive || !inArena || HasHit(target) ||
                (!around && (facesLeft ? targetFeet.X > feet.X : targetFeet.X < feet.X)) ||
                !(Math.Abs(targetFeet.Y - feet.Y) <= centerDepth) ||
                !Hitbox(feet, facesLeft, height).Overlaps(hurtbox))
            {
                return default;
            }

            bool hitTowardLeft = around && targetFeet.X != feet.X ? targetFeet.X < feet.X : facesLeft;
            var contact = target.Receive(strike, source, hitTowardLeft);
            if (contact.ConsumesStrike)
            {
                if (actionVersion != attacker.Version)
                {
                    resolvedTargets.Clear();
                    actionVersion = attacker.Version;
                }

                resolvedTargets.Add(target);
            }

            return contact;
        }

        // Point-target entry point for standalone callers.
        public bool TryHit(Vector2 offset, bool facesLeft, TrainingTarget target, out float damageDealt)
        {
            var point = CombatBox.Hurtbox(offset, 0f, 0f, 0f, float.PositiveInfinity);
            var contact = Resolve(null, Vector2.Zero, facesLeft, 0f, target, offset, point, true);
            damageDealt = contact.Damage;
            return contact.ConsumesStrike;
        }
    }
}
