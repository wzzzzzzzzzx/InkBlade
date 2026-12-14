using System;
using System.Numerics;

namespace InkBlade.Combat
{
    public sealed class ArenaDodge
    {
        public const float MaxStamina = 100f;
        private const float StaminaCost = 25f;
        private const int RecoveryDelayFrames = 30;
        private const float StaminaPerFrame = 15f / 60f;

        private readonly int durationFrames;
        private readonly int invulnerableFrames;
        private readonly float distancePerFrame;
        private Vector2 displacement;
        private int recoveryFramesLeft;

        public ArenaDodge(int durationFrames, int invulnerableFrames, float distance)
        {
            if (invulnerableFrames < 6 || invulnerableFrames > 8)
            {
                throw new ArgumentOutOfRangeException(nameof(invulnerableFrames), "Dodge invulnerability lasts 6 to 8 frames.");
            }

            if (durationFrames < invulnerableFrames)
            {
                throw new ArgumentOutOfRangeException(nameof(durationFrames), "Dodge must cover its invulnerability window.");
            }

            if (distance <= 0f || float.IsNaN(distance) || float.IsInfinity(distance))
            {
                throw new ArgumentOutOfRangeException(nameof(distance), "Dodge distance must be finite and positive.");
            }

            this.durationFrames = durationFrames;
            this.invulnerableFrames = invulnerableFrames;
            distancePerFrame = distance / durationFrames;
        }

        public float Stamina { get; private set; } = MaxStamina;

        // Frame is one-based during a dodge and zero otherwise.
        public int Frame { get; private set; }
        public bool CanStartOnNextTick => (Frame == 0 || Frame == durationFrames) && Stamina >= StaminaCost;
        public bool IsDodging => Frame != 0;
        public bool IsInvulnerable => IsDodging && Frame <= invulnerableFrames;

        public void Interrupt()
        {
            if (!IsDodging) return;
            Frame = 0;
            recoveryFramesLeft = RecoveryDelayFrames;
        }

        // A null request means no press. A zero vector requests a backstep.
        public Vector2 Tick(Vector2? request, bool facesLeft)
        {
            if (Frame == durationFrames)
            {
                Frame = 0;
                recoveryFramesLeft = RecoveryDelayFrames;
            }

            if (IsDodging)
            {
                Frame++;
                return displacement;
            }

            if (request.HasValue && Stamina >= StaminaCost)
            {
                Vector2 direction = request.Value;
                if (direction == Vector2.Zero)
                {
                    direction = facesLeft ? Vector2.UnitX : -Vector2.UnitX;
                }

                displacement = Vector2.Normalize(direction) * distancePerFrame;
                Stamina -= StaminaCost;
                Frame = 1;
                return displacement;
            }

            if (recoveryFramesLeft > 0)
            {
                recoveryFramesLeft--;
            }
            else
            {
                Stamina = Math.Min(MaxStamina, Stamina + StaminaPerFrame);
            }

            return Vector2.Zero;
        }
    }
}
