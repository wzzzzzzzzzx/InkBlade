using System;
using System.Numerics;

namespace InkBlade.Combat
{
    // Practice evaluates both the blade and the emitted sword qi as one charged hit per target.
    public sealed class LongswordSwordQi
    {
        private static readonly int[] FlightTicks = { 20, 24, 28 };
        private static readonly float[] FlightReach = { 2.10f, 3.15f, 4.70f };

        // World units from the feet, calibrated to the original Practice pose at its default scale.
        private const float ReleaseForward = 1.334715f;
        private const float ReleaseHeight = 1.3595855f;

        private Vector2 origin;
        private float launchDepth;
        private float travel;
        private CombatStrike strike;

        public int Tier { get; private set; }
        public int Age { get; private set; } = -1;
        public int Duration => FlightTicks[Tier - 1];
        public bool IsFlying => Age >= 0;
        public bool IsLastTick => IsFlying && Age == Duration - 1;
        public bool FacesLeft { get; private set; }
        public bool HasHit { get; private set; }
        public float Progress => (float)Age / (Duration - 1);
        public float GroundDepth => launchDepth;
        public Vector2 Tip => new Vector2(TipX(Age), origin.Y);

        public void Launch(int tier, Vector2 feet, bool facesLeft, CombatStrike hit)
        {
            var offset = new Vector2(facesLeft ? -ReleaseForward : ReleaseForward, ReleaseHeight);
            Launch(tier, feet, offset, facesLeft, hit);
        }

        public void Launch(int tier, Vector2 feet, Vector2 tipOffset, bool facesLeft, float hitDamage)
        {
            Launch(tier, feet, tipOffset, facesLeft, new CombatStrike(hitDamage, StrikeKind.Charged));
        }

        public void Launch(int tier, Vector2 feet, Vector2 tipOffset, bool facesLeft, CombatStrike hit)
        {
            if (tier < 1 || tier > FlightTicks.Length) throw new ArgumentOutOfRangeException(nameof(tier));
            Tier = tier;
            Age = 0;
            origin = feet + tipOffset;
            launchDepth = feet.Y;
            travel = Math.Max(1f / 3f, FlightReach[tier - 1] - Math.Abs(tipOffset.X));
            strike = hit;
            FacesLeft = facesLeft;
            HasHit = false;
        }

        public void Advance()
        {
            if (IsFlying) Age = IsLastTick ? -1 : Age + 1;
        }

        public void Stop() => Age = -1;

        public void RecordHit() => HasHit = true;

        public CombatBox Hitbox(float depthTolerance)
        {
            float previousX = TipX(Math.Max(0, Age - 1));
            float currentX = Tip.X;
            float height = origin.Y - launchDepth;
            return new CombatBox(new Vector2(Math.Min(previousX, currentX), launchDepth - depthTolerance),
                new Vector2(Math.Max(previousX, currentX), launchDepth + depthTolerance),
                Math.Max(0f, height - 0.40f), height + 0.40f);
        }

        public CombatContact Resolve(TrainingTarget source, TrainingTarget target, CombatBox hurtbox,
            float depthTolerance, bool inArena)
        {
            if (!IsFlying || HasHit || !inArena || !Hitbox(depthTolerance).Overlaps(hurtbox)) return default;

            var contact = target.Receive(strike, source, FacesLeft);
            if (contact.ConsumesStrike) RecordHit();
            if (contact.Kind == ContactKind.Parried) Stop();
            return contact;
        }

        public bool TryHit(TrainingTarget target, Vector2 targetFeet, float halfWidth, float depthTolerance,
            out float damageDealt)
        {
            var hurtbox = CombatBox.Hurtbox(targetFeet, 0f, halfWidth, 0f, float.PositiveInfinity);
            var contact = Resolve(null, target, hurtbox, depthTolerance, true);
            damageDealt = contact.Damage;
            return contact.ConsumesStrike;
        }

        private float TipX(int age) => origin.X + (FacesLeft ? -travel : travel) * age / (Duration - 1);
    }
}
