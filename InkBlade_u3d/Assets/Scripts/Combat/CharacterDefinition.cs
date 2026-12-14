using System;

namespace InkBlade.Combat
{
    public sealed class CharacterDefinition
    {
        public CharacterDefinition(string displayName, int maxHealth, float attackMultiplier)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A character needs a display name.", nameof(displayName));
            }

            if (maxHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth), "Maximum health must be positive.");
            }

            if (float.IsNaN(attackMultiplier) || float.IsInfinity(attackMultiplier) || attackMultiplier < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(attackMultiplier), "Attack multiplier must be finite and non-negative.");
            }

            DisplayName = displayName;
            MaxHealth = maxHealth;
            AttackMultiplier = attackMultiplier;
        }

        public string DisplayName { get; }
        public int MaxHealth { get; }
        public float AttackMultiplier { get; }
    }
}
