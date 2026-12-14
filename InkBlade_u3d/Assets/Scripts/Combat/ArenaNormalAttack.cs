using System;
using System.Numerics;

namespace InkBlade.Combat
{
    public sealed class ArenaNormalAttack
    {
        public enum Outcome { None, Hit, Miss }

        public const int TicksPerGroundPose = 2;
        public const int StartupFrames = 5 * TicksPerGroundPose;
        public const int ActiveFrames = 3 * TicksPerGroundPose;
        public const int RecoveryFrames = 10 * TicksPerGroundPose;
        public const int TotalFrames = StartupFrames + ActiveFrames + RecoveryFrames;
        private const int LastActiveFrame = StartupFrames + ActiveFrames;
        private const double BaseDamage = 100d;
        internal static readonly ActionTiming Timing = new ActionTiming(StartupFrames, ActiveFrames, RecoveryFrames);

        private readonly FighterActions actions;
        private readonly ArenaAttackSegment strike;

        public ArenaNormalAttack(FighterLoadout loadout, float reach, float depth)
            : this(loadout, reach, depth, new FighterActions())
        {
        }

        public ArenaNormalAttack(FighterLoadout loadout, float reach, float depth, FighterActions actions)
        {
            if (loadout == null) throw new ArgumentNullException(nameof(loadout));
            this.actions = actions ?? throw new ArgumentNullException(nameof(actions));
            double damage = BaseDamage * loadout.Weapon.FirstNormalAttackMultiplier * loadout.Character.AttackMultiplier;
            strike = new ArenaAttackSegment(actions, FighterAction.GroundNormal, StartupFrames + 1, LastActiveFrame, reach, depth,
                (float)Math.Min(damage, float.MaxValue));
        }

        public int Frame => IsAttacking ? actions.Frame : 0;
        public bool IsAttacking => actions.State == FighterAction.GroundNormal;

        // Standalone callers own their internal action clock through this entry point.
        public Outcome Tick(bool requested, Vector2 targetOffset, bool facesLeft, TrainingTarget target, out float damageDealt)
        {
            actions.Advance();
            return ResolveCurrentFrame(requested, targetOffset, facesLeft, target, out damageDealt);
        }

        // A shared action clock is advanced by the fighter before reading input and resolving hits.
        public Outcome ResolveCurrentFrame(bool requested, Vector2 targetOffset, bool facesLeft,
            TrainingTarget target, out float damageDealt)
        {
            damageDealt = 0f;
            if (requested)
            {
                actions.TryStart(FighterAction.GroundNormal, Timing);
            }

            if (!IsAttacking) return Outcome.None;
            if (strike.TryHit(targetOffset, facesLeft, target, out damageDealt)) return Outcome.Hit;

            return Frame == LastActiveFrame && !strike.HasHit(target) ? Outcome.Miss : Outcome.None;
        }
    }
}
