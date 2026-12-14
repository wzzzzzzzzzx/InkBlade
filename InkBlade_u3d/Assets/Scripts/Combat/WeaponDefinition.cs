using System;

namespace InkBlade.Combat
{
    public sealed class WeaponDefinition
    {
        public WeaponDefinition(string displayName, float firstNormalAttackMultiplier)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A weapon needs a display name.", nameof(displayName));
            }

            if (float.IsNaN(firstNormalAttackMultiplier) || float.IsInfinity(firstNormalAttackMultiplier) || firstNormalAttackMultiplier < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(firstNormalAttackMultiplier), "First normal attack multiplier must be finite and non-negative.");
            }

            DisplayName = displayName;
            FirstNormalAttackMultiplier = firstNormalAttackMultiplier;
        }

        public string DisplayName { get; }
        public float FirstNormalAttackMultiplier { get; }
    }
}
